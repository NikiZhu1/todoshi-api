using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebApplication1.DTOs;

namespace WebApplication1.Controllers;

[ApiController]
[Route("TimePlan")]
[Authorize]
public class TimePlanController(ITimePlanService timePlanService, ITimeSlotService timeSlotService) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        try
        {
            var timePlan = await timePlanService.GetByIdAsync(id);
            if (timePlan is null)
                return NotFound("Time plan not found");

            var slots = await timeSlotService.GetByTimePlanIdAsync(id);
            return Ok(new
            {
                timePlan.Id,
                timePlan.UserId,
                timePlan.Name,
                Slots = slots
            });
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("by-user/{userId:int}")]
    public async Task<IActionResult> GetByUserIdAsync(int userId)
    {
        try
        {
            var plans = await timePlanService.GetByUserIdAsync(userId);
            var result = new List<object>();

            foreach (var plan in plans)
            {
                var slots = await timeSlotService.GetByTimePlanIdAsync(plan.Id);
                result.Add(new
                {
                    plan.Id,
                    plan.UserId,
                    plan.Name,
                    Slots = slots
                });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] TimePlanCreateDto dto)
    {
        try
        {
            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            var timePlan = new TimePlan
            {
                UserId = authorizedUserId.Value,
                Name = dto.Name
            };

            await timePlanService.AddAsync(timePlan);
            return Ok(timePlan);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{timePlanId:int}/slots")]
    public async Task<IActionResult> AddSlotAsync(int timePlanId, [FromBody] TimeSlotCreateDto dto)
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

    [HttpPut("{timePlanId:int}/slots/{slotId:int}")]
    public async Task<IActionResult> UpdateSlotAsync(int timePlanId, int slotId, [FromBody] TimeSlotCreateDto dto)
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

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] TimePlanUpdateDto dto)
    {
        try
        {
            var existingPlan = await timePlanService.GetByIdAsync(id);
            if (existingPlan is null)
                return NotFound("Time plan not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (existingPlan.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only edit your own time plan" });

            existingPlan.Name = dto.Name;

            var success = await timePlanService.UpdateAsync(existingPlan);
            if (!success)
                return StatusCode(500, "Failed to update time plan due to server error.");

            return Ok(existingPlan);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        try
        {
            var existingPlan = await timePlanService.GetByIdAsync(id);
            if (existingPlan is null)
                return NotFound("Time plan not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (existingPlan.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only delete your own time plan" });

            var success = await timePlanService.DeleteAsync(id);
            if (!success)
                return StatusCode(500, "Failed to delete time plan due to server error.");

            return Ok("Time plan deleted successfully");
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
