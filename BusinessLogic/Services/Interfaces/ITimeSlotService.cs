using DataAccess.Models;

namespace BusinessLogic.Services.Interfaces;

public interface ITimeSlotService
{
    Task AddAsync(TimeSlot timeSlot);

    Task<bool> UpdateAsync(TimeSlot timeSlot);

    Task<bool> DeleteAsync(int id);

    Task<TimeSlot?> GetByIdAsync(int id);

    Task<IEnumerable<TimeSlot>> GetByTimePlanIdAsync(int timePlanId);
}
