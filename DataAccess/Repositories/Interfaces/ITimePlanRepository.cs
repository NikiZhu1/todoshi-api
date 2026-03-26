using DataAccess.Models;

namespace DataAccess.Repositories.Interfaces;

public interface ITimePlanRepository
{
    Task AddAsync(TimePlan timePlan);

    Task UpdateAsync(TimePlan timePlan);

    Task DeleteAsync(int id);

    Task<TimePlan?> GetByIdAsync(int id);

    Task<IEnumerable<TimePlan>> GetByUserIdAsync(int userId);

    Task<TimePlan?> GetByIdWithSlotsAsync(int id);

    Task<IEnumerable<TimePlan>> GetByUserIdWithSlotsAsync(int userId);

    Task<TimePlan?> GetDefaultByUserIdAsync(int userId);

    Task ReassignToDosAsync(int sourceTimePlanId, int targetTimePlanId);
}
