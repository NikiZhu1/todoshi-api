using DataAccess.Models;
using DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

internal class TimeSlotRepository(AppContext context) : ITimeSlotRepository
{
    public async Task AddAsync(TimeSlot timeSlot)
    {
        await context.TimeSlots.AddAsync(timeSlot);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(TimeSlot timeSlot)
    {
        context.TimeSlots.Update(timeSlot);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var timeSlot = await context.TimeSlots.FindAsync(id);
        if (timeSlot != null)
        {
            context.TimeSlots.Remove(timeSlot);
            await context.SaveChangesAsync();
        }
    }

    public async Task<TimeSlot?> GetByIdAsync(int id)
    {
        return await context.TimeSlots
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<IEnumerable<TimeSlot>> GetByTimePlanIdAsync(int timePlanId)
    {
        return await context.TimeSlots
            .Where(x => x.TimePlanId == timePlanId)
            .ToListAsync();
    }
}
