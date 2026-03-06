using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using DataAccess.Repositories.Interfaces;

namespace BusinessLogic.Services;

internal class ScheduledTaskService(IScheduledTaskRepository scheduledTaskRepository) : IScheduledTaskService
{
    public async Task AddAsync(ScheduledTask scheduledTask)
    {
        await scheduledTaskRepository.AddAsync(scheduledTask);
    }

    public async Task<bool> UpdateAsync(ScheduledTask scheduledTask)
    {
        var existingScheduledTask = await scheduledTaskRepository.GetByIdAsync(scheduledTask.Id);
        if (existingScheduledTask == null)
            return false;

        await scheduledTaskRepository.UpdateAsync(scheduledTask);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existingScheduledTask = await scheduledTaskRepository.GetByIdAsync(id);
        if (existingScheduledTask == null)
            return false;

        await scheduledTaskRepository.DeleteAsync(id);
        return true;
    }

    public async Task<ScheduledTask?> GetByIdAsync(int id)
    {
        return await scheduledTaskRepository.GetByIdAsync(id);
    }

    public async Task<IEnumerable<ScheduledTask>> GetByTaskIdAsync(int taskId)
    {
        return await scheduledTaskRepository.GetByTaskIdAsync(taskId);
    }
}
