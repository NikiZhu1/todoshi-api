using DataAccess.Models;

namespace DataAccess.Repositories.Interfaces;

public interface IScheduledTaskRepository
{
    Task AddAsync(ScheduledTask scheduledTask);

    Task UpdateAsync(ScheduledTask scheduledTask);

    Task DeleteAsync(int id);

    Task<ScheduledTask?> GetByIdAsync(int id);

    Task<IEnumerable<ScheduledTask>> GetByTaskIdAsync(int taskId);
}
