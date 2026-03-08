using DataAccess.Models;
using DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

internal class ScheduledTaskRepository(AppContext context) : IScheduledTaskRepository
{
    public async Task AddAsync(ScheduledTask scheduledTask)
    {
        await context.ScheduledTasks.AddAsync(scheduledTask);
        await context.SaveChangesAsync();
    }

    public async Task AddRangeAsync(IEnumerable<ScheduledTask> scheduledTasks)
    {
        await context.ScheduledTasks.AddRangeAsync(scheduledTasks);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ScheduledTask scheduledTask)
    {
        context.ScheduledTasks.Update(scheduledTask);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var scheduledTask = await context.ScheduledTasks.FindAsync(id);
        if (scheduledTask != null)
        {
            context.ScheduledTasks.Remove(scheduledTask);
            await context.SaveChangesAsync();
        }
    }

    public async Task DeleteByIdsAsync(IEnumerable<int> ids)
    {
        var idsSet = ids.ToHashSet();
        if (idsSet.Count == 0)
            return;

        var scheduledTasks = await context.ScheduledTasks
            .Where(x => idsSet.Contains(x.Id))
            .ToListAsync();

        if (scheduledTasks.Count == 0)
            return;

        context.ScheduledTasks.RemoveRange(scheduledTasks);
        await context.SaveChangesAsync();
    }

    public async Task<ScheduledTask?> GetByIdAsync(int id)
    {
        return await context.ScheduledTasks
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<IEnumerable<ScheduledTask>> GetByTaskIdAsync(int taskId)
    {
        return await context.ScheduledTasks
            .Where(x => x.TaskId == taskId)
            .ToListAsync();
    }

    public async Task<IEnumerable<ScheduledTask>> GetByTaskIdsAsync(IEnumerable<int> taskIds)
    {
        var idsSet = taskIds.ToHashSet();
        if (idsSet.Count == 0)
            return [];

        return await context.ScheduledTasks
            .Where(x => idsSet.Contains(x.TaskId))
            .ToListAsync();
    }
}
