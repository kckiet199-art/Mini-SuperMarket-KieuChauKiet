using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniSupermarket.API.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<SupermarketDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection.")));
var secret = builder.Configuration["JwtSettings:Secret"];
if (secret is null && !builder.Environment.IsDevelopment())
    throw new InvalidOperationException("Hãy cấu hình JwtSettings:Secret.");

var keyBytes = secret is null ? RandomNumberGenerator.GetBytes(32) : Encoding.UTF8.GetBytes(secret);
if (keyBytes.Length < 32)
    throw new InvalidOperationException("JwtSettings:Secret phải có ít nhất 32 byte.");

var signingKey = new SymmetricSecurityKey(keyBytes);
builder.Services.AddSingleton(signingKey);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            ValidateIssuer = true,
            ValidIssuer = "MiniSupermarket.API",
            ValidateAudience = true,
            ValidAudience = "MiniSupermarket.WinForms",
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                string? username = context.Principal?.FindFirstValue(ClaimTypes.Name);
                string? role = context.Principal?.FindFirstValue(ClaimTypes.Role);
                var db = context.HttpContext.RequestServices.GetRequiredService<SupermarketDbContext>();
                bool active = username is not null && role is not null
                    && await db.UserAccounts.AsNoTracking().AnyAsync(user =>
                        user.Username == username && user.Role == role && user.IsActive);
                if (!active)
                    context.Fail("Tài khoản đã bị khóa hoặc không còn hợp lệ.");
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Dán token nhận được từ POST /api/auth/login."
    });
    options.OperationFilter<MiniSupermarket.API.Swagger.BearerOperationFilter>();
});

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
