using System.Net.Http.Json;

namespace MiniSupermarket.WinForms;

public sealed class FormQuickReport : Form
{
    private readonly DateTimePicker _date = new() { Format = DateTimePickerFormat.Short, Width = 140 };
    private readonly Label _orders = CreateValueLabel();
    private readonly Label _revenue = CreateValueLabel();
    private readonly Label _bestSeller = CreateValueLabel();

    public FormQuickReport()
    {
        Text = "Báo cáo doanh thu";
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var top = new FlowLayoutPanel { AutoSize = true };
        top.Controls.Add(new Label { Text = "Ngày báo cáo", AutoSize = true, Padding = new Padding(0, 7, 8, 0) });
        top.Controls.Add(_date);
        var run = new Button { Text = "Xem báo cáo", AutoSize = true };
        run.Click += async (_, _) => await RunAsync(LoadReportAsync);
        top.Controls.Add(run);
        var cards = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 20, 0, 0) };
        cards.Controls.Add(CreateCard("Tổng số hóa đơn", _orders, Color.FromArgb(52, 120, 190)));
        cards.Controls.Add(CreateCard("Tổng doanh thu", _revenue, Color.FromArgb(38, 140, 92)));
        cards.Controls.Add(CreateCard("Mặt hàng bán chạy", _bestSeller, Color.FromArgb(124, 89, 170)));
        root.Controls.Add(top, 0, 0);
        root.Controls.Add(cards, 0, 1);
        Controls.Add(root);
        Shown += async (_, _) => await RunAsync(LoadReportAsync);
    }

    private static Label CreateValueLabel() => new() { Text = "—", AutoSize = true, Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = Color.White };

    private static Panel CreateCard(string title, Label value, Color color)
    {
        var panel = new Panel { Width = 290, Height = 145, BackColor = color, Margin = new Padding(8), Padding = new Padding(16) };
        panel.Controls.Add(new Label { Text = title, AutoSize = true, Font = new Font("Segoe UI", 11), ForeColor = Color.White, Location = new Point(16, 20) });
        value.Location = new Point(16, 65);
        panel.Controls.Add(value);
        return panel;
    }

    private async Task LoadReportAsync()
    {
        string date = _date.Value.ToString("yyyy-MM-dd");
        using var response = await ApiClientService.SendAsync(HttpMethod.Get, $"reports/daily?date={date}");
        if (!await ApiResponseHelper.EnsureSuccessAsync(this, response)) return;
        var report = await response.Content.ReadFromJsonAsync<DailyReportDto>();
        if (report is null) throw new System.Text.Json.JsonException("API không trả dữ liệu báo cáo.");
        _orders.Text = report.TotalOrders.ToString("N0");
        _revenue.Text = $"{report.TotalRevenue:N0} đ";
        _bestSeller.Text = report.BestSeller;
    }

    private async Task RunAsync(Func<Task> action)
    {
        try { await action(); }
        catch (HttpRequestException ex) { MessageBox.Show(this, $"Không thể kết nối API: {ex.Message}"); }
        catch (TaskCanceledException) { MessageBox.Show(this, "API phản hồi quá lâu."); }
        catch (System.Text.Json.JsonException) { MessageBox.Show(this, "Dữ liệu API trả về không hợp lệ."); }
    }

    private sealed record DailyReportDto(DateOnly Date, int TotalOrders, decimal TotalRevenue, string BestSeller, int BestSellerQuantity);
}
