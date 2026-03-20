using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebApplication1.DTOs;

namespace WebApplication1.Controllers;

[ApiController]
[Route("api/user-calendar")]
public class UserCalendarController(IUserCalendarService userCalendarService) : ControllerBase
{
    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        try
        {
            var calendar = await userCalendarService.GetByIdAsync(id);
            if (calendar is null)
                return NotFound("Calendar not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (calendar.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only access your own calendar" });

            calendar = MapCalendarLinkForResponse(calendar);
            return Ok(calendar);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("by-user/{userId:int}")]
    [Authorize]
    public async Task<IActionResult> GetByUserIdAsync(int userId)
    {
        try
        {
            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (userId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only access your own calendars" });

            var calendars = await userCalendarService.GetByUserIdAsync(userId);
            var mappedCalendars = calendars.Select(MapCalendarLinkForResponse).ToList();
            return Ok(mappedCalendars);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("get-ics")]
    public async Task<IActionResult> GetCalendar(int calendarId)
    {
        try
        {
            var calendar = await userCalendarService.GetByIdAsync(calendarId);
            if (calendar is null)
                return NotFound("Calendar not found");

            if (calendar.Format != "ics")
                return StatusCode(400, new { error = "Calendar format is not ICS" });

            using var http = new HttpClient();
            var data = await http.GetStringAsync(calendar.Link);

            return Content(data, "text/calendar");
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateAsync([FromBody] UserCalendarCreateDto dto)
    {
        try
        {
            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            var calendar = new UserCalendar
            {
                UserId = authorizedUserId.Value,
                Title = dto.Title,
                Format = dto.Format,
                Link = dto.Link
            };

            var createdCalendar = await userCalendarService.AddAsync(calendar);
            return Ok(createdCalendar);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("{id:int}")]
    [Authorize]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] UserCalendarUpdateDto dto)
    {
        try
        {
            var existingCalendar = await userCalendarService.GetByIdAsync(id);
            if (existingCalendar is null)
                return NotFound("Calendar not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (existingCalendar.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only edit your own calendar" });

            Console.WriteLine("Обновляем.", existingCalendar, dto);

            // название обновляем всегда
            existingCalendar.Title = dto.Title;

            // ссылку и формат обновляем только если ссылка передана
            if (!string.IsNullOrWhiteSpace(dto.Link))
            {
                existingCalendar.Link = dto.Link;
                existingCalendar.Format = dto.Format;
            }

            var success = await userCalendarService.UpdateAsync(existingCalendar);
            if (!success)
                return StatusCode(500, "Failed to update calendar due to server error.");

            var calendar = MapCalendarLinkForResponse(existingCalendar);
            return Ok(calendar);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        try
        {
            var existingCalendar = await userCalendarService.GetByIdAsync(id);
            if (existingCalendar is null)
                return NotFound("Calendar not found");

            var authorizedUserId = GetAuthorizedUserId();
            if (authorizedUserId is null)
                return Unauthorized("Invalid token");

            if (existingCalendar.UserId != authorizedUserId.Value)
                return StatusCode(403, new { error = "You can only delete your own calendar" });

            var success = await userCalendarService.DeleteAsync(id);
            if (!success)
                return StatusCode(500, "Failed to delete calendar due to server error.");

            return Ok("Calendar deleted successfully");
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

    private UserCalendar MapCalendarLinkForResponse(UserCalendar calendar)
    {
        if (!string.Equals(calendar.Format, "ics", StringComparison.OrdinalIgnoreCase))
            return calendar;

        return new UserCalendar
        {
            UserCalendarId = calendar.UserCalendarId,
            UserId = calendar.UserId,
            Title = calendar.Title,
            Format = calendar.Format,
            Link = $"{Request.Scheme}://{Request.Host}/api/user-calendar/get-ics?calendarId={calendar.UserCalendarId}"
        };
    }
}
