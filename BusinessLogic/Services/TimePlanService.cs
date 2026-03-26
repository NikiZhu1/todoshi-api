using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using DataAccess.Repositories.Interfaces;

namespace BusinessLogic.Services;

internal class TimePlanService(ITimePlanRepository timePlanRepository) : ITimePlanService
{
    public async Task AddAsync(TimePlan timePlan)
    {
        await timePlanRepository.AddAsync(timePlan);
    }

    public async Task<bool> UpdateAsync(TimePlan timePlan)
    {
        var existingTimePlan = await timePlanRepository.GetByIdAsync(timePlan.Id);
        if (existingTimePlan == null)
            return false;

        await timePlanRepository.UpdateAsync(timePlan);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existingTimePlan = await timePlanRepository.GetByIdAsync(id);
        if (existingTimePlan == null)
            return false;

        if (existingTimePlan.IsDefault)
            throw new InvalidOperationException("Default time plan cannot be deleted.");

        var defaultTimePlan = await timePlanRepository.GetDefaultByUserIdAsync(existingTimePlan.UserId);
        if (defaultTimePlan == null)
            throw new InvalidOperationException("Default time plan was not found.");

        await timePlanRepository.ReassignToDosAsync(existingTimePlan.Id, defaultTimePlan.Id);

        await timePlanRepository.DeleteAsync(id);
        return true;
    }

    public async Task<TimePlan?> GetByIdAsync(int id)
    {
        return await timePlanRepository.GetByIdAsync(id);
    }

    public async Task<IEnumerable<TimePlan>> GetByUserIdAsync(int userId)
    {
        return await timePlanRepository.GetByUserIdAsync(userId);
    }

    public async Task<TimePlan?> GetByIdWithSlotsAsync(int id)
    {
        return await timePlanRepository.GetByIdWithSlotsAsync(id);
    }

    public async Task<IEnumerable<TimePlan>> GetByUserIdWithSlotsAsync(int userId)
    {
        return await timePlanRepository.GetByUserIdWithSlotsAsync(userId);
    }
}
