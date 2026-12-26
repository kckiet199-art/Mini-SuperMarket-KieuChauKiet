using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MiniSupermarket.WinForms;

internal sealed class FormOrderHistory : Form
{
    private readonly DateTimePicker day = new() { Format = DateTimePickerFormat.Short, Width = 130 };
    private readonly DataGridView orders = CreateGrid();
    private readonly DataGridView lines = CreateGrid();
    private readonly Button previous = new() { Text = "Trang trước", AutoSize = true, Enabled = false };
    private readonly Button next = new() { Text = "Trang sau", AutoSize = true, Enabled = false };
    private readonly Label status = new() { AutoSize = true, Margin = new Padding(8, 8, 3, 0) };
    private readonly Label details = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private int page = 1;
    private bool loading;
    private CancellationTokenSource? detailsRequest;

    public FormOrderHistory()
    {
        BackColor = Color.White;
        day.Value = DateTime.UtcNow.AddHours(7).Date;
        AddColumn(orders, "Mã hóa đơn", nameof(OrderRow.OrderCode), 145);
        AddColumn(orders, "Giờ bán", nameof(OrderRow.SoldAtLocal), 69, "HH:mm:ss");
        AddColumn(orders, "SĐT khách", nameof(OrderRow.CustomerPhone), 95);
        AddColumn(orders, "Tổng tiền (đ)", nameof(OrderRow.TotalAmount), 90, "N2");
        AddColumn(lines, "Mã SP", nameof(LineRow.ProductId), 55);
        AddColumn(lines, "Sản phẩm", nameof(LineRow.ProductName), 145);
        AddColumn(lines, "SL", nameof(LineRow.Quantity), 40);
        AddColumn(lines, "Đơn giá (đ)", nameof(LineRow.UnitPrice), 90, "N2");
        AddColumn(lines, "Thành tiền (đ)", nameof(LineRow.TotalPrice), 90, "N2");

        var reload = new Button { Text = "Xem đơn", AutoSize = true };
        var toolbar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        toolbar.Controls.AddRange(new Control[]
        {
            new Label { Text = "Ngày bán", AutoSize = true, Margin = new Padding(3, 8, 3, 0) },
            day, reload, previous, next, status
        });
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 44));
        layout.Controls.Add(toolbar, 0, 0);
        layout.Controls.Add(orders, 0, 1);
        layout.Controls.Add(details, 0, 2);
        layout.Controls.Add(lines, 0, 3);
        Controls.Add(layout);

        reload.Click += async (_, _) => await LoadOrdersAsync(1);
        day.ValueChanged += async (_, _) => await LoadOrdersAsync(1);
        previous.Click += async (_, _) => await LoadOrdersAsync(page - 1);
        next.Click += async (_, _) => await LoadOrdersAsync(page + 1);
        orders.SelectionChanged += async (_, _) =>
        {
            if (!loading)
                await LoadDetailsAsync();
        };
        Load += async (_, _) => await LoadOrdersAsync(1);
        Disposed += (_, _) => detailsRequest?.Cancel();
    }

    private async Task LoadOrdersAsync(int requestedPage)
    {
        if (loading || IsDisposed)
            return;

        loading = true;
        detailsRequest?.Cancel();
        previous.Enabled = next.Enabled = day.Enabled = false;
        orders.DataSource = null;
        lines.DataSource = null;
        details.Text = "";
        status.Text = "Đang tải…";
        try
        {
            var date = day.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            using var response = await ApiClientService.Client.GetAsync($"orders/history?date={date}&page={requestedPage}");
            if (IsDisposed)
                return;
            if (HandleExpiredSession(response))
                return;

            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<OrderPage>();
            if (IsDisposed || result is null)
                return;

            page = requestedPage;
            orders.DataSource = result.Orders;
            previous.Enabled = page > 1;
            next.Enabled = result.HasMore;
            status.Text = result.Orders.Count == 0 ? "Không có đơn bán." : $"Trang {page}";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (!IsDisposed)
                status.Text = "Không tải được đơn bán.";
        }
        finally
        {
            loading = false;
            if (!IsDisposed)
                day.Enabled = true;
        }

        if (!IsDisposed)
            await LoadDetailsAsync();
    }

    private async Task LoadDetailsAsync()
    {
        detailsRequest?.Cancel();
        lines.DataSource = null;
        if (orders.CurrentRow?.DataBoundItem is not OrderRow order)
        {
            details.Text = "";
            return;
        }

        using var request = new CancellationTokenSource();
        detailsRequest = request;
        details.Text = $"Khách đưa {order.CashReceived:N2} đ  ·  Tiền thừa {order.CashReceived - order.TotalAmount:N2} đ  ·  Điểm cộng {order.PointsAwarded?.ToString() ?? "—"}";
        try
        {
            using var response = await ApiClientService.Client.GetAsync($"orders/history/{order.OrderId}", request.Token);
            if (IsDisposed || request.IsCancellationRequested || HandleExpiredSession(response))
                return;
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                details.Text = "Hóa đơn không còn khả dụng. Bấm Xem đơn để tải lại.";
                return;
            }

            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<List<LineRow>>(cancellationToken: request.Token);
            if (!IsDisposed && !request.IsCancellationRequested)
                lines.DataSource = result;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (!IsDisposed && !request.IsCancellationRequested)
                details.Text = "Không tải được chi tiết hóa đơn.";
        }
        finally
        {
            if (ReferenceEquals(detailsRequest, request))
                detailsRequest = null;
        }
    }

    private bool HandleExpiredSession(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.Unauthorized)
            return false;

        MessageBox.Show(this, "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
        if (Parent?.FindForm() is FormMainShell shell)
            shell.DialogResult = DialogResult.Retry;
        return true;
    }

    private static DataGridView CreateGrid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, AllowUserToAddRows = false,
        RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White
    };

    private static void AddColumn(DataGridView grid, string title, string property, float weight, string format = "") =>
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = title, Name = property, DataPropertyName = property, FillWeight = weight,
            DefaultCellStyle = new DataGridViewCellStyle { Format = format }
        });

    private sealed record OrderPage(List<OrderRow> Orders, bool HasMore);
    private sealed record OrderRow(int OrderId, string OrderCode, DateTime SoldAtLocal, string? CustomerPhone,
        decimal TotalAmount, decimal CashReceived, int? PointsAwarded);
    private sealed record LineRow(int ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal TotalPrice);
}