using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using MiniSupermarket.API.Data;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public sealed class ProductsController(SupermarketDbContext db) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> GetAll([FromQuery] string? keyword, [FromQuery] int? categoryId)
    {
        var query = db.Products.AsNoTracking().Include(product => product.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            string search = keyword.Trim();
            query = query.Where(product => product.Barcode.Contains(search) || product.ProductName.Contains(search));
        }
        if (categoryId.HasValue)
            query = query.Where(product => product.CategoryId == categoryId.Value);
        var products = await query.OrderBy(product => product.ProductId)
            .Select(product => new ProductListItem(product.ProductId, product.Barcode, product.ProductName,
                product.Price, product.StockQuantity, product.CategoryId, product.Category!.CategoryName))
            .ToListAsync();
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await db.Products.AsNoTracking().Include(item => item.Category)
            .SingleOrDefaultAsync(item => item.ProductId == id);
        return product is null ? NotFound(new { message = "Không tìm thấy sản phẩm." })
            : Ok(new ProductListItem(product.ProductId, product.Barcode, product.ProductName, product.Price,
                product.StockQuantity, product.CategoryId, product.Category?.CategoryName ?? string.Empty));
    }

    [HttpGet("barcode/{barcode}")]
    [Authorize(Roles = "Admin,Cashier")]
    public async Task<IActionResult> GetByBarcode(string barcode)
    {
        var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(item => item.Barcode == barcode);
        return product is null ? NotFound(new { message = "Không tìm thấy sản phẩm." }) : Ok(product);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> Create(Product product)
    {
        product.ProductId = 0;
        product.Barcode = product.Barcode.Trim();
        product.ProductName = product.ProductName.Trim();
        if (string.IsNullOrWhiteSpace(product.Barcode) || string.IsNullOrWhiteSpace(product.ProductName))
            return BadRequest(new { message = "Mã vạch và tên sản phẩm không được để trống." });
        if (!await db.Categories.AnyAsync(category => category.CategoryId == product.CategoryId))
            return BadRequest(new { message = "Nhóm hàng không tồn tại." });
        db.Products.Add(product);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 or 547 })
        {
            return Conflict(new { message = "Mã vạch đã tồn tại hoặc nhóm hàng không còn hợp lệ." });
        }
        return CreatedAtAction(nameof(GetById), new { id = product.ProductId }, product);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> Update(int id, Product product)
    {
        var current = await db.Products.FindAsync(id);
        if (current is null)
            return NotFound(new { message = "Không tìm thấy sản phẩm." });
        if (!await db.Categories.AnyAsync(category => category.CategoryId == product.CategoryId))
            return BadRequest(new { message = "Nhóm hàng không tồn tại." });
        current.Barcode = product.Barcode.Trim();
        current.ProductName = product.ProductName.Trim();
        current.Price = product.Price;
        current.StockQuantity = product.StockQuantity;
        current.CategoryId = product.CategoryId;
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 or 547 })
        {
            return Conflict(new { message = "Mã vạch đã tồn tại hoặc nhóm hàng không còn hợp lệ." });
        }
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await db.Products.Where(product => product.ProductId == id).ExecuteDeleteAsync();
        return deleted == 0 ? NotFound(new { message = "Không tìm thấy sản phẩm." }) : NoContent();
    }
}

public sealed record ProductListItem(int ProductId, string Barcode, string ProductName, decimal Price,
    int StockQuantity, int CategoryId, string CategoryName);
