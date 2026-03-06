using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebApplication1.DTOs;

namespace WebApplication1.Controllers;

[ApiController]
[Route("ScheduledTask")]
[Authorize]
public class ScheduledTaskController(IScheduledTaskService scheduledTaskService, IToDoService toDoService) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        try
        {
            var scheduledTask = await scheduledTaskService.GetByIdAsync(id);
            if (scheduledTask is null)
                return NotFound("ScheduledTask not found");

            return Ok(scheduledTask);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("by-task/{taskId:int}")]
    public async Task<IActionResult> GetByTaskIdAsync(int taskId)
    {
        try
        {
            var scheduledTasks = await scheduledTaskService.GetByTaskIdAsync(taskId);
            return Ok(scheduledTasks);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] ScheduledTaskCreateDto dto)
    {
        try
        {
            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (dto.EndTime <= dto.StartTime)
                return BadRequest("EndTime must be greater than StartTime");

            var toDo = await toDoService.GetByIdAsync(dto.TaskId);
            if (toDo is null)
                return NotFound("ToDo not found");

            if (toDo.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only create scheduled tasks for your own ToDo" });

            var scheduledTask = new ScheduledTask
            {
                TaskId = dto.TaskId,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime
            };

            await scheduledTaskService.AddAsync(scheduledTask);
            return Ok(scheduledTask);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] ScheduledTaskUpdateDto dto)
    {
        try
        {
            var existingScheduledTask = await scheduledTaskService.GetByIdAsync(id);
            if (existingScheduledTask is null)
                return NotFound("ScheduledTask not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (dto.EndTime <= dto.StartTime)
                return BadRequest("EndTime must be greater than StartTime");

            var toDo = await toDoService.GetByIdAsync(dto.TaskId);
            if (toDo is null)
                return NotFound("ToDo not found");

            if (toDo.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only update scheduled tasks for your own ToDo" });

            existingScheduledTask.TaskId = dto.TaskId;
            existingScheduledTask.StartTime = dto.StartTime;
            existingScheduledTask.EndTime = dto.EndTime;

            var success = await scheduledTaskService.UpdateAsync(existingScheduledTask);
            if (!success)
                return StatusCode(500, "Failed to update scheduled task due to server error.");

            return Ok(existingScheduledTask);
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
            var existingScheduledTask = await scheduledTaskService.GetByIdAsync(id);
            if (existingScheduledTask is null)
                return NotFound("ScheduledTask not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            var toDo = await toDoService.GetByIdAsync(existingScheduledTask.TaskId);
            if (toDo is null)
                return NotFound("ToDo not found");

            if (toDo.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only delete scheduled tasks for your own ToDo" });

            var success = await scheduledTaskService.DeleteAsync(id);
            if (!success)
                return StatusCode(500, "Failed to delete scheduled task due to server error.");

            return Ok("ScheduledTask deleted successfully");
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
