using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniSupermarket.API.Models;

public sealed class SalesOrder
{
    public int SalesOrderId { get; set; }
    [Required, StringLength(50)]
    public string CashierUsername { get; set; } = string.Empty;
    [StringLength(15)]
    public string? CustomerPhone { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }
    public List<SalesOrderItem> Items { get; set; } = new();
}

public sealed class SalesOrderItem
{
    public int SalesOrderItemId { get; set; }
    public int SalesOrderId { get; set; }
    public SalesOrder SalesOrder { get; set; } = null!;
    public int ProductId { get; set; }
    [Required, StringLength(150)]
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalPrice { get; set; }
}
