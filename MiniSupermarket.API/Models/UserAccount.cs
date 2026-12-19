using System.ComponentModel.DataAnnotations;

namespace MiniSupermarket.API.Models;

public sealed class UserAccount
{
    public int UserAccountId { get; set; }
    [Required, StringLength(50)]
    public string Username { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;
    [Required, StringLength(20)]
    public string Role { get; set; } = string.Empty;
    [Required]
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
