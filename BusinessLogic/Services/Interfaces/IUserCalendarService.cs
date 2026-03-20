using DataAccess.Models;

namespace BusinessLogic.Services.Interfaces;

public interface IUserCalendarService
{
    Task<UserCalendar> AddAsync(UserCalendar userCalendar);

    Task<bool> UpdateAsync(UserCalendar userCalendar);

    Task<bool> DeleteAsync(int id);

    Task<UserCalendar?> GetByIdAsync(int id);

    Task<IEnumerable<UserCalendar>> GetByUserIdAsync(int userId);
}
