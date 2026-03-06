using DataAccess.Models;

namespace DataAccess.Repositories.Interfaces;

public interface ITimeSlotRepository
{
    Task AddAsync(TimeSlot timeSlot);

    Task UpdateAsync(TimeSlot timeSlot);

    Task DeleteAsync(int id);

    Task<TimeSlot?> GetByIdAsync(int id);

    Task<IEnumerable<TimeSlot>> GetByTimePlanIdAsync(int timePlanId);
}
