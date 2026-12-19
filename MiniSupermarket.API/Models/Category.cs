using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace MiniSupermarket.API.Models;

public class Category
{
    public int CategoryId { get; set; }
    [Required, StringLength(100)]
    public string CategoryName { get; set; } = string.Empty;
    [StringLength(255)]
    public string? Description { get; set; }
    [JsonIgnore]
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
