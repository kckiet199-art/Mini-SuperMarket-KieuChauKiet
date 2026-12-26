using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniSupermarket.API.Data;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController(
    SupermarketDbContext context) : ControllerBase
{
    // GET: api/users
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await context.Users
            .AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.FullName,
                u.Role,
                u.IsActive
            })
            .ToListAsync();

        return Ok(users);
    }

    // GET: api/users/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var user = await context.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.FullName,
                u.Role,
                u.IsActive
            })
            .FirstOrDefaultAsync();

        if (user == null)
            return NotFound("Không tìm thấy tài khoản.");

        return Ok(user);
    }

    // POST: api/users
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.FullName) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("Vui lòng nhập đầy đủ thông tin.");
        }

        if (request.Role is not
            ("Admin" or "Cashier" or "Warehouse"))
        {
            return BadRequest("Vai trò không hợp lệ.");
        }

        bool exists = await context.Users
            .AnyAsync(u =>
                u.Username == request.Username.Trim());

        if (exists)
            return Conflict("Tên đăng nhập đã tồn tại.");

        var user = new UserAccount
        {
            Username = request.Username.Trim(),
            FullName = request.FullName.Trim(),
            Role = request.Role,
            IsActive = true
        };

        user.PasswordHash = PasswordHashing.HashPassword(
            user,
            request.Password);

        context.Users.Add(user);
        await context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = user.Id },
            new
            {
                user.Id,
                user.Username,
                user.FullName,
                user.Role,
                user.IsActive
            });
    }

    // PUT: api/users/1/reset-password
    [HttpPut("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(
        int id,
        ResetPasswordRequest request)
    {
        var user = await context.Users.FindAsync(id);

        if (user == null)
            return NotFound("Không tìm thấy tài khoản.");

        if (string.IsNullOrWhiteSpace(request.NewPassword))
            return BadRequest("Mật khẩu không hợp lệ.");

        user.PasswordHash = PasswordHashing.HashPassword(
            user,
            request.NewPassword);

        await context.SaveChangesAsync();

        return Ok(new
        {
            message = "Đặt lại mật khẩu thành công."
        });
    }

    // PUT: api/users/1/toggle-status
    [HttpPut("{id:int}/toggle-status")]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var user = await context.Users.FindAsync(id);

        if (user == null)
            return NotFound("Không tìm thấy tài khoản.");

        if (user.Username == User.Identity?.Name)
            return BadRequest("Không thể tự khóa tài khoản.");

        if (user.Role == "Admin" && user.IsActive)
        {
            int activeAdmins = await context.Users.CountAsync(
                u => u.Role == "Admin" && u.IsActive);

            if (activeAdmins <= 1)
                return BadRequest("Không thể khóa Admin cuối cùng.");
        }

        user.IsActive = !user.IsActive;

        await context.SaveChangesAsync();

        return Ok(new
        {
            user.Id,
            user.Username,
            user.IsActive,
            message = user.IsActive
                ? "Đã mở khóa tài khoản."
                : "Đã khóa tài khoản."
        });
    }
}

public sealed class CreateUserRequest
{
    [Required, MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, MinLength(6), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "Cashier";
}

public sealed class ResetPasswordRequest
{
    [Required, MinLength(6), MaxLength(128)]
    public string NewPassword { get; set; } = string.Empty;
}