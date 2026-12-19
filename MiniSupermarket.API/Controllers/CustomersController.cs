using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MiniSupermarket.API.Data;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize(Roles = "Admin,Cashier")]
public class CustomersController(SupermarketDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await db.Customers.AsNoTracking().OrderBy(x => x.CustomerId).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await db.Customers.FindAsync(id);
        return item is null ? NotFound(new { message = "Không tìm thấy khách hàng." }) : Ok(item);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            return await GetAll();

        keyword = keyword.Trim();
        var phone = Customer.NormalizePhone(keyword);
        var matches = db.Customers.AsNoTracking().Where(x => x.FullName.Contains(keyword)
            || (phone.Length > 0 && x.PhoneNumber.Contains(phone)));
        return Ok(await matches.OrderBy(x => x.CustomerId).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Create(Customer item)
    {
        item.CustomerId = 0;
        db.Customers.Add(item);
        if (!await SaveCustomerAsync())
            return Conflict(new { message = "Số điện thoại đã tồn tại." });
        return CreatedAtAction(nameof(GetById), new { id = item.CustomerId }, item);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Customer item)
    {
        var existing = await db.Customers.FindAsync(id);
        if (existing is null)
            return NotFound(new { message = "Không tìm thấy khách hàng." });

        existing.FullName = item.FullName;
        existing.PhoneNumber = item.PhoneNumber;
        existing.Address = item.Address;
        existing.RewardPoints = item.RewardPoints;
        existing.MembershipRank = item.MembershipRank;
        try
        {
            if (!await SaveCustomerAsync())
                return Conflict(new { message = "Số điện thoại đã tồn tại." });
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound(new { message = "Không tìm thấy khách hàng." });
        }
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await db.Customers.Where(x => x.CustomerId == id).ExecuteDeleteAsync();
        return deleted == 0 ? NotFound(new { message = "Không tìm thấy khách hàng." }) : NoContent();
    }

    private async Task<bool> SaveCustomerAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return false;
        }
    }
}
