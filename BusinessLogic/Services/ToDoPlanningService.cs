using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using DataAccess.Repositories.Interfaces;
using Google.OrTools.Sat;

namespace BusinessLogic.Services;

internal sealed class ToDoPlanningService(
    IToDoRepository toDoRepository,
    ITimeSlotRepository timeSlotRepository,
    IScheduledTaskRepository scheduledTaskRepository) : IToDoPlanningService
{
    private const int DefaultPlanningHorizonDays = 30;
    private const int CandidateStepMinutes = 5;
    private const int MaxSolveSeconds = 20;

    public async Task<ToDoPlanningResult> PlanAsync(int userId, string? timeZoneId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeZone = ResolveTimeZone(timeZoneId);
        var allToDos = (await toDoRepository.GetByUserIdAsync(userId)).ToList();
        var activeToDos = allToDos
            .Where(x => x.Status != 2)
            .ToList();

        var planningStartLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);

        if (activeToDos.Count == 0)
        {
            var emptyEndUtc = ToUtc(planningStartLocal.AddDays(DefaultPlanningHorizonDays), timeZone);
            return new ToDoPlanningResult(
                SolverStatus: "NoActiveTasks",
                TimeZoneId: timeZone.Id,
                HorizonStartUtc: DateTime.UtcNow,
                HorizonEndUtc: emptyEndUtc,
                ConsideredTasks: 0,
                ScheduledTasks: 0,
                CreatedSegments: 0,
                UpdatedStatuses: 0,
                PreservedSegments: 0);
        }

        var allActiveHaveDeadline = activeToDos.All(x => x.Deadline.HasValue);
        var planningEndLocal = allActiveHaveDeadline
            ? activeToDos.Max(x => ToUserLocal(x.Deadline!.Value, timeZone))
            : planningStartLocal.AddDays(DefaultPlanningHorizonDays);

        if (planningEndLocal <= planningStartLocal)
            planningEndLocal = planningStartLocal.AddDays(DefaultPlanningHorizonDays);

        var planningStartUtc = ToUtc(planningStartLocal, timeZone);
        var planningEndUtc = ToUtc(planningEndLocal, timeZone);

        var reschedulableToDos = activeToDos
            .Where(x => !x.IsPinned)
            .Where(x => ToUserLocal(x.EarliestStart, timeZone) < planningEndLocal)
            .Where(x => x.EstimatedDurationMinutes > 0)
            .ToList();

        var allTaskIds = allToDos.Select(x => x.Id).ToHashSet();
        var existingScheduled = (await scheduledTaskRepository.GetByTaskIdsAsync(allTaskIds)).ToList();

        var reschedulableIds = reschedulableToDos.Select(x => x.Id).ToHashSet();
        var scheduledToReplace = existingScheduled
            .Where(x => reschedulableIds.Contains(x.TaskId))
            .Where(x => Overlaps(x.StartTime, x.EndTime, planningStartUtc, planningEndUtc))
            .ToList();

        var scheduledToReplaceIds = scheduledToReplace.Select(x => x.Id).ToHashSet();
        var fixedIntervals = existingScheduled
            .Where(x => !scheduledToReplaceIds.Contains(x.Id))
            .Where(x => Overlaps(x.StartTime, x.EndTime, planningStartUtc, planningEndUtc))
            .Select(x => new TimeInterval(x.StartTime, x.EndTime))
            .ToList();

        if (reschedulableToDos.Count == 0)
        {
            return new ToDoPlanningResult(
                SolverStatus: "NothingToReschedule",
                TimeZoneId: timeZone.Id,
                HorizonStartUtc: planningStartUtc,
                HorizonEndUtc: planningEndUtc,
                ConsideredTasks: 0,
                ScheduledTasks: 0,
                CreatedSegments: 0,
                UpdatedStatuses: 0,
                PreservedSegments: fixedIntervals.Count);
        }

        var uniquePlanIds = reschedulableToDos
            .Select(x => x.TimePlanId)
            .Distinct()
            .ToList();

        var slotsByPlanId = new Dictionary<int, List<TimeSlot>>();
        foreach (var planId in uniquePlanIds)
        {
            var slots = (await timeSlotRepository.GetByTimePlanIdAsync(planId))
                .OrderBy(x => x.DayOfWeek)
                .ThenBy(x => x.StartTime)
                .ToList();

            slotsByPlanId[planId] = slots;
        }

        var windowsByPlanId = slotsByPlanId.ToDictionary(
            x => x.Key,
            x => BuildPlanWindows(x.Value, planningStartLocal, planningEndLocal));

        var model = new CpModel();
        var candidates = new List<CandidateDecision>();
        var partVariablesByTask = new Dictionary<(int TaskId, int PartIndex), List<BoolVar>>();

        foreach (var toDo in reschedulableToDos)
        {
            if (!windowsByPlanId.TryGetValue(toDo.TimePlanId, out var windows) || windows.Count == 0)
                continue;

            var earliestStartLocal = ToUserLocal(toDo.EarliestStart, timeZone);
            var deadlineLocal = toDo.Deadline.HasValue
                ? ToUserLocal(toDo.Deadline.Value, timeZone)
                : (DateTime?)null;

            var partDurations = GetTaskPartDurations(toDo);
            for (var partIndex = 0; partIndex < partDurations.Count; partIndex++)
            {
                var partDuration = partDurations[partIndex];
                var decisions = BuildPartDecisions(
                    toDo,
                    partIndex,
                    partDuration,
                    windows,
                    earliestStartLocal,
                    deadlineLocal,
                    planningStartLocal,
                    planningEndLocal,
                    fixedIntervals,
                    timeZone,
                    model);

                if (!partVariablesByTask.TryGetValue((toDo.Id, partIndex), out var partVars))
                {
                    partVars = [];
                    partVariablesByTask[(toDo.Id, partIndex)] = partVars;
                }

                foreach (var decision in decisions)
                {
                    partVars.Add(decision.Variable);
                    candidates.Add(decision);
                }
            }
        }

        foreach (var (_, variables) in partVariablesByTask)
        {
            if (variables.Count == 0)
                continue;

            model.Add(LinearExpr.Sum(variables) <= 1);
        }

        foreach (var toDo in reschedulableToDos.Where(x => x.IsSplittable))
        {
            if (!partVariablesByTask.TryGetValue((toDo.Id, 0), out var firstPartVariables) ||
                !partVariablesByTask.TryGetValue((toDo.Id, 1), out var secondPartVariables) ||
                firstPartVariables.Count == 0 ||
                secondPartVariables.Count == 0)
            {
                continue;
            }

            var firstPartSum = LinearExpr.Sum(firstPartVariables);
            var secondPartSum = LinearExpr.Sum(secondPartVariables);

            model.Add(secondPartSum <= firstPartSum);
        }

        var sortedCandidates = candidates
            .OrderBy(x => x.StartUtc)
            .ToList();

        for (var i = 0; i < sortedCandidates.Count; i++)
        {
            var left = sortedCandidates[i];
            for (var j = i + 1; j < sortedCandidates.Count; j++)
            {
                var right = sortedCandidates[j];
                if (right.StartUtc >= left.EndUtc)
                    break;

                model.Add(left.Variable + right.Variable <= 1);
            }
        }

        model.Maximize(LinearExpr.Sum(candidates.Select(x =>
            x.Variable * (x.Score * 1000L - (x.StartOffsetMinutes / 5L)))));

        var solver = new CpSolver
        {
            StringParameters = $"max_time_in_seconds:{MaxSolveSeconds} num_search_workers:8"
        };

        var status = solver.Solve(model);
        if (status is not (CpSolverStatus.Feasible or CpSolverStatus.Optimal))
        {
            return new ToDoPlanningResult(
                SolverStatus: status.ToString(),
                TimeZoneId: timeZone.Id,
                HorizonStartUtc: planningStartUtc,
                HorizonEndUtc: planningEndUtc,
                ConsideredTasks: reschedulableToDos.Count,
                ScheduledTasks: 0,
                CreatedSegments: 0,
                UpdatedStatuses: 0,
                PreservedSegments: fixedIntervals.Count);
        }

        var selectedDecisions = candidates
            .Where(x => solver.BooleanValue(x.Variable))
            .ToList();

        if (scheduledToReplaceIds.Count > 0)
            await scheduledTaskRepository.DeleteByIdsAsync(scheduledToReplaceIds);

        if (selectedDecisions.Count > 0)
        {
            var scheduledTasks = selectedDecisions
                .Select(x => new ScheduledTask
                {
                    TaskId = x.TaskId,
                    StartTime = x.StartUtc,
                    EndTime = x.EndUtc
                })
                .OrderBy(x => x.StartTime)
                .ToList();

            await scheduledTaskRepository.AddRangeAsync(scheduledTasks);
        }

        var plannedTaskIds = selectedDecisions
            .Select(x => x.TaskId)
            .ToHashSet();

        var updatedStatuses = 0;
        foreach (var toDo in reschedulableToDos)
        {
            if (!plannedTaskIds.Contains(toDo.Id) || toDo.Status != 0)
                continue;

            toDo.Status = 1;
            await toDoRepository.UpdateAsync(toDo);
            updatedStatuses++;
        }

        return new ToDoPlanningResult(
            SolverStatus: status.ToString(),
            TimeZoneId: timeZone.Id,
            HorizonStartUtc: planningStartUtc,
            HorizonEndUtc: planningEndUtc,
            ConsideredTasks: reschedulableToDos.Count,
            ScheduledTasks: plannedTaskIds.Count,
            CreatedSegments: selectedDecisions.Count,
            UpdatedStatuses: updatedStatuses,
            PreservedSegments: fixedIntervals.Count);
    }

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
            return TimeZoneInfo.Utc;

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"Invalid timeZoneId '{timeZoneId}': {ex.Message}");
        }
    }

    private static List<PlanWindow> BuildPlanWindows(
        IReadOnlyCollection<TimeSlot> slots,
        DateTime planningStartLocal,
        DateTime planningEndLocal)
    {
        var windows = new List<PlanWindow>();

        for (var day = planningStartLocal.Date; day <= planningEndLocal.Date; day = day.AddDays(1))
        {
            var dayOfWeek = (int)day.DayOfWeek;
            foreach (var slot in slots.Where(x => x.DayOfWeek == dayOfWeek))
            {
                var slotStart = day.Add(slot.StartTime);
                var slotEnd = day.Add(slot.EndTime);

                var clampedStart = slotStart < planningStartLocal ? planningStartLocal : slotStart;
                var clampedEnd = slotEnd > planningEndLocal ? planningEndLocal : slotEnd;
                if (clampedEnd <= clampedStart)
                    continue;

                windows.Add(new PlanWindow(clampedStart, clampedEnd));
            }
        }

        return windows
            .OrderBy(x => x.StartLocal)
            .ToList();
    }

    private static List<CandidateDecision> BuildPartDecisions(
        ToDo toDo,
        int partIndex,
        int partDurationMinutes,
        IReadOnlyCollection<PlanWindow> windows,
        DateTime earliestStartLocal,
        DateTime? deadlineLocal,
        DateTime planningStartLocal,
        DateTime planningEndLocal,
        IReadOnlyCollection<TimeInterval> fixedIntervals,
        TimeZoneInfo timeZone,
        CpModel model)
    {
        var decisions = new List<CandidateDecision>();
        if (partDurationMinutes <= 0)
            return decisions;

        foreach (var window in windows)
        {
            var candidateStart = window.StartLocal >= earliestStartLocal
                ? window.StartLocal
                : earliestStartLocal;

            if (candidateStart >= planningEndLocal)
                continue;

            candidateStart = RoundUpToStep(candidateStart, candidateStart.Date, CandidateStepMinutes);
            while (candidateStart < window.EndLocal)
            {
                var candidateEnd = candidateStart.AddMinutes(partDurationMinutes);
                if (candidateEnd > window.EndLocal || candidateEnd > planningEndLocal)
                    break;

                var startUtc = ToUtc(candidateStart, timeZone);
                var endUtc = ToUtc(candidateEnd, timeZone);
                if (fixedIntervals.Any(x => Overlaps(startUtc, endUtc, x.StartUtc, x.EndUtc)))
                {
                    candidateStart = candidateStart.AddMinutes(CandidateStepMinutes);
                    continue;
                }

                var score = GetCandidateScore(toDo.Priority, partDurationMinutes, deadlineLocal, candidateEnd);
                var startOffsetMinutes = Math.Max(0L, (long)Math.Floor((candidateStart - planningStartLocal).TotalMinutes));
                var variable = model.NewBoolVar($"t{toDo.Id}_p{partIndex}_s{startUtc.Ticks}");

                decisions.Add(new CandidateDecision(
                    TaskId: toDo.Id,
                    PartIndex: partIndex,
                    StartUtc: startUtc,
                    EndUtc: endUtc,
                    Score: score,
                    StartOffsetMinutes: startOffsetMinutes,
                    Variable: variable));

                candidateStart = candidateStart.AddMinutes(CandidateStepMinutes);
            }
        }

        return decisions;
    }

    private static long GetCandidateScore(ToDoPriority priority, int durationMinutes, DateTime? deadlineLocal, DateTime candidateEndLocal)
    {
        var priorityWeight = priority switch
        {
            ToDoPriority.High => 10_000L,
            ToDoPriority.Medium => 100L,
            _ => 1L
        };

        long deadlineWeight;
        if (!deadlineLocal.HasValue)
        {
            deadlineWeight = 50L;
        }
        else
        {
            deadlineWeight = candidateEndLocal <= deadlineLocal.Value
                ? 100L
                : 10L;
        }

        return durationMinutes * priorityWeight * deadlineWeight;
    }

    private static List<int> GetTaskPartDurations(ToDo toDo)
    {
        if (!toDo.IsSplittable || toDo.EstimatedDurationMinutes <= 1)
            return [toDo.EstimatedDurationMinutes];

        var firstPart = (int)Math.Ceiling(toDo.EstimatedDurationMinutes / 2d);
        var secondPart = toDo.EstimatedDurationMinutes - firstPart;
        if (secondPart <= 0)
            return [firstPart];

        return [firstPart, secondPart];
    }

    private static DateTime RoundUpToStep(DateTime value, DateTime origin, int stepMinutes)
    {
        if (value <= origin)
            return origin;

        var minutesFromOrigin = (long)Math.Ceiling((value - origin).TotalMinutes);
        var remainder = minutesFromOrigin % stepMinutes;
        if (remainder != 0)
            minutesFromOrigin += stepMinutes - remainder;

        return origin.AddMinutes(minutesFromOrigin);
    }

    private static DateTime ToUserLocal(DateTime value, TimeZoneInfo timeZone)
    {
        var asUtc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        return TimeZoneInfo.ConvertTimeFromUtc(asUtc, timeZone);
    }

    private static DateTime ToUtc(DateTime localDateTime, TimeZoneInfo timeZone)
    {
        var asUnspecified = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(asUnspecified, timeZone);
    }

    private static bool Overlaps(DateTime leftStart, DateTime leftEnd, DateTime rightStart, DateTime rightEnd)
    {
        return leftStart < rightEnd && leftEnd > rightStart;
    }

    private sealed record PlanWindow(DateTime StartLocal, DateTime EndLocal);
    private sealed record TimeInterval(DateTime StartUtc, DateTime EndUtc);
    private sealed record CandidateDecision(
        int TaskId,
        int PartIndex,
        DateTime StartUtc,
        DateTime EndUtc,
        long Score,
        long StartOffsetMinutes,
        BoolVar Variable);
}
