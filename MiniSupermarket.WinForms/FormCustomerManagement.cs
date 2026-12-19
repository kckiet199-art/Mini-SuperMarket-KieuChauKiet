namespace MiniSupermarket.WinForms;

public sealed class FormCustomerManagement : ManagementForm<CustomerDto>
{
    private readonly TextBox _address = new() { Width = 200, MaxLength = 200 };
    private readonly NumericUpDown _points = new() { Maximum = 1000000 };
    private readonly ComboBox _rank = new() { Width = 120, MaxLength = 50 };

    public FormCustomerManagement() : base("Quản lý khách hàng", "customers", "Họ tên", "Số điện thoại",
        nameof(CustomerDto.CustomerId), nameof(CustomerDto.FullName), nameof(CustomerDto.PhoneNumber),
        canDelete: SessionManager.CurrentRole == "Admin")
    {
        _rank.Items.AddRange(new[] { "Chuẩn", "Bạc", "Vàng" });
        _rank.SelectedIndex = 0;
        AddField("Địa chỉ", _address, nameof(CustomerDto.Address));
        AddField("Điểm tích lũy", _points, nameof(CustomerDto.RewardPoints));
        AddField("Hạng thẻ", _rank, nameof(CustomerDto.MembershipRank));
    }

    protected override CustomerDto CreateItem(string name, string extra)
    {
        return new CustomerDto
        {
            FullName = name, PhoneNumber = extra, Address = _address.Text.Trim(),
            RewardPoints = (int)_points.Value, MembershipRank = _rank.Text.Trim()
        };
    }

    protected override CustomerDto EditItem(CustomerDto item, string name, string extra)
    {
        return CreateItem(name, extra) with { CustomerId = item.CustomerId };
    }

    protected override void ShowAdditionalFields(CustomerDto? item)
    {
        _address.Text = item?.Address ?? "";
        _points.Value = item?.RewardPoints ?? 0;
        _rank.Text = item?.MembershipRank ?? "Chuẩn";
    }

    protected override (int Id, string Name, string Extra) ReadItem(CustomerDto item)
    {
        return (item.CustomerId, item.FullName, item.PhoneNumber ?? "");
    }
}

public sealed record CustomerDto
{
    public int CustomerId { get; set; }
    public string FullName { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public int RewardPoints { get; set; }
    public string MembershipRank { get; set; } = "Chuẩn";
}
