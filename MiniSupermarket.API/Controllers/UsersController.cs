using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MiniSupermarket.API.Data;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public sealed class UsersController(SupermarketDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await db.UserAccounts.AsNoTracking().OrderBy(user => user.UserAccountId)
            .Select(user => new UserListItem(user.UserAccountId, user.Username, user.FullName, user.Role, user.IsActive))
            .ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Trim().Length > 50
            || string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 100
            || string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6 || request.Password.Length > 128
            || !IsRoleValid(request.Role))
            return BadRequest(new { message = "Kiểm tra tên đăng nhập (tối đa 50 ký tự), họ tên (tối đa 100), mật khẩu (6–128 ký tự) và vai trò." });
        var username = request.Username.Trim();
        if (await db.UserAccounts.AnyAsync(user => user.Username == username))
            return Conflict(new { message = "Tên đăng nhập đã tồn tại." });
        var user = new UserAccount
        {
            Username = username,
            FullName = request.FullName.Trim(),
            Role = request.Role,
            PasswordHash = PasswordHashing.Hash(request.Password),
            IsActive = true
        };
        db.UserAccounts.Add(user);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { message = "Tên đăng nhập đã tồn tại." });
        }
        return CreatedAtAction(nameof(GetAll), new UserListItem(user.UserAccountId, user.Username, user.FullName, user.Role, user.IsActive));
    }

    [HttpPut("{id:int}/password")]
    public async Task<IActionResult> ResetPassword(int id, ResetPasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6 || request.Password.Length > 128)
            return BadRequest(new { message = "Mật khẩu mới phải dài từ 6 đến 128 ký tự." });
        var user = await db.UserAccounts.FindAsync(id);
        if (user is null)
            return NotFound(new { message = "Không tìm thấy tài khoản." });
        user.PasswordHash = PasswordHashing.Hash(request.Password);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, SetUserStatusRequest request)
    {
        var user = await db.UserAccounts.FindAsync(id);
        if (user is null)
            return NotFound(new { message = "Không tìm thấy tài khoản." });
        if (user.IsActive && !request.IsActive)
        {
            if (user.Username == User.FindFirstValue(ClaimTypes.Name))
                return BadRequest(new { message = "Không thể khóa tài khoản đang đăng nhập." });
            if (user.Role == "Admin" && await db.UserAccounts.CountAsync(account => account.IsActive && account.Role == "Admin") <= 1)
                return Conflict(new { message = "Không thể khóa Admin hoạt động cuối cùng." });
        }
        user.IsActive = request.IsActive;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static bool IsRoleValid(string? role) => role is "Admin" or "Cashier" or "Warehouse";
}

public sealed record UserListItem(int UserAccountId, string Username, string FullName, string Role, bool IsActive);
public sealed record CreateUserRequest(string Username, string FullName, string Password, string Role);
public sealed record ResetPasswordRequest(string Password);
public sealed record SetUserStatusRequest(bool IsActive);
