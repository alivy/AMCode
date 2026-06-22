using System.Security.Claims;
using AMApi.Data;
using AMApi.Dtos;
using AMApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AMApi.Controllers;

[ApiController]
[Route("api/permissions")]
[Authorize]
public class PermissionsController(AppDbContext db) : ControllerBase
{
    [HttpGet("pages")]
    public IActionResult GetPages()
        => Ok(SystemPages.All.Select(p => new PageDefinitionResponse(p.Key, p.Name, p.Icon)));

    [HttpGet("users/{userId:int}")]
    public async Task<IActionResult> GetUserPermissions(int userId)
    {
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var selfId);
        if (!User.IsInRole("Admin") && selfId != userId) return Forbid();
        var keys = await db.PagePermissions
            .Where(p => p.UserId == userId)
            .Select(p => p.PageKey)
            .ToListAsync();
        return Ok(new UserPermissionsResponse(userId, keys));
    }

    [HttpGet("users/{userId:int}/full")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetUserPermissionsFull(int userId)
    {
        var perms = await db.PagePermissions
            .Where(p => p.UserId == userId)
            .Select(p => new PermissionResponse(p.Id, p.UserId, p.PageKey))
            .ToListAsync();
        return Ok(perms);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Grant([FromBody] GrantPermissionRequest req)
    {
        if (!SystemPages.All.Any(p => p.Key == req.PageKey))
            return BadRequest(new { message = "未知的页面键" });
        if (!await db.Users.AnyAsync(u => u.Id == req.UserId))
            return NotFound(new { message = "用户不存在" });
        if (await db.PagePermissions.AnyAsync(p => p.UserId == req.UserId && p.PageKey == req.PageKey))
            return Conflict(new { message = "权限已存在" });

        var perm = new PagePermission { UserId = req.UserId, PageKey = req.PageKey };
        db.PagePermissions.Add(perm);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetUserPermissions), new { userId = req.UserId },
            new PermissionResponse(perm.Id, perm.UserId, perm.PageKey));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Revoke(int id)
    {
        var perm = await db.PagePermissions.FindAsync(id);
        if (perm is null) return NotFound();
        db.PagePermissions.Remove(perm);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
