using System.Security.Claims;
using AMApi.Data;
using AMApi.Dtos;
using AMApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AMApi.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController(AppDbContext db) : ControllerBase
{
    private readonly IPasswordHasher<User> _hasher = new PasswordHasher<User>();

    [HttpGet]
    public async Task<IActionResult> List()
        => Ok(await db.Users.OrderBy(u => u.Id)
            .Select(u => new UserResponse(u.Id, u.Username, u.Role, u.CreatedAt)).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { message = "用户名和密码不能为空" });
        if (req.Role != "Admin" && req.Role != "User")
            return BadRequest(new { message = "角色必须是 Admin 或 User" });
        if (await db.Users.AnyAsync(u => u.Username == req.Username))
            return Conflict(new { message = "用户名已存在" });

        var user = new User { Username = req.Username, Role = req.Role };
        user.PasswordHash = _hasher.HashPassword(user, req.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(List), new UserResponse(user.Id, user.Username, user.Role, user.CreatedAt));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var self) && self == id)
            return BadRequest(new { message = "不能删除自己的账户" });
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();
        db.Users.Remove(user);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("{id:int}/password")]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetPasswordRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.NewPassword))
            return BadRequest(new { message = "新密码不能为空" });
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();
        user.PasswordHash = _hasher.HashPassword(user, req.NewPassword);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
