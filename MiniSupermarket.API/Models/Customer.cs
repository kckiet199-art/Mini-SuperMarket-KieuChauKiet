using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiniSupermarket.API.Models;

public class Customer
{
    private string _fullName = string.Empty;
    private string _phoneNumber = string.Empty;

    public int CustomerId { get; set; }

    [Required(ErrorMessage = "Họ và tên khách hàng không được để trống.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Tên khách hàng phải từ 2 đến 100 ký tự.")]
    [Column("CustomerName")]
    public string FullName
    {
        get => _fullName;
        set => _fullName = value?.Trim() ?? string.Empty;
    }

    [Required(ErrorMessage = "Số điện thoại không được để trống.")]
    [RegularExpression(@"^0[0-9]{9}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0.")]
    [Column(TypeName = "varchar(15)")]
    public string PhoneNumber
    {
        get => _phoneNumber;
        set => _phoneNumber = NormalizePhone(value ?? string.Empty);
    }

    [StringLength(200, ErrorMessage = "Địa chỉ không được vượt quá 200 ký tự.")]
    public string? Address { get; set; }

    [Range(0, 1000000, ErrorMessage = "Điểm tích lũy phải từ 0 đến 1.000.000.")]
    public int RewardPoints { get; set; }

    [Required, StringLength(50)]
    public string MembershipRank { get; set; } = "Chuẩn";

    internal static string NormalizePhone(string phone)
    {
        string normalized = new(phone.Where(c => !char.IsWhiteSpace(c) && c != '-' && c != '.').ToArray());
        return normalized.StartsWith("+84", StringComparison.Ordinal)
            ? "0" + normalized[3..]
            : normalized;
    }
}
