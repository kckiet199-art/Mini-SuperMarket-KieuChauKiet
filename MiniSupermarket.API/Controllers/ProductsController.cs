using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniSupermarket.API.Data;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/products")]
[Authorize(Roles = "Admin,Cashier,Warehouse")]
public class ProductsController(
    SupermarketDbContext context) : ControllerBase
{
    // GET: api/products
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var products = await context.Products
            .AsNoTracking()
            .OrderBy(p => p.ProductId)
            .ToListAsync();

        return Ok(products);
    }

    // GET: api/products/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProductId == id);

        if (product == null)
            return NotFound("Không tìm thấy sản phẩm.");

        return Ok(product);
    }

    // GET: api/products/barcode/893001
    [HttpGet("barcode/{barcode}")]
    public async Task<IActionResult> GetByBarcode(string barcode)
    {
        var product = await context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Barcode == barcode);

        if (product == null)
            return NotFound("Không tìm thấy mã vạch.");

        return Ok(product);
    }

    // GET: api/products/search?keyword=banh
    [HttpGet("search")]
    public async Task<IActionResult> Search(string? keyword)
    {
        keyword = keyword?.Trim() ?? "";

        var products = await context.Products
            .AsNoTracking()
            .Where(p =>
                p.ProductName.Contains(keyword) ||
                p.Barcode.Contains(keyword))
            .ToListAsync();

        return Ok(products);
    }

    // POST: api/products
    [HttpPost]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> Create(Product request)
    {
        if (string.IsNullOrWhiteSpace(request.Barcode) ||
            string.IsNullOrWhiteSpace(request.ProductName))
        {
            return BadRequest("Vui lòng nhập đầy đủ thông tin.");
        }

        if (request.Price < 0 || request.StockQuantity < 0)
            return BadRequest("Giá và tồn kho không được âm.");

        bool categoryExists = await context.Categories
            .AnyAsync(c => c.CategoryId == request.CategoryId);

        if (!categoryExists)
            return BadRequest("Danh mục không tồn tại.");

        bool barcodeExists = await context.Products
            .AnyAsync(p => p.Barcode == request.Barcode.Trim());

        if (barcodeExists)
            return Conflict("Mã vạch đã tồn tại.");

        var product = new Product
        {
            Barcode = request.Barcode.Trim(),
            ProductName = request.ProductName.Trim(),
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            CategoryId = request.CategoryId
        };

        context.Products.Add(product);
        await context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = product.ProductId },
            product);
    }

    // PUT: api/products/1
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> Update(
        int id,
        Product request)
    {
        var product = await context.Products.FindAsync(id);

        if (product == null)
            return NotFound("Không tìm thấy sản phẩm.");

        if (string.IsNullOrWhiteSpace(request.Barcode) ||
            string.IsNullOrWhiteSpace(request.ProductName))
        {
            return BadRequest("Vui lòng nhập đầy đủ thông tin.");
        }

        if (request.Price < 0 || request.StockQuantity < 0)
            return BadRequest("Giá và tồn kho không được âm.");

        bool categoryExists = await context.Categories
            .AnyAsync(c => c.CategoryId == request.CategoryId);

        if (!categoryExists)
            return BadRequest("Danh mục không tồn tại.");

        bool barcodeExists = await context.Products
            .AnyAsync(p =>
                p.Barcode == request.Barcode.Trim() &&
                p.ProductId != id);

        if (barcodeExists)
            return Conflict("Mã vạch đã tồn tại.");

        product.Barcode = request.Barcode.Trim();
        product.ProductName = request.ProductName.Trim();
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        product.CategoryId = request.CategoryId;

        await context.SaveChangesAsync();

        return Ok(product);
    }

    // DELETE: api/products/1
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await context.Products.FindAsync(id);

        if (product == null)
            return NotFound("Không tìm thấy sản phẩm.");

        try
        {
            context.Products.Remove(product);
            await context.SaveChangesAsync();

            return NoContent();
        }
        catch (DbUpdateException)
        {
            return Conflict(
                "Không thể xóa sản phẩm đang được sử dụng.");
        }
    }
}