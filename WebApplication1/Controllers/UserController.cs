using BusinessLogic.Services.Interfaces;
using DataAccess;
using DataAccess.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebApplication1.DTOs;

namespace WebApplication1.Controllers;

[ApiController]
[Route("User")]
public class UserController(IUserService userService) : ControllerBase
{
    [HttpGet("all")]
    public async Task<IActionResult> GetAllAsync()
    {
        try
        {
            var users = await userService.GetAllAsync();
            return Ok(users.Select(MapUserToResponse));
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        try
        {
            var user = await userService.GetByIdAsync(id);
            if (user is null)
                return NotFound("User not found");

            return Ok(MapUserToResponse(user));
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("by-username")]
    public async Task<IActionResult> GetByUsernameAsync(string username)
    {
        try
        {
            var user = await userService.GetByUsernameAsync(username);
            if (user is null)
                return NotFound("User not found");

            return Ok(MapUserToResponse(user));
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> LoginAsync(string username, string password)
    {
        try
        {
            var token = await userService.LoginAsync(username, password);
            if (string.IsNullOrEmpty(token))
                return Unauthorized("Invalid username or password");

            return Ok(new { Token = token });
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("register")]
    public async Task<IActionResult> RegisterAsync(string username, string password)
    {
        string token;
        try
        {
            token = await userService.RegisterAsync(username, password);
            if (string.IsNullOrEmpty(token))
                return Conflict("This username is already in use");

            return Ok(new { Token = token });
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("update")]
    [Authorize]
    public async Task<IActionResult> UpdateAsync(int id, [FromBody] UserUpdateDto dto)
    {
        var updated = await userService.GetByIdAsync(id);

        var user = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        int authorizedUserId = int.Parse(user);
        if (updated.Id != authorizedUserId)
            return StatusCode(403, new { error = "You can only edit your own profile" });

        //  обновление имени
        if (!string.IsNullOrWhiteSpace(dto.Name) && dto.Name != updated.Name)
        {
            User? checkname = await userService.GetByUsernameAsync(dto.Name);
            if (checkname is not null)
                return Conflict(new { error = $"Username {dto.Name} is already taken" });

            updated.Name = dto.Name;
        }

        // обновление пароля
        if (!string.IsNullOrWhiteSpace(dto.Password))
        {
            if (string.IsNullOrWhiteSpace(dto.OldPassword))
            {
                return BadRequest(new { error = "Current password is required to set a new password." });
            }

            bool isOldPasswordCorrect = PasswordHasher.VerifyPassword(dto.OldPassword, updated.PasswordHash);

            if (!isOldPasswordCorrect)
            {
                return Unauthorized(new { error = "Current password is incorrect." });
            }

            updated.PasswordHash = PasswordHasher.HashPassword(dto.Password);
        }

        var success = await userService.UpdateAsync(updated);
        if (!success)
            return StatusCode(500, "Failed to update user due to server error.");

        return Ok("Updated");
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        try
        {
            var deleted = await userService.GetByIdAsync(id);

            var user = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int authorizedUserId = int.Parse(user);
            if (deleted.Id != authorizedUserId)
            {
                return StatusCode(403, new
                {
                    error = "You are only allowed to delete your own user profile."
                });
            }

            var success = await userService.DeleteAsync(id);
            if (!success)
                return StatusCode(500, "Failed to delete user due to server error.");

            return Ok("User deleted successfully");
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    private static UserResponseDto MapUserToResponse(User user)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            Name = user.Name,
            Created = user.Created
        };
    }
}
