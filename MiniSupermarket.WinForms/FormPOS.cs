using System.Drawing;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows.Forms;

namespace MiniSupermarket.WinForms;

public class FormPOS : Form
{
    private TextBox txtBarcode = new();
    private TextBox txtCustomerPhone = new();
    private TextBox txtCashReceived = new();

    private Label lblTotal = new();
    private Label lblChange = new();
    private readonly Label lblCustomer = new() { AutoSize = true, MaximumSize = new Size(245, 0), Text = "Khách vãng lai" };
    private bool productLookupInProgress;

    private DataGridView dgvCart = new();

    private readonly List<CartItemDto> cart = new();

    public FormPOS()
    {
        InitializeUI();
    }

    private void InitializeUI()
    {
        BackColor = Color.White;

        FlowLayoutPanel top = new()
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(10)
        };

        txtBarcode.Width = 210;
        txtBarcode.PlaceholderText = "Nhập mã vạch sản phẩm";

        Button btnAdd = new()
        {
            Text = "Thêm mã vạch",
            AutoSize = true,
            MinimumSize = new Size(110, 32)
        };

        top.Controls.Add(txtBarcode);
        top.Controls.Add(btnAdd);
        var btnPicker = new Button { Text = "Thêm nhanh (F2)", AutoSize = true, MinimumSize = new Size(120, 32) };
        top.Controls.Add(btnPicker);

