using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(SymmetricSecurityKey signingKey, IWebHostEnvironment environment) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public IActionResult Login(LoginRequestDto request)
    {
        // Hai tài khoản mẫu chỉ dùng khi chạy bài thực hành ở môi trường Development.
        var role = request.Username switch
        {
            "admin" => "Admin",
            "cashier" => "Cashier",
            _ => null
        };

        if (!environment.IsDevelopment() || role is null || request.Password != "123456")
            return Unauthorized(new { success = false, message = "Sai tài khoản hoặc mật khẩu." });

        var token = new JwtSecurityToken(
            issuer: "MiniSupermarket.API",
            audience: "MiniSupermarket.WinForms",
            claims: new[]
            {
                new Claim(ClaimTypes.Name, request.Username),
                new Claim(ClaimTypes.Role, role)
            },
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return Ok(new { success = true, token = new JwtSecurityTokenHandler().WriteToken(token), role });
    }
}

public sealed class LoginRequestDto
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
