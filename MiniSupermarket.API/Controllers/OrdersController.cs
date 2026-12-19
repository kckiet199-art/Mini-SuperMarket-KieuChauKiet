using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniSupermarket.API.Data;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = "Admin,Cashier")]
public sealed class OrdersController(SupermarketDbContext db) : ControllerBase
{
    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout(CheckoutRequest request)
    {
        if (request.Items.Count == 0 || request.Items.Any(item => item.Quantity <= 0))
            return BadRequest(new { message = "Giỏ hàng phải có sản phẩm với số lượng hợp lệ." });

        await using var transaction = await db.Database.BeginTransactionAsync();
        var quantities = request.Items.GroupBy(item => item.ProductId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity));
        var products = await db.Products.Where(product => quantities.Keys.Contains(product.ProductId)).ToListAsync();
        if (products.Count != quantities.Count)
            return BadRequest(new { message = "Một hoặc nhiều sản phẩm không còn tồn tại." });
        foreach (var product in products)
        {
            int quantity = quantities[product.ProductId];
            int updated = await db.Products.Where(item => item.ProductId == product.ProductId && item.StockQuantity >= quantity)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.StockQuantity, item => item.StockQuantity - quantity));
            if (updated == 0)
                return Conflict(new { message = $"Sản phẩm {product.ProductName} không đủ tồn kho." });
        }

        Customer? customer = null;
        if (!string.IsNullOrWhiteSpace(request.CustomerPhone))
        {
            string phone = Customer.NormalizePhone(request.CustomerPhone.Trim());
            customer = await db.Customers.SingleOrDefaultAsync(item => item.PhoneNumber == phone);
            if (customer is null)
                return BadRequest(new { message = "Không tìm thấy khách hàng theo số điện thoại." });
        }

        var items = request.Items.Select(item =>
        {
            var product = products.Single(product => product.ProductId == item.ProductId);
            return new SalesOrderItem
            {
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                Quantity = item.Quantity,
                UnitPrice = product.Price,
                TotalPrice = product.Price * item.Quantity
            };
        }).ToList();
        var order = new SalesOrder
        {
            CashierUsername = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            CustomerPhone = customer?.PhoneNumber,
            CreatedAtUtc = DateTime.UtcNow,
            TotalAmount = items.Sum(item => item.TotalPrice),
            Items = items
        };
        if (customer is not null)
        {
            customer.RewardPoints = Math.Min(1_000_000,
                customer.RewardPoints + (int)(order.TotalAmount / 10000m));
            customer.MembershipRank = customer.RewardPoints >= 1000 ? "Vàng"
                : customer.RewardPoints >= 300 ? "Bạc" : "Chuẩn";
        }

        db.SalesOrders.Add(order);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(new { order.SalesOrderId, order.TotalAmount, order.CreatedAtUtc, customer?.RewardPoints });
    }
}

public sealed class CheckoutRequest
{
    public string? CustomerPhone { get; set; }
    public List<CheckoutItemRequest> Items { get; set; } = new();
}

public sealed class CheckoutItemRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}
