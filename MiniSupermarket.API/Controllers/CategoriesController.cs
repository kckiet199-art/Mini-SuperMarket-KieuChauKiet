using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MiniSupermarket.API.Data;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize]
public class CategoriesController(SupermarketDbContext db) : ControllerBase
{
    [HttpGet("admin-dashboard")]
    [Authorize(Roles = "Admin")]
    public IActionResult GetAdminDashboard()
    {
        return Ok(new { message = "Chào mừng Admin!" });
    }

    [HttpGet("staff-pos")]
    [Authorize(Roles = "Admin,Cashier")]
    public IActionResult GetStaffPos()
    {
        return Ok(new { message = "Màn hình POS thu ngân đã sẵn sàng." });
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await db.Categories.AsNoTracking().OrderBy(x => x.CategoryId).ToListAsync());
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await db.Categories.FindAsync(id);
        return item is null ? NotFound(new { message = "Không tìm thấy nhóm hàng." }) : Ok(item);
    }

    [HttpGet("search")]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> Search([FromQuery] string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            return await GetAll();

        keyword = keyword.Trim();
        var matches = db.Categories.AsNoTracking().Where(x => x.CategoryName.Contains(keyword));
        return Ok(await matches.OrderBy(x => x.CategoryId).ToListAsync());
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> Create(Category item)
    {
        item.CategoryId = 0;
        item.CategoryName = item.CategoryName.Trim();
        db.Categories.Add(item);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = item.CategoryId }, item);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> Update(int id, Category item)
    {
        var existing = await db.Categories.FindAsync(id);
        if (existing is null)
            return NotFound(new { message = "Không tìm thấy nhóm hàng." });

        existing.CategoryName = item.CategoryName.Trim();
        existing.Description = item.Description;
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound(new { message = "Không tìm thấy nhóm hàng." });
        }
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var deleted = await db.Categories.Where(x => x.CategoryId == id).ExecuteDeleteAsync();
            return deleted == 0 ? NotFound(new { message = "Không tìm thấy nhóm hàng." }) : NoContent();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return Conflict(new { message = "Nhóm hàng đang có sản phẩm." });
        }
    }
}
