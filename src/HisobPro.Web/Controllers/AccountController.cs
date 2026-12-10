using HisobPro.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HisobPro.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/auth/profile")]
public sealed class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signInManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        return Ok(new AccountProfile(user.Id, user.FullName, user.Email, user.EmailConfirmed));
    }

    [HttpPut]
    public async Task<IActionResult> Update(UpdateAccountProfileRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 160)
            return BadRequest(new { error = "Full name is required and must be at most 160 characters." });
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        user.FullName = request.FullName.Trim();
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        return Ok(new AccountProfile(user.Id, user.FullName, user.Email, user.EmailConfirmed));
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
            return BadRequest(new { error = "Current and new passwords are required." });
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        return NoContent();
    }

    [HttpPost("~/api/auth/signout")]
    public async Task<IActionResult> SignOutCurrent()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }
}

public sealed record UpdateAccountProfileRequest(string FullName);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record AccountProfile(Guid Id, string FullName, string? Email, bool EmailConfirmed);
