using DataAccess.Models;

namespace DataAccess.Repositories.Interfaces;

public interface IUserCalendarRepository
{
    Task AddAsync(UserCalendar userCalendar);

    Task UpdateAsync(UserCalendar userCalendar);

    Task DeleteAsync(int id);

    Task<UserCalendar?> GetByIdAsync(int id);

    Task<IEnumerable<UserCalendar>> GetByUserIdAsync(int userId);
}
