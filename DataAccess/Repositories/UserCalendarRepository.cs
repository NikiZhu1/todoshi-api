using DataAccess.Models;
using DataAccess.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DataAccess.Repositories;

internal class UserCalendarRepository(AppContext context) : IUserCalendarRepository
{
    public async Task AddAsync(UserCalendar userCalendar)
    {
        await context.UserCalendars.AddAsync(userCalendar);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(UserCalendar userCalendar)
    {
        context.UserCalendars.Update(userCalendar);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var userCalendar = await context.UserCalendars.FindAsync(id);
        if (userCalendar != null)
        {
            context.UserCalendars.Remove(userCalendar);
            await context.SaveChangesAsync();
        }
    }

    public async Task<UserCalendar?> GetByIdAsync(int id)
    {
        return await context.UserCalendars
            .FirstOrDefaultAsync(x => x.UserCalendarId == id);
    }

    public async Task<IEnumerable<UserCalendar>> GetByUserIdAsync(int userId)
    {
        return await context.UserCalendars
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.UserCalendarId)
            .ToListAsync();
    }
}