        var cartActions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(6) };
        var increase = new Button { Text = "+ Số lượng", AutoSize = true };
        var decrease = new Button { Text = "− Số lượng", AutoSize = true };
        var remove = new Button { Text = "Bỏ dòng", AutoSize = true };
        cartActions.Controls.AddRange(new Control[] { increase, decrease, remove });

        dgvCart.Dock = DockStyle.Fill;
        dgvCart.ReadOnly = true;
        dgvCart.AllowUserToAddRows = false;
        dgvCart.AutoGenerateColumns = false;
        dgvCart.MultiSelect = false;
        dgvCart.RowHeadersVisible = false;
        dgvCart.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvCart.BackgroundColor = Color.White;
        AddCartColumn("Mã SP", nameof(CartItemDto.ProductId), 42);
        AddCartColumn("Sản phẩm", nameof(CartItemDto.ProductName), 135);
        AddCartColumn("Đơn giá", nameof(CartItemDto.UnitPrice), 65, "N0");
        AddCartColumn("SL", nameof(CartItemDto.Quantity), 32);
        AddCartColumn("Thành tiền", nameof(CartItemDto.TotalPrice), 75, "N0");
        dgvCart.AutoSizeColumnsMode =
            DataGridViewAutoSizeColumnsMode.Fill;

        FlowLayoutPanel right = new()
        {
            Dock = DockStyle.Right,
            Width = 300,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(20)
        };

        txtCustomerPhone.Width = 250;
        txtCustomerPhone.PlaceholderText = "SĐT khách hàng";

        txtCashReceived.Width = 250;

        lblTotal.Text = "0 đ";
        lblTotal.Font = new Font("Segoe UI", 25, FontStyle.Bold);
        lblTotal.ForeColor = Color.SeaGreen;
        lblTotal.AutoSize = true;

        lblChange.Text = "0 đ";
        lblChange.AutoSize = true;

        Button btnCheckout = new()
        {
            Text = "THANH TOÁN (F9)",
            Width = 250,
            Height = 50,
            BackColor = Color.SeaGreen,
            ForeColor = Color.White
        };

        Button btnClear = new()
        {
            Text = "HỦY GIỎ HÀNG",
            Width = 250,
            Height = 45,
            BackColor = Color.Firebrick,
            ForeColor = Color.White
        };

        right.Controls.Add(new Label
        {
            Text = "Khách hàng",
            AutoSize = true
        });

        right.Controls.Add(txtCustomerPhone);
        var btnCustomer = new Button { Text = "Tìm khách hàng", AutoSize = true };
        right.Controls.Add(btnCustomer);
        right.Controls.Add(lblCustomer);

        right.Controls.Add(new Label
        {
            Text = "Tổng tiền",
            AutoSize = true
        });

        right.Controls.Add(lblTotal);

        right.Controls.Add(new Label
        {
            Text = "Tiền khách đưa",
            AutoSize = true
        });

        right.Controls.Add(txtCashReceived);
        var exactCash = new Button { Text = "Khách đưa đủ", AutoSize = true };
        right.Controls.Add(exactCash);

        right.Controls.Add(new Label
        {
            Text = "Tiền thừa",
            AutoSize = true
        });

        right.Controls.Add(lblChange);
        right.Controls.Add(btnCheckout);
        right.Controls.Add(btnClear);

        Controls.Add(dgvCart);
        Controls.Add(cartActions);
        Controls.Add(right);
        Controls.Add(top);

        btnAdd.Click += async (s, e) =>
            await AddProductAsync(txtBarcode.Text.Trim(), 1);

        txtBarcode.KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await AddProductAsync(txtBarcode.Text.Trim(), 1);
            }
        };

        btnPicker.Click += async (_, _) => await OpenPickerAsync();
        increase.Click += async (_, _) =>
        {
            if (dgvCart.CurrentRow?.DataBoundItem is CartItemDto item)
                await AddProductAsync(item.Barcode, 1);
        };
        decrease.Click += (_, _) => ChangeSelectedLine(removeLine: false);
        remove.Click += (_, _) => ChangeSelectedLine(removeLine: true);
        btnCustomer.Click += async (_, _) => await FindCustomerAsync();
        txtCustomerPhone.TextChanged += (_, _) =>
        {
            lblCustomer.Text = string.IsNullOrWhiteSpace(txtCustomerPhone.Text) ? "Khách vãng lai" : "Chưa tra cứu";
        };
        exactCash.Click += (_, _) => txtCashReceived.Text = cart.Sum(item => item.TotalPrice).ToString("0.##");

        txtCashReceived.TextChanged += (s, e) =>
            CalculateChange();

        btnCheckout.Click += async (s, e) =>
            await CheckoutAsync();

        btnClear.Click += (s, e) =>
        {
            if (cart.Count == 0 ||
                MessageBox.Show(this, "Hủy toàn bộ giỏ hàng?", "Xác nhận", MessageBoxButtons.YesNo) != DialogResult.Yes)
                return;

            saleId = Guid.NewGuid();
            cart.Clear();
            txtCustomerPhone.Clear();
            txtCashReceived.Clear();
            RefreshCart();
        };

        KeyPreview = true;

        KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.F2)
            {
                e.SuppressKeyPress = true;
                await OpenPickerAsync();
            }
            else if (e.KeyCode == Keys.F9)
            {
                e.SuppressKeyPress = true;
                await CheckoutAsync();
            }
        };
    }

    private async Task OpenPickerAsync()
    {
        if (paymentInProgress || productLookupInProgress)
            return;

        using var picker = new FormPosProductPicker();
        if (picker.ShowDialog(this) == DialogResult.OK && picker.SelectedBarcode is { } barcode)
            await AddProductAsync(barcode, picker.Quantity);
    }

    private async Task AddProductAsync(string barcode, int quantity)
    {
        if (barcode.Length == 0 || paymentInProgress || productLookupInProgress)
            return;

        productLookupInProgress = true;
        try
        {
            using var response = await ApiClientService.Client.GetAsync($"ado-products/barcode/{Uri.EscapeDataString(barcode)}");
            if (IsDisposed)
                return;

            if (!response.IsSuccessStatusCode)
            {
                await ShowApiErrorAsync(response, "Không tìm thấy sản phẩm hoặc không thể tải dữ liệu.");
                return;
            }

            var product = await response.Content.ReadFromJsonAsync<ProductDto>();
            if (product is null || IsDisposed)
                return;

            var item = cart.FirstOrDefault(line => line.ProductId == product.ProductId);
            int requestedQuantity = (item?.Quantity ?? 0) + quantity;
            if (requestedQuantity > product.StockQuantity)
            {
                MessageBox.Show(this, $"Tồn kho hiện tại của {product.ProductName} là {product.StockQuantity}.");
                return;
            }

            if (item is null)
            {
                item = new CartItemDto { ProductId = product.ProductId, Barcode = product.Barcode };
                cart.Add(item);
            }
            item.ProductName = product.ProductName;
            item.UnitPrice = product.Price;
            item.Quantity = requestedQuantity;

            if (txtBarcode.Text.Trim() == barcode)
                txtBarcode.Clear();
            RefreshCart(item.ProductId);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (!IsDisposed)
                MessageBox.Show(this, "Không thể tải sản phẩm. Hãy kiểm tra kết nối API.");
        }
        finally
        {
            productLookupInProgress = false;
        }
    }

    private void ChangeSelectedLine(bool removeLine)
    {
        if (productLookupInProgress || dgvCart.CurrentRow?.DataBoundItem is not CartItemDto item)
            return;

        if (removeLine || item.Quantity == 1)
            cart.Remove(item);
        else
            item.Quantity--;
        RefreshCart(item.ProductId);
    }

    private async Task FindCustomerAsync()
    {
        var phone = txtCustomerPhone.Text.Trim();
        if (phone.Length == 0)
        {
            lblCustomer.Text = "Khách vãng lai";
            return;
        }

        try
        {
            using var response = await ApiClientService.Client.GetAsync($"customers/search?keyword={Uri.EscapeDataString(phone)}");
            if (!response.IsSuccessStatusCode)
            {
                await ShowApiErrorAsync(response, "Không thể tra cứu khách hàng.");
                return;
            }

            var matches = await response.Content.ReadFromJsonAsync<List<CustomerDto>>();
            if (IsDisposed || txtCustomerPhone.Text.Trim() != phone)
                return;

            var digits = new string(phone.Where(char.IsAsciiDigit).ToArray());
            if (phone.StartsWith("+84", StringComparison.Ordinal) && digits.Length == 11)
                digits = "0" + digits[2..];

            var customer = matches?.FirstOrDefault(candidate => candidate.PhoneNumber == digits);
            lblCustomer.Text = customer is null ? "Không tìm thấy khách hàng" :
                $"{customer.FullName} · {customer.MembershipRank} · {customer.RewardPoints:N0} điểm";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (!IsDisposed && txtCustomerPhone.Text.Trim() == phone)
                lblCustomer.Text = "Không thể tra cứu khách hàng";
        }
    }

    private async Task ShowApiErrorAsync(HttpResponseMessage response, string fallback)
    {
        try
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (json.RootElement.ValueKind == JsonValueKind.Object &&
                json.RootElement.TryGetProperty("message", out var message) &&
                message.ValueKind == JsonValueKind.String)
                fallback = message.GetString() ?? fallback;
        }
        catch (JsonException) { }

        if (!IsDisposed)
            MessageBox.Show(this, fallback);
    }

    private void AddCartColumn(string title, string property, float weight, string format = "") =>
        dgvCart.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = title, DataPropertyName = property, FillWeight = weight,
            DefaultCellStyle = new DataGridViewCellStyle { Format = format }
        });

    private void RefreshCart(int? selectedId = null)
    {
        dgvCart.DataSource = null;
        dgvCart.DataSource = cart.ToList();
        foreach (DataGridViewRow row in dgvCart.Rows)
        {
            if (row.DataBoundItem is CartItemDto item && item.ProductId == selectedId)
            {
                dgvCart.CurrentCell = row.Cells[0];
                break;
            }
        }

        lblTotal.Text =
            $"{cart.Sum(x => x.TotalPrice):N0} đ";

        CalculateChange();
    }

    private void CalculateChange()
    {
        decimal total = cart.Sum(x => x.TotalPrice);

        if (decimal.TryParse(
            txtCashReceived.Text,
            out decimal cash))
        {
            decimal change = cash - total;

            lblChange.Text = change >= 0
                ? $"{change:N0} đ"
                : "Chưa đủ tiền!";
        }
        else
        {
            lblChange.Text = "0 đ";
        }
    }

    private Guid saleId = Guid.NewGuid();
    private bool paymentInProgress;

    private async Task CheckoutAsync()
    {
        if (paymentInProgress || productLookupInProgress || !SessionManager.HasRole("Admin", "Cashier"))
            return;

        if (cart.Count == 0)
        {
            MessageBox.Show("Giỏ hàng đang trống!");
            return;
        }

        decimal total = cart.Sum(x => x.TotalPrice);

        if (!decimal.TryParse(
            txtCashReceived.Text,
            out decimal cash) || cash < total)
        {
            MessageBox.Show("Tiền khách đưa chưa đủ!");
            return;
        }

        var order = new
        {
            SaleId = saleId,
            CashReceived = cash,
            CustomerPhone = txtCustomerPhone.Text.Trim(),

            Items = cart.Select(x => new
            {
                x.ProductId,
                x.Quantity,
                x.UnitPrice
            }).ToList()
        };

        paymentInProgress = true;
        Enabled = false;
        try
        {
            using var response = await ApiClientService.Client
                .PostAsJsonAsync("orders/checkout", order);

            if (response.IsSuccessStatusCode)
            {
                MessageBox.Show("Thanh toán thành công!");
                saleId = Guid.NewGuid();

                cart.Clear();
                txtCustomerPhone.Clear();
                txtCashReceived.Clear();

                RefreshCart();
            }
            else
            {
                await ShowApiErrorAsync(response, "Không thể thanh toán. Hãy thử lại với cùng giỏ hàng.");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
        finally
        {
            paymentInProgress = false;
            if (!IsDisposed) Enabled = true;
        }
    }
}

public class CartItemDto
{
    public int ProductId { get; set; }

    public string Barcode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public decimal TotalPrice => UnitPrice * Quantity;
}