using DataAccess.Models;
using DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

internal class TimePlanRepository(AppContext context) : ITimePlanRepository
{
    public async Task AddAsync(TimePlan timePlan)
    {
        await context.TimePlans.AddAsync(timePlan);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(TimePlan timePlan)
    {
        context.TimePlans.Update(timePlan);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var timePlan = await context.TimePlans.FindAsync(id);
        if (timePlan != null)
        {
            context.TimePlans.Remove(timePlan);
            await context.SaveChangesAsync();
        }
    }

    public async Task<TimePlan?> GetByIdAsync(int id)
    {
        return await context.TimePlans
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<IEnumerable<TimePlan>> GetByUserIdAsync(int userId)
    {
        return await context.TimePlans
            .Where(x => x.UserId == userId)
            .ToListAsync();
    }

    public async Task<TimePlan?> GetByIdWithSlotsAsync(int id)
    {
        return await context.TimePlans
            .Include(x => x.Slots)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<IEnumerable<TimePlan>> GetByUserIdWithSlotsAsync(int userId)
    {
        return await context.TimePlans
            .Include(x => x.Slots)
            .Where(x => x.UserId == userId)
            .ToListAsync();
    }

    public async Task<TimePlan?> GetDefaultByUserIdAsync(int userId)
    {
        return await context.TimePlans
            .FirstOrDefaultAsync(x => x.UserId == userId && x.IsDefault);
    }

    public async Task ReassignToDosAsync(int sourceTimePlanId, int targetTimePlanId)
    {
        await context.ToDos
            .Where(x => x.TimePlanId == sourceTimePlanId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.TimePlanId, targetTimePlanId)
                .SetProperty(x => x.Status, 0));
    }
}
