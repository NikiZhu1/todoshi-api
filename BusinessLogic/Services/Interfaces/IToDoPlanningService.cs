namespace BusinessLogic.Services.Interfaces;

public interface IToDoPlanningService
{
    Task<ToDoPlanningResult> PlanAsync(
        int userId,
        string? timeZoneId,
        IReadOnlyCollection<PlanningCalendarEvent>? externalEvents = null,
        CancellationToken cancellationToken = default);
}

public sealed record PlanningCalendarEvent(
    string? Title,
    DateTime Start,
    DateTime End);

public sealed record ToDoPlanningResult(
    string SolverStatus,
    string TimeZoneId,
    DateTime HorizonStartUtc,
    DateTime HorizonEndUtc,
    int ConsideredTasks,
    int ScheduledTasks,
    int CreatedSegments,
    int UpdatedStatuses,
    int PreservedSegments);
