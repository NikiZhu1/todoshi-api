using DataAccess.Models;

namespace DataAccess.Repositories.Interfaces;

public interface IScheduledTaskRepository
{
    Task AddAsync(ScheduledTask scheduledTask);

    Task AddRangeAsync(IEnumerable<ScheduledTask> scheduledTasks);

    Task UpdateAsync(ScheduledTask scheduledTask);

    Task DeleteAsync(int id);

    Task DeleteByIdsAsync(IEnumerable<int> ids);

    Task<ScheduledTask?> GetByIdAsync(int id);

    Task<IEnumerable<ScheduledTask>> GetByTaskIdAsync(int taskId);

    Task<IEnumerable<ScheduledTask>> GetByTaskIdsAsync(IEnumerable<int> taskIds);
}
