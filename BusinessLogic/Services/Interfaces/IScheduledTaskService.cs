using DataAccess.Models;

namespace BusinessLogic.Services.Interfaces;

public interface IScheduledTaskService
{
    Task AddAsync(ScheduledTask scheduledTask);

    Task<bool> UpdateAsync(ScheduledTask scheduledTask);

    Task<bool> DeleteAsync(int id);

    Task<ScheduledTask?> GetByIdAsync(int id);

    Task<IEnumerable<ScheduledTask>> GetByTaskIdAsync(int taskId);
}
