using DataAccess.Models;

namespace BusinessLogic.Services.Interfaces;

public interface ITimePlanService
{
    Task AddAsync(TimePlan timePlan);

    Task<bool> UpdateAsync(TimePlan timePlan);

    Task<bool> DeleteAsync(int id);

    Task<TimePlan?> GetByIdAsync(int id);

    Task<IEnumerable<TimePlan>> GetByUserIdAsync(int userId);

    Task<TimePlan?> GetByIdWithSlotsAsync(int id);

    Task<IEnumerable<TimePlan>> GetByUserIdWithSlotsAsync(int userId);
}
