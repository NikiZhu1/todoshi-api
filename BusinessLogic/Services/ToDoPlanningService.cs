using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using DataAccess.Repositories.Interfaces;
using System.Collections.Concurrent;

namespace BusinessLogic.Services;

internal sealed class ToDoPlanningService(
    IToDoRepository toDoRepository,
    ITimeSlotRepository timeSlotRepository,
    IScheduledTaskRepository scheduledTaskRepository) : IToDoPlanningService
{
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> PlanningLocks = new();
    private const int DefaultPlanningHorizonDays = 30;

    public async Task<ToDoPlanningResult> PlanAsync(
        int userId,
        string? timeZoneId,
        IReadOnlyCollection<PlanningCalendarEvent>? externalEvents = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var planningLock = PlanningLocks.GetOrAdd(userId, _ => new SemaphoreSlim(1, 1));
        await planningLock.WaitAsync(cancellationToken);

        try
        {
            var timeZone = ResolveTimeZone(timeZoneId);
            var nowUtc = DateTime.UtcNow;
            var planningStartLocal = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone);

            var allToDos = (await toDoRepository.GetByUserIdAsync(userId)).ToList();
            var activeToDos = allToDos.Where(x => x.Status != 2).ToList();

            if (activeToDos.Count == 0)
            {
                return new ToDoPlanningResult(
                    SolverStatus: "NoActiveTasks",
                    TimeZoneId: timeZone.Id,
                    HorizonStartUtc: nowUtc,
                    HorizonEndUtc: ToUtc(planningStartLocal.AddDays(DefaultPlanningHorizonDays), timeZone),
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
            var externalBlockedIntervals = MapExternalEventsToIntervals(
                externalEvents,
                timeZone,
                planningStartLocal,
                planningEndLocal);

            //Фильтруем задачи, которые нужно распределить
            var reschedulableToDos = activeToDos
                .Where(x => !x.IsPinned) //незакреплённые
                .Where(x => x.EstimatedDurationMinutes > 0)
                .Where(x => ToUserLocal(x.EarliestStart, timeZone) < planningEndLocal)
                .OrderBy(x => (int)x.Priority) //сортируем сначала по приоритету
                // .ThenBy(x => ToUserLocal(x.EarliestStart, timeZone)) //потом по раннему старту
                .ThenBy(x => x.Deadline.HasValue ? ToUserLocal(x.Deadline.Value, timeZone) : DateTime.MaxValue) // по дедлайну
                .ThenBy(x => x.Created) //дате создания
                .ThenBy(x => x.Id)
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
                    PreservedSegments: 0);
            }

            var allTaskIds = allToDos.Select(x => x.Id).ToHashSet();
            var existingScheduled = (await scheduledTaskRepository.GetByTaskIdsAsync(allTaskIds)).ToList();
            var reschedulableIds = reschedulableToDos.Select(x => x.Id).ToHashSet();

            var scheduledToReplace = existingScheduled
                .Where(x => reschedulableIds.Contains(x.TaskId))
                .Where(x => Overlaps(x.StartTime, x.EndTime, planningStartUtc, planningEndUtc))
                .ToList();
            var scheduledToReplaceIds = scheduledToReplace
                .Select(x => x.Id)
                .ToHashSet();
            var pastScheduledIds = existingScheduled
                .Where(x => reschedulableIds.Contains(x.TaskId))
                .Where(x => x.EndTime <= planningStartUtc)
                .Select(x => x.Id)
                .ToHashSet();
            var scheduledIdsToDelete = scheduledToReplaceIds
                .Union(pastScheduledIds)
                .ToHashSet();

            var preservedMinutesByTaskId = existingScheduled
                .Where(x => !scheduledIdsToDelete.Contains(x.Id))
                .Where(x => x.EndTime > planningStartUtc)
                .GroupBy(x => x.TaskId)
                .ToDictionary(
                    x => x.Key,
                    x => (int)Math.Ceiling(x.Sum(item => (item.EndTime - item.StartTime).TotalMinutes)));
            var occupiedIntervals = MergeIntervals(existingScheduled
                .Where(x => !scheduledIdsToDelete.Contains(x.Id))
                .Where(x => Overlaps(x.StartTime, x.EndTime, planningStartUtc, planningEndUtc))
                .Select(x => new LocalInterval(
                    ToUserLocal(x.StartTime, timeZone),
                    ToUserLocal(x.EndTime, timeZone)))
                .ToList());
            if (externalBlockedIntervals.Count > 0)
            {
                occupiedIntervals = MergeIntervals(
                    occupiedIntervals
                        .Concat(externalBlockedIntervals)
                        .ToList());
            }
            var preservedSegmentsCount = occupiedIntervals.Count;

            var uniquePlanIds = reschedulableToDos.Select(x => x.TimePlanId).Distinct().ToList();
            var windowsByPlanId = new Dictionary<int, List<PlanWindow>>();
            foreach (var planId in uniquePlanIds)
            {
                var slots = (await timeSlotRepository.GetByTimePlanIdAsync(planId))
                    .OrderBy(x => x.DayOfWeek)
                    .ThenBy(x => x.StartTime)
                    .ToList();
                windowsByPlanId[planId] = BuildPlanWindows(slots, planningStartLocal, planningEndLocal);
            }

            var newScheduledTasks = new List<ScheduledTask>();
            var plannedTaskIds = new HashSet<int>();

            foreach (var toDo in reschedulableToDos)
            {
                if (!windowsByPlanId.TryGetValue(toDo.TimePlanId, out var windows) || windows.Count == 0)
                    continue;

                var preservedMinutes = preservedMinutesByTaskId.TryGetValue(toDo.Id, out var value)
                    ? value
                    : 0;
                var remainingMinutes = Math.Max(0, toDo.EstimatedDurationMinutes - preservedMinutes);
                if (remainingMinutes <= 0)
                {
                    plannedTaskIds.Add(toDo.Id);
                    continue;
                }

                var earliestStartLocal = Max(ToUserLocal(toDo.EarliestStart, timeZone), planningStartLocal);
                var deadlineLocal = toDo.Deadline.HasValue
                    ? ToUserLocal(toDo.Deadline.Value, timeZone)
                    : (DateTime?)null;
                var taskIntervals = TryScheduleTaskIntervals(
                    windows,
                    occupiedIntervals.ToList(),
                    earliestStartLocal,
                    deadlineLocal,
                    planningEndLocal,
                    remainingMinutes,
                    toDo.IsSplittable);

                if (taskIntervals.Count == 0)
                    continue;

                plannedTaskIds.Add(toDo.Id);
                foreach (var interval in taskIntervals.OrderBy(x => x.StartLocal))
                {
                    AddOccupiedInterval(occupiedIntervals, interval);
                    newScheduledTasks.Add(new ScheduledTask
                    {
                        TaskId = toDo.Id,
                        StartTime = ToUtc(interval.StartLocal, timeZone),
                        EndTime = ToUtc(interval.EndLocal, timeZone)
                    });
                }
            }

            if (scheduledIdsToDelete.Count > 0)
                await scheduledTaskRepository.DeleteByIdsAsync(scheduledIdsToDelete);

            if (newScheduledTasks.Count > 0)
                await scheduledTaskRepository.AddRangeAsync(newScheduledTasks);

            var updatedStatuses = 0;
            foreach (var toDo in reschedulableToDos)
            {
                if (toDo.Status != 0)
                    continue;

                var preservedMinutes = preservedMinutesByTaskId.TryGetValue(toDo.Id, out var value)
                    ? value
                    : 0;
                if (!plannedTaskIds.Contains(toDo.Id) && preservedMinutes <= 0)
                    continue;

                toDo.Status = 1;
                await toDoRepository.UpdateAsync(toDo);
                updatedStatuses++;
            }

            return new ToDoPlanningResult(
                SolverStatus: "GreedyScheduled",
                TimeZoneId: timeZone.Id,
                HorizonStartUtc: planningStartUtc,
                HorizonEndUtc: planningEndUtc,
                ConsideredTasks: reschedulableToDos.Count,
                ScheduledTasks: plannedTaskIds.Count,
                CreatedSegments: newScheduledTasks.Count,
                UpdatedStatuses: updatedStatuses,
                PreservedSegments: preservedSegmentsCount);
        }
        finally
        {
            planningLock.Release();
        }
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

                var start = Max(slotStart, planningStartLocal);
                var end = Min(slotEnd, planningEndLocal);
                if (end <= start)
                    continue;

                windows.Add(new PlanWindow(start, end));
            }
        }

        return windows
            .OrderBy(x => x.StartLocal)
            .ToList();
    }

    private static List<LocalInterval> TryScheduleTaskIntervals(
        IReadOnlyList<PlanWindow> windows,
        List<LocalInterval> occupiedIntervals,
        DateTime earliestStartLocal,
        DateTime? deadlineLocal,
        DateTime planningEndLocal,
        int remainingMinutes,
        bool isSplittable)
    {
        var taskIntervals = new List<LocalInterval>();

        if (!isSplittable)
        {
            var singleInterval = FindIntervalForNonSplittable(
                windows,
                occupiedIntervals,
                earliestStartLocal,
                deadlineLocal,
                planningEndLocal,
                remainingMinutes);

            if (singleInterval.HasValue)
            {
                var interval = singleInterval.Value;
                AddOccupiedInterval(occupiedIntervals, interval);
                taskIntervals.Add(interval);
            }

            return taskIntervals;
        }

        var minChunkMinutes = Math.Max(60, (int)Math.Ceiling(remainingMinutes / 2d));
        var pendingMinutes = remainingMinutes;

        if (deadlineLocal.HasValue)
        {
            var beforeEnd = Min(deadlineLocal.Value, planningEndLocal);
            var before = AllocateSplittableSegments(
                windows,
                occupiedIntervals,
                earliestStartLocal,
                beforeEnd,
                pendingMinutes,
                minChunkMinutes);
            taskIntervals.AddRange(before.Segments);
            pendingMinutes = before.RemainingMinutes;
        }

        if (pendingMinutes > 0)
        {
            var afterStart = deadlineLocal.HasValue
                ? Max(earliestStartLocal, deadlineLocal.Value)
                : earliestStartLocal;

            var after = AllocateSplittableSegments(
                windows,
                occupiedIntervals,
                afterStart,
                planningEndLocal,
                pendingMinutes,
                minChunkMinutes);
            taskIntervals.AddRange(after.Segments);
        }

        return taskIntervals;
    }

    private static LocalInterval? FindIntervalForNonSplittable(
        IReadOnlyList<PlanWindow> windows,
        IReadOnlyList<LocalInterval> occupiedIntervals,
        DateTime earliestStartLocal,
        DateTime? deadlineLocal,
        DateTime planningEndLocal,
        int durationMinutes)
    {
        if (deadlineLocal.HasValue)
        {
            var beforeDeadline = FindFirstAvailableInterval(
                windows,
                occupiedIntervals,
                earliestStartLocal,
                Min(deadlineLocal.Value, planningEndLocal),
                durationMinutes);
            if (beforeDeadline.HasValue)
                return beforeDeadline.Value;

            var afterDeadlineStart = Max(earliestStartLocal, deadlineLocal.Value);
            return FindFirstAvailableInterval(
                windows,
                occupiedIntervals,
                afterDeadlineStart,
                planningEndLocal,
                durationMinutes);
        }

        return FindFirstAvailableInterval(
            windows,
            occupiedIntervals,
            earliestStartLocal,
            planningEndLocal,
            durationMinutes);
    }

    private static (List<LocalInterval> Segments, int RemainingMinutes) AllocateSplittableSegments(
        IReadOnlyList<PlanWindow> windows,
        List<LocalInterval> occupiedIntervals,
        DateTime rangeStart,
        DateTime rangeEnd,
        int requiredMinutes,
        int minChunkMinutes)
    {
        var result = new List<LocalInterval>();
        var remaining = requiredMinutes;
        var cursor = rangeStart;

        while (remaining > 0)
        {
            var nextFree = FindFirstFreeInterval(windows, occupiedIntervals, cursor, rangeEnd);
            if (!nextFree.HasValue)
                break;

            var freeInterval = nextFree.Value;
            var freeMinutes = (int)Math.Floor((freeInterval.EndLocal - freeInterval.StartLocal).TotalMinutes);
            if (freeMinutes <= 0)
            {
                cursor = freeInterval.EndLocal;
                continue;
            }

            var chunkMinutes = Math.Min(remaining, freeMinutes);
            if (chunkMinutes < minChunkMinutes && remaining > minChunkMinutes)
            {
                cursor = freeInterval.EndLocal;
                continue;
            }

            var segment = new LocalInterval(
                freeInterval.StartLocal,
                freeInterval.StartLocal.AddMinutes(chunkMinutes));

            result.Add(segment);
            AddOccupiedInterval(occupiedIntervals, segment);
            remaining -= chunkMinutes;
            cursor = segment.EndLocal;
        }

        return (result, remaining);
    }

    private static LocalInterval? FindFirstAvailableInterval(
        IReadOnlyList<PlanWindow> windows,
        IReadOnlyList<LocalInterval> occupiedIntervals,
        DateTime rangeStart,
        DateTime rangeEnd,
        int durationMinutes)
    {
        if (durationMinutes <= 0 || rangeEnd <= rangeStart)
            return null;

        foreach (var window in windows)
        {
            var start = Max(window.StartLocal, rangeStart);
            var end = Min(window.EndLocal, rangeEnd);
            if (end <= start)
                continue;

            var candidateStart = start;
            foreach (var occupied in occupiedIntervals)
            {
                if (occupied.EndLocal <= candidateStart)
                    continue;
                if (occupied.StartLocal >= end)
                    break;

                if (candidateStart.AddMinutes(durationMinutes) <= occupied.StartLocal)
                    return new LocalInterval(candidateStart, candidateStart.AddMinutes(durationMinutes));

                candidateStart = Max(candidateStart, occupied.EndLocal);
                if (candidateStart >= end)
                    break;
            }

            if (candidateStart.AddMinutes(durationMinutes) <= end)
                return new LocalInterval(candidateStart, candidateStart.AddMinutes(durationMinutes));
        }

        return null;
    }

    private static LocalInterval? FindFirstFreeInterval(
        IReadOnlyList<PlanWindow> windows,
        IReadOnlyList<LocalInterval> occupiedIntervals,
        DateTime rangeStart,
        DateTime rangeEnd)
    {
        if (rangeEnd <= rangeStart)
            return null;

        foreach (var window in windows)
        {
            var start = Max(window.StartLocal, rangeStart);
            var end = Min(window.EndLocal, rangeEnd);
            if (end <= start)
                continue;

            var candidateStart = start;
            foreach (var occupied in occupiedIntervals)
            {
                if (occupied.EndLocal <= candidateStart)
                    continue;
                if (occupied.StartLocal >= end)
                    break;

                if (occupied.StartLocal > candidateStart)
                    return new LocalInterval(candidateStart, Min(end, occupied.StartLocal));

                candidateStart = Max(candidateStart, occupied.EndLocal);
                if (candidateStart >= end)
                    break;
            }

            if (candidateStart < end)
                return new LocalInterval(candidateStart, end);
        }

        return null;
    }

    private static void AddOccupiedInterval(List<LocalInterval> occupiedIntervals, LocalInterval interval)
    {
        occupiedIntervals.Add(interval);
        var merged = MergeIntervals(occupiedIntervals);
        occupiedIntervals.Clear();
        occupiedIntervals.AddRange(merged);
    }

    private static List<LocalInterval> MergeIntervals(IEnumerable<LocalInterval> intervals)
    {
        var sorted = intervals
            .OrderBy(x => x.StartLocal)
            .ThenBy(x => x.EndLocal)
            .ToList();

        if (sorted.Count == 0)
            return [];

        var merged = new List<LocalInterval> { sorted[0] };
        for (var i = 1; i < sorted.Count; i++)
        {
            var current = sorted[i];
            var last = merged[^1];

            if (current.StartLocal > last.EndLocal)
            {
                merged.Add(current);
                continue;
            }

            merged[^1] = new LocalInterval(last.StartLocal, Max(last.EndLocal, current.EndLocal));
        }

        return merged;
    }

    private static List<LocalInterval> MapExternalEventsToIntervals(
        IReadOnlyCollection<PlanningCalendarEvent>? externalEvents,
        TimeZoneInfo timeZone,
        DateTime planningStartLocal,
        DateTime planningEndLocal)
    {
        if (externalEvents is null || externalEvents.Count == 0)
            return [];

        var mapped = new List<LocalInterval>();

        foreach (var externalEvent in externalEvents)
        {
            var eventStartLocal = ToUserLocal(externalEvent.Start, timeZone);
            var eventEndLocal = ToUserLocal(externalEvent.End, timeZone);
            if (eventEndLocal <= eventStartLocal)
                continue;

            var start = Max(eventStartLocal, planningStartLocal);
            var end = Min(eventEndLocal, planningEndLocal);
            if (end <= start)
                continue;

            mapped.Add(new LocalInterval(start, end));
        }

        return MergeIntervals(mapped);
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

    private static DateTime Min(DateTime left, DateTime right) => left <= right ? left : right;
    private static DateTime Max(DateTime left, DateTime right) => left >= right ? left : right;

    private readonly record struct PlanWindow(DateTime StartLocal, DateTime EndLocal);
    private readonly record struct LocalInterval(DateTime StartLocal, DateTime EndLocal);
}
