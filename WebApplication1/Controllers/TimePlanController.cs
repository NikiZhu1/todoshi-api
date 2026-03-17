using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebApplication1.DTOs;

namespace WebApplication1.Controllers;

[ApiController]
[Route("api/timeplan")]
[Authorize]
public class TimePlanController(ITimePlanService timePlanService) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        try
        {
            var timePlan = await timePlanService.GetByIdWithSlotsAsync(id);
            if (timePlan is null)
                return NotFound("Time plan not found");

            return Ok(timePlan);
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
            var plans = await timePlanService.GetByUserIdWithSlotsAsync(userId);
            return Ok(plans);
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
                Name = dto.Name,
                IsDefault = dto.IsDefault
            };

            await timePlanService.AddAsync(timePlan);
            return Ok(timePlan);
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

            if (!string.IsNullOrWhiteSpace(dto.Name))
                existingPlan.Name = dto.Name;

            if (dto.IsDefault.HasValue)
                existingPlan.IsDefault = dto.IsDefault.Value;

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
