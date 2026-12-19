using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniSupermarket.API.Models;

public class Product
{
    public int ProductId { get; set; }
    [Required, StringLength(50)]
    public string Barcode { get; set; } = string.Empty;
    [Required, StringLength(150)]
    public string ProductName { get; set; } = string.Empty;
    [Range(typeof(decimal), "0.01", "1000000000")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }
    [Range(0, 1000000)]
    public int StockQuantity { get; set; }
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
}
