using System.Drawing;
using System.Net.Http.Json;
using System.Windows.Forms;

namespace MiniSupermarket.WinForms;

public class FormQuickReport : Form
{
    private DateTimePicker dtpReportDate = new();

    private Label lblTotalOrders = new();
    private Label lblTotalRevenue = new();
    private Label lblBestSeller = new();

    public FormQuickReport()
    {
        InitializeUI();
    }

    private void InitializeUI()
    {
        Text = "Báo cáo doanh thu";
        BackColor = Color.FromArgb(244, 245, 247);
        Font = new Font("Segoe UI", 10);

        // Thanh chọn ngày báo cáo
        FlowLayoutPanel top = new()
        {
            Dock = DockStyle.Top,
            Height = 75,
            Padding = new Padding(15),
            BackColor = Color.White
        };

        Label lblDate = new()
        {
            Text = "Ngày báo cáo:",
            AutoSize = true,
            Margin = new Padding(0, 10, 10, 0)
        };

        dtpReportDate.Format = DateTimePickerFormat.Custom;
        dtpReportDate.CustomFormat = "dd/MM/yyyy";
        dtpReportDate.Width = 180;
        dtpReportDate.Value = DateTime.Today;

        Button btnRunReport = new()
        {
            Text = "Xem báo cáo",
            Width = 150,
            Height = 35,
            BackColor = Color.FromArgb(41, 100, 180),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };

        btnRunReport.FlatAppearance.BorderSize = 0;

        top.Controls.Add(lblDate);
        top.Controls.Add(dtpReportDate);
        top.Controls.Add(btnRunReport);

        // Khu vực hiển thị 3 thẻ KPI
        TableLayoutPanel cards = new()
        {
            Dock = DockStyle.Top,
            Height = 200,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(10)
        };

        for (int i = 0; i < 3; i++)
        {
            cards.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 33.33f));
        }

        cards.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        cards.Controls.Add(
            CreateCard(
                "TỔNG SỐ HÓA ĐƠN",
                lblTotalOrders,
                Color.RoyalBlue),
            0, 0);

        cards.Controls.Add(
            CreateCard(
                "TỔNG DOANH THU",
                lblTotalRevenue,
                Color.SeaGreen),
            1, 0);

        cards.Controls.Add(
            CreateCard(
                "MẶT HÀNG BÁN CHẠY NHẤT",
                lblBestSeller,
                Color.DarkOrange),
            2, 0);

        Controls.Add(cards);
        Controls.Add(top);

        // Sự kiện xem báo cáo
        btnRunReport.Click += async (s, e) =>
        {
            btnRunReport.Enabled = false;

            try
            {
                await LoadReportAsync();
            }
            finally
            {
                btnRunReport.Enabled = true;
            }
        };
    }

    // Tạo thẻ thống kê
    private Panel CreateCard(
        string title,
        Label value,
        Color color)
    {
        Panel panel = new()
        {
            Dock = DockStyle.Fill,
            BackColor = color,
            Margin = new Padding(8)
        };

        Label label = new()
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 60,
            ForeColor = Color.White,
            Font = new Font(
                "Segoe UI", 11, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        };

        value.Text = "--";
        value.Dock = DockStyle.Fill;
        value.ForeColor = Color.White;
        value.Font = new Font(
            "Segoe UI", 20, FontStyle.Bold);

        value.TextAlign =
            ContentAlignment.MiddleCenter;

        panel.Controls.Add(value);
        panel.Controls.Add(label);

        return panel;
    }

    // Lấy dữ liệu báo cáo từ API
    private async Task LoadReportAsync()
    {
        // Kiểm tra phân quyền
        if (!SessionManager.IsAdmin)
        {
            MessageBox.Show(
                "Bạn không có quyền xem báo cáo doanh thu!",
                "Từ chối truy cập",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return;
        }

        try
        {
            string date = dtpReportDate.Value
                .ToString("yyyy-MM-dd");

            using var response =
                await ApiClientService.SendAsync(
                    HttpMethod.Get,
                    $"reports/daily?date={date}");

            if (!response.IsSuccessStatusCode)
            {
                ResetReport();

                MessageBox.Show(
                    $"Không thể lấy báo cáo. HTTP: " +
                    $"{(int)response.StatusCode}",
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            var report = await response.Content
                .ReadFromJsonAsync<QuickReportDto>();

            if (report == null)
            {
                ResetReport();

                MessageBox.Show(
                    "Không có dữ liệu báo cáo!");

                return;
            }

            lblTotalOrders.Text =
                report.TotalOrders.ToString();

            lblTotalRevenue.Text =
                $"{report.TotalRevenue:N0} đ";

            lblBestSeller.Text =
                string.IsNullOrWhiteSpace(report.BestSeller)
                ? "Không có"
                : report.BestSeller;
        }
        catch (Exception ex)
        {
            ResetReport();

            MessageBox.Show(
                "Lỗi kết nối máy chủ: " + ex.Message,
                "Lỗi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void ResetReport()
    {
        lblTotalOrders.Text = "--";
        lblTotalRevenue.Text = "--";
        lblBestSeller.Text = "--";
    }
}

// DTO nhận dữ liệu báo cáo từ Backend
public class QuickReportDto
{
    public int TotalOrders { get; set; }

    public decimal TotalRevenue { get; set; }

    public string BestSeller { get; set; } = string.Empty;
}