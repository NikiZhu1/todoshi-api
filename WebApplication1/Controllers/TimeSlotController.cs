using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebApplication1.DTOs;

namespace WebApplication1.Controllers;

[ApiController]
[Route("api/timeslot")]
[Authorize]
public class TimeSlotController(ITimeSlotService timeSlotService, ITimePlanService timePlanService) : ControllerBase
{
    [HttpGet("by-timeplan/{timePlanId:int}")]
    public async Task<IActionResult> GetByTimePlanIdAsync(int timePlanId)
    {
        try
        {
            var timePlan = await timePlanService.GetByIdAsync(timePlanId);
            if (timePlan is null)
                return NotFound("Time plan not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (timePlan.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only access your own time plan slots" });

            var slots = await timeSlotService.GetByTimePlanIdAsync(timePlanId);
            return Ok(slots);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{timePlanId:int}")]
    public async Task<IActionResult> AddAsync(int timePlanId, [FromBody] TimeSlotCreateDto dto)
    {
        try
        {
            var timePlan = await timePlanService.GetByIdAsync(timePlanId);
            if (timePlan is null)
                return NotFound("Time plan not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (timePlan.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only edit your own time plan" });

            if (dto.DayOfWeek < 0 || dto.DayOfWeek > 6)
                return BadRequest("DayOfWeek must be in range 0..6");

            if (dto.EndTime <= dto.StartTime)
                return BadRequest("EndTime must be greater than StartTime");

            var timeSlot = new TimeSlot
            {
                TimePlanId = timePlanId,
                DayOfWeek = dto.DayOfWeek,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime
            };

            await timeSlotService.AddAsync(timeSlot);
            return Ok(timeSlot);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("{timePlanId:int}/{slotId:int}")]
    public async Task<IActionResult> UpdateAsync(int timePlanId, int slotId, [FromBody] TimeSlotCreateDto dto)
    {
        try
        {
            var timePlan = await timePlanService.GetByIdAsync(timePlanId);
            if (timePlan is null)
                return NotFound("Time plan not found");

            var existingSlot = await timeSlotService.GetByIdAsync(slotId);
            if (existingSlot is null || existingSlot.TimePlanId != timePlanId)
                return NotFound("Time slot not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (timePlan.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only edit your own time plan" });

            if (dto.DayOfWeek < 0 || dto.DayOfWeek > 6)
                return BadRequest("DayOfWeek must be in range 0..6");

            if (dto.EndTime <= dto.StartTime)
                return BadRequest("EndTime must be greater than StartTime");

            existingSlot.DayOfWeek = dto.DayOfWeek;
            existingSlot.StartTime = dto.StartTime;
            existingSlot.EndTime = dto.EndTime;

            var success = await timeSlotService.UpdateAsync(existingSlot);
            if (!success)
                return StatusCode(500, "Failed to update time slot due to server error.");

            return Ok(existingSlot);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("{timePlanId:int}/{slotId:int}")]
    public async Task<IActionResult> DeleteAsync(int timePlanId, int slotId)
    {
        try
        {
            var timePlan = await timePlanService.GetByIdAsync(timePlanId);
            if (timePlan is null)
                return NotFound("Time plan not found");

            var existingSlot = await timeSlotService.GetByIdAsync(slotId);
            if (existingSlot is null || existingSlot.TimePlanId != timePlanId)
                return NotFound("Time slot not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (timePlan.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only delete slots in your own time plan" });

            var success = await timeSlotService.DeleteAsync(slotId);
            if (!success)
                return StatusCode(500, "Failed to delete time slot due to server error.");

            return Ok("Time slot deleted successfully");
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    private int? GetAuthorizedUserId()
    {
        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdValue, out var userId))
            return null;

        return userId;
    }
}
