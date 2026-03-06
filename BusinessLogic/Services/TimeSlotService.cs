using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using DataAccess.Repositories.Interfaces;

namespace BusinessLogic.Services;

internal class TimeSlotService(ITimeSlotRepository timeSlotRepository) : ITimeSlotService
{
    public async Task AddAsync(TimeSlot timeSlot)
    {
        var existingSlots = await timeSlotRepository.GetByTimePlanIdAsync(timeSlot.TimePlanId);
        if (existingSlots.Any(x => x.DayOfWeek == timeSlot.DayOfWeek))
            throw new InvalidOperationException("This time plan have time slot for this day already");

        await timeSlotRepository.AddAsync(timeSlot);
    }

    public async Task<bool> UpdateAsync(TimeSlot timeSlot)
    {
        var existingTimeSlot = await timeSlotRepository.GetByIdAsync(timeSlot.Id);
        if (existingTimeSlot == null)
            return false;

        var existingSlots = await timeSlotRepository.GetByTimePlanIdAsync(timeSlot.TimePlanId);
        if (existingSlots.Any(x => x.DayOfWeek == timeSlot.DayOfWeek && x.Id != timeSlot.Id))
            throw new InvalidOperationException("This time plan have time slot for this day already");

        await timeSlotRepository.UpdateAsync(timeSlot);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existingTimeSlot = await timeSlotRepository.GetByIdAsync(id);
        if (existingTimeSlot == null)
            return false;

        await timeSlotRepository.DeleteAsync(id);
        return true;
    }

    public async Task<TimeSlot?> GetByIdAsync(int id)
    {
        return await timeSlotRepository.GetByIdAsync(id);
    }

    public async Task<IEnumerable<TimeSlot>> GetByTimePlanIdAsync(int timePlanId)
    {
        return await timeSlotRepository.GetByTimePlanIdAsync(timePlanId);
    }
}
