using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MiniSupermarket.API.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(SymmetricSecurityKey signingKey, SupermarketDbContext db) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto request)
    {
        var user = await db.UserAccounts.AsNoTracking().SingleOrDefaultAsync(account => account.Username == request.Username.Trim());
        if (user is null || !user.IsActive || !PasswordHashing.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { success = false, message = "Sai tài khoản hoặc mật khẩu." });

        var token = new JwtSecurityToken(
            issuer: "MiniSupermarket.API",
            audience: "MiniSupermarket.WinForms",
            claims: new[]
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role)
            },
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return Ok(new
        {
            success = true,
            token = new JwtSecurityTokenHandler().WriteToken(token),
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
