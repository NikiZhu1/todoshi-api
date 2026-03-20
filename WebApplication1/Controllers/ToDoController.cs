using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebApplication1.DTOs;

namespace WebApplication1.Controllers;

[ApiController]
[Route("api/todo")]
[Authorize]
public class ToDoController(
    IToDoService toDoService,
    ITimePlanService timePlanService,
    IToDoPlanningService toDoPlanningService) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        try
        {
            var toDo = await toDoService.GetByIdAsync(id);
            if (toDo is null)
                return NotFound("ToDo not found");

            return Ok(toDo);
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
            var toDos = await toDoService.GetByUserIdAsync(userId);
            return Ok(toDos);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] ToDoCreateDto dto)
    {
        try
        {
            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            // if (dto.TimePlanId <= 0)
            //     return BadRequest("TimePlanId must be greater than 0.");

            if (dto.Priority is < 0 or > 2)
                return BadRequest("Priority must be in range 0..2.");

            if (dto.TimePlanId > 0)
            {
                var createTimePlan = await timePlanService.GetByIdAsync(dto.TimePlanId);
                if (createTimePlan is null)
                    return BadRequest("Specified TimePlan does not exist.");
                
                if (createTimePlan.UserId != authorizedUserId.Value)
                    return StatusCode(403, new { error = "You can only use your own TimePlan" });
            }
            
            var toDo = new ToDo
            {
                UserId = authorizedUserId.Value,
                TimePlanId = dto.TimePlanId,
                Title = dto.Title,
                Notes = dto.Notes ?? string.Empty,
                EstimatedDurationMinutes = dto.EstimatedDurationMinutes,
                EarliestStart = dto.EarliestStart,
                Deadline = dto.Deadline,
                IsSplittable = dto.IsSplittable,
                IsPinned = dto.IsPinned,
                Status = dto.Status,
                Priority = (ToDoPriority)dto.Priority,
                Color = dto.Color,
                Created = DateTime.UtcNow
            };

            await toDoService.AddAsync(toDo);
            return Ok(toDo);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("plan")]
    public async Task<IActionResult> PlanAsync(
        [FromBody] List<PlanningEventDto>? events,
        [FromQuery] string? timeZoneId = null)
    {
        try
        {
            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            var planningEvents = events?
                .Select(x => new PlanningCalendarEvent(
                    x.Title,
                    x.Start,
                    x.End))
                .ToList();

            var result = await toDoPlanningService.PlanAsync(authorizedUserId.Value, timeZoneId, planningEvents);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] ToDoUpdateDto dto)
    {
        var existingToDo = await toDoService.GetByIdAsync(id);
        if (existingToDo is null)
            return NotFound("ToDo not found");

        var authorizedUserId = GetAuthorizedUserId();
        if (authorizedUserId is null)
            return Unauthorized("Invalid token");

        if (existingToDo.UserId != authorizedUserId.Value)
            return StatusCode(403, new { error = "You can only update your own ToDo" });

        if (dto.TimePlanId <= 0)
            return BadRequest("TimePlanId must be greater than 0.");
        if (dto.Priority is < 0 or > 2)
            return BadRequest("Priority must be in range 0..2.");
        
        var updateTimePlan = await timePlanService.GetByIdAsync(dto.TimePlanId);
        if (updateTimePlan is null)
            return BadRequest("Specified TimePlan does not exist.");
        
        if (updateTimePlan.UserId != authorizedUserId.Value)
            return StatusCode(403, new { error = "You can only use your own TimePlan" });

        try
        {
            existingToDo.Title = dto.Title;
            existingToDo.TimePlanId = dto.TimePlanId;
            existingToDo.Notes = dto.Notes ?? string.Empty;
            existingToDo.EstimatedDurationMinutes = dto.EstimatedDurationMinutes;
            existingToDo.EarliestStart = dto.EarliestStart;
            existingToDo.Deadline = dto.Deadline;
            existingToDo.IsSplittable = dto.IsSplittable;
            existingToDo.IsPinned = dto.IsPinned;
            existingToDo.Status = dto.Status;
            existingToDo.Priority = (ToDoPriority)dto.Priority;
            existingToDo.Color = dto.Color;

            var success = await toDoService.UpdateAsync(existingToDo);
            if (!success)
                return StatusCode(500, "Failed to update ToDo due to server error.");

            return Ok(existingToDo);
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
            var existingToDo = await toDoService.GetByIdAsync(id);
            if (existingToDo is null)
                return NotFound("ToDo not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (existingToDo.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only delete your own ToDo" });

            var success = await toDoService.DeleteAsync(id);
            if (!success)
                return StatusCode(500, "Failed to delete ToDo due to server error.");

            return Ok("ToDo deleted successfully");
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
