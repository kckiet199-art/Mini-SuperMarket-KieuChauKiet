using System.ComponentModel;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace MiniSupermarket.WinForms;

public sealed class FormPOS : Form
{
    private readonly BindingList<CartLine> _cart = new();
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    private readonly TextBox _barcode = new() { Dock = DockStyle.Top };
    private readonly TextBox _customerPhone = new() { Width = 180 };
    private readonly Label _customerName = new() { Text = "Khách vãng lai", AutoSize = true };
    private readonly Label _total = new() { Text = "0 đ", AutoSize = true, Font = new Font("Segoe UI", 22, FontStyle.Bold), ForeColor = Color.DarkGreen };
    private readonly TextBox _cash = new() { Width = 180 };
    private readonly Label _change = new() { Text = "0 đ", AutoSize = true, Font = new Font("Segoe UI", 14, FontStyle.Bold) };

    public FormPOS()
    {
        Text = "Bán hàng POS";
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        var cartPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        cartPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cartPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cartPanel.Controls.Add(new Label { Text = "Quét/nhập mã vạch rồi nhấn Enter", AutoSize = true, Padding = new Padding(0, 0, 0, 6) }, 0, 0);
        var gridContainer = new Panel { Dock = DockStyle.Fill };
        gridContainer.Controls.Add(_grid);
        gridContainer.Controls.Add(_barcode);
        _barcode.BringToFront();
        _barcode.KeyDown += Barcode_KeyDown;
        _grid.DataSource = _cart;
        cartPanel.Controls.Add(gridContainer, 0, 1);

        var payment = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(18, 8, 8, 8), AutoScroll = true };
        AddCaption(payment, "Khách hàng (số điện thoại)");
        var customerRow = new FlowLayoutPanel { AutoSize = true };
        customerRow.Controls.Add(_customerPhone);
        var findCustomer = new Button { Text = "Tra cứu", AutoSize = true };
        findCustomer.Click += async (_, _) => await RunAsync(LookupCustomerAsync);
        customerRow.Controls.Add(findCustomer);
        payment.Controls.Add(customerRow);
        payment.Controls.Add(_customerName);
        AddCaption(payment, "Tổng thanh toán");
        payment.Controls.Add(_total);
        AddCaption(payment, "Tiền khách đưa");
        payment.Controls.Add(_cash);
        AddCaption(payment, "Tiền thừa");
        payment.Controls.Add(_change);
        _cash.TextChanged += (_, _) => CalculateChange();
        var buttons = new FlowLayoutPanel { AutoSize = true };
        var checkout = new Button { Text = "THANH TOÁN (F9)", AutoSize = true, BackColor = Color.ForestGreen, ForeColor = Color.White };
        checkout.Click += async (_, _) => await RunAsync(CheckoutAsync);
        var clear = new Button { Text = "HỦY GIỎ HÀNG", AutoSize = true, BackColor = Color.Firebrick, ForeColor = Color.White };
        clear.Click += (_, _) => ClearCart();
        buttons.Controls.AddRange(new Control[] { checkout, clear });
        payment.Controls.Add(buttons);
        root.Controls.Add(cartPanel, 0, 0);
        root.Controls.Add(payment, 1, 0);
        Controls.Add(root);
        AcceptButton = null;
        Shown += (_, _) => _barcode.Focus();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F9)
        {
            _ = RunAsync(CheckoutAsync);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private static void AddCaption(FlowLayoutPanel panel, string caption)
    {
        panel.Controls.Add(new Label { Text = caption, AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold), Margin = new Padding(0, 14, 0, 4) });
    }

    private async void Barcode_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter || string.IsNullOrWhiteSpace(_barcode.Text)) return;
        e.SuppressKeyPress = true;
        string barcode = _barcode.Text.Trim();
        _barcode.Clear();
        await RunAsync(() => AddProductAsync(barcode));
    }

    private async Task AddProductAsync(string barcode)
    {
        using var response = await ApiClientService.SendAsync(HttpMethod.Get, $"products/barcode/{Uri.EscapeDataString(barcode)}");
        if (!await ApiResponseHelper.EnsureSuccessAsync(this, response)) return;
        var product = await response.Content.ReadFromJsonAsync<ProductDto>();
        if (product is null) throw new JsonException("API không trả về thông tin sản phẩm.");
        var line = _cart.FirstOrDefault(item => item.ProductId == product.ProductId);
        if (line is not null)
        {
            if (line.Quantity >= product.StockQuantity)
            {
                MessageBox.Show(this, "Số lượng trong giỏ đã đạt tồn kho hiện có.");
                return;
            }
            line.Quantity++;
        }
        else
        {
            if (product.StockQuantity <= 0)
            {
                MessageBox.Show(this, "Sản phẩm đã hết hàng.");
                return;
            }
            _cart.Add(new CartLine { ProductId = product.ProductId, ProductName = product.ProductName, UnitPrice = product.Price, Quantity = 1 });
        }
        RefreshTotals();
    }

    private async Task LookupCustomerAsync()
    {
        string phone = Uri.EscapeDataString(_customerPhone.Text.Trim());
        using var response = await ApiClientService.SendAsync(HttpMethod.Get, $"customers/search?keyword={phone}");
        if (!await ApiResponseHelper.EnsureSuccessAsync(this, response)) return;
        var customers = await response.Content.ReadFromJsonAsync<List<CustomerDto>>() ?? new();
        string normalizedPhone = NormalizePhone(_customerPhone.Text);
        var customer = customers.FirstOrDefault(item => string.Equals(item.PhoneNumber, normalizedPhone, StringComparison.Ordinal));
        _customerName.Text = customer is null ? "Không tìm thấy khách hàng" : $"{customer.FullName} - {customer.MembershipRank} ({customer.RewardPoints} điểm)";
    }

    private static string NormalizePhone(string phone)
    {
        string normalized = new(phone.Where(character => !char.IsWhiteSpace(character) && character != '-' && character != '.').ToArray());
        return normalized.StartsWith("+84", StringComparison.Ordinal) ? "0" + normalized[3..] : normalized;
    }

    private async Task CheckoutAsync()
    {
        if (_cart.Count == 0)
        {
            MessageBox.Show(this, "Giỏ hàng đang trống.");
            return;
        }
        decimal total = _cart.Sum(item => item.TotalPrice);
        if (!decimal.TryParse(_cash.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal received) || received < total)
        {
            MessageBox.Show(this, "Tiền khách đưa chưa hợp lệ hoặc chưa đủ.");
            return;
        }
        var payload = new CheckoutRequestDto
        {
            CustomerPhone = string.IsNullOrWhiteSpace(_customerPhone.Text) ? null : _customerPhone.Text.Trim(),
            Items = _cart.Select(item => new CheckoutItemDto { ProductId = item.ProductId, Quantity = item.Quantity }).ToList()
        };
        using var response = await ApiClientService.SendAsync(HttpMethod.Post, "orders/checkout", JsonContent.Create(payload));
        if (!await ApiResponseHelper.EnsureSuccessAsync(this, response)) return;
        MessageBox.Show(this, $"Thanh toán thành công. Tiền thừa: {received - total:N0} đ", "Hoàn tất", MessageBoxButtons.OK, MessageBoxIcon.Information);
        ClearCart();
    }

    private void CalculateChange()
    {
        decimal total = _cart.Sum(item => item.TotalPrice);
        if (decimal.TryParse(_cash.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal cash))
        {
            decimal change = cash - total;
            _change.Text = change >= 0 ? $"{change:N0} đ" : "Chưa đủ tiền";
            _change.ForeColor = change >= 0 ? Color.Black : Color.Red;
        }
        else _change.Text = "0 đ";
    }

    private void RefreshTotals()
    {
        _grid.Refresh();
        _total.Text = $"{_cart.Sum(item => item.TotalPrice):N0} đ";
        CalculateChange();
    }

    private void ClearCart()
    {
        _cart.Clear();
        _customerPhone.Clear();
        _customerName.Text = "Khách vãng lai";
        _cash.Clear();
        RefreshTotals();
    }

    private async Task RunAsync(Func<Task> action)
    {
        try { await action(); }
        catch (HttpRequestException ex) { MessageBox.Show(this, $"Không thể kết nối API: {ex.Message}"); }
        catch (TaskCanceledException) { MessageBox.Show(this, "API phản hồi quá lâu."); }
        catch (JsonException) { MessageBox.Show(this, "Dữ liệu API trả về không hợp lệ."); }
    }

    private sealed class CartLine : INotifyPropertyChanged
    {
        private int _quantity;
        public int ProductId { get; init; }
        public string ProductName { get; init; } = string.Empty;
        public decimal UnitPrice { get; init; }
        public int Quantity { get => _quantity; set { _quantity = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Quantity))); PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalPrice))); } }
        public decimal TotalPrice => UnitPrice * Quantity;
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    private sealed class CheckoutRequestDto
    {
        public string? CustomerPhone { get; init; }
        public List<CheckoutItemDto> Items { get; init; } = new();
    }
    private sealed class CheckoutItemDto { public int ProductId { get; init; } public int Quantity { get; init; } }
}
