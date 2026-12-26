using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniSupermarket.API.Data;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    SymmetricSecurityKey signingKey,
    SupermarketDbContext context) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto request)
    {
        string username = request.Username.Trim();

        // Tìm tài khoản trực tiếp trong SQL Server
        var user = await context.Users
            .FirstOrDefaultAsync(u => u.Username == username);

        // Kiểm tra tài khoản tồn tại và đang hoạt động
        if (user == null || !user.IsActive)
        {
            return Unauthorized(new
            {
                success = false,
                message = "Sai tài khoản hoặc mật khẩu."
            });
        }

        // Kiểm tra mật khẩu trong database
        var result = PasswordHashing.VerifyPassword(
            user,
            request.Password
        );

        if (result == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new
            {
                success = false,
                message = "Sai tài khoản hoặc mật khẩu."
            });
        }

        // Kiểm tra vai trò
        if (user.Role is not ("Admin" or "Cashier" or "Warehouse"))
        {
            return Unauthorized(new
            {
                success = false,
                message = "Vai trò không hợp lệ."
            });
        }

        // Nâng cấp mật khẩu SHA256 cũ nếu cần
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = PasswordHashing.HashPassword(
                user,
                request.Password
            );

            await context.SaveChangesAsync();
        }

        // Tạo JWT từ thông tin tài khoản trong SQL Server
        var token = new JwtSecurityToken(
            issuer: "MiniSupermarket.API",
            audience: "MiniSupermarket.WinForms",

            claims: new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.Id.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    user.Username),

                new Claim(
                    ClaimTypes.Role,
                    user.Role),

                new Claim(
                    "FullName",
                    user.FullName)
            },

            expires: DateTime.UtcNow.AddHours(2),

            signingCredentials: new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256)
        );

        return Ok(new
        {
            success = true,
            token = new JwtSecurityTokenHandler().WriteToken(token),
            userId = user.Id,
            username = user.Username,
            fullName = user.FullName,
            role = user.Role
        });
    }
}

public sealed class LoginRequestDto
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}