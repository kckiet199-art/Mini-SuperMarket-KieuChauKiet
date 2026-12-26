using System.Drawing;
using System.Windows.Forms;

namespace MiniSupermarket.WinForms;

public class FormMainShell : Form
{
    private readonly Color sidebarColor =
        Color.FromArgb(24, 30, 48);

    private readonly Color activeColor =
        Color.FromArgb(41, 100, 180);

    private Panel panelSidebar = new();
    private Panel panelTopHeader = new();
    private Panel panelMainContent = new();

    private Label lblTitle = new();
    private Label lblUserInfo = new();

    private Button btnPOS = new();
    private Button btnOrderHistory = new();
    private Button btnCategory = new();
    private Button btnProduct = new();
    private Button btnCustomer = new();
    private Button btnReports = new();
    private Button btnUserManage = new();
    private Button btnLogout = new();

    private Form? activeForm;

    public FormMainShell()
    {
        InitializeUI();
        Load += FormMainShell_Load;
    }

    private void InitializeUI()
    {
        Text = "MiniMart - Quản lý siêu thị";
        Size = new Size(1280, 720);
        MinimumSize = new Size(1000, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);

        panelSidebar.Dock = DockStyle.Left;
        panelSidebar.Width = 230;
        panelSidebar.BackColor = sidebarColor;

        panelTopHeader.Dock = DockStyle.Top;
        panelTopHeader.Height = 65;
        panelTopHeader.BackColor = Color.White;

        panelMainContent.Dock = DockStyle.Fill;
        panelMainContent.BackColor =
            Color.FromArgb(244, 245, 247);

        Label logo = new Label
        {
            Text = "MiniMart POS",
            Height = 85,
            Dock = DockStyle.Top,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        };

        lblTitle.Text = "BÀN LÀM VIỆC";
        lblTitle.Dock = DockStyle.Fill;
        lblTitle.Font =
            new Font("Segoe UI", 14, FontStyle.Bold);
        lblTitle.TextAlign = ContentAlignment.MiddleLeft;
        lblTitle.Padding = new Padding(15, 0, 0, 0);

        lblUserInfo.Dock = DockStyle.Right;
        lblUserInfo.Width = 320;
        lblUserInfo.TextAlign = ContentAlignment.MiddleRight;
        lblUserInfo.Padding = new Padding(0, 0, 15, 0);

        btnPOS = CreateButton("Bán hàng POS");
        btnOrderHistory = CreateButton("Đơn đã bán");
        btnCategory = CreateButton(SessionManager.IsCashier ? "Xem danh mục" : "Quản lý danh mục");
        btnProduct = CreateButton(SessionManager.IsCashier ? "Xem sản phẩm" : "Quản lý sản phẩm");
        btnCustomer = CreateButton("Quản lý khách hàng");
        btnReports = CreateButton("Báo cáo doanh thu");
        btnUserManage = CreateButton("Quản trị tài khoản");

        btnLogout = CreateButton("Đăng xuất");
        btnLogout.Dock = DockStyle.Bottom;
        btnLogout.BackColor = Color.Firebrick;

        panelSidebar.Controls.Add(btnUserManage);
        panelSidebar.Controls.Add(btnReports);
        panelSidebar.Controls.Add(btnCustomer);
        panelSidebar.Controls.Add(btnProduct);
        panelSidebar.Controls.Add(btnCategory);
        panelSidebar.Controls.Add(btnOrderHistory);
        panelSidebar.Controls.Add(btnPOS);
        panelSidebar.Controls.Add(logo);
        panelSidebar.Controls.Add(btnLogout);

        panelTopHeader.Controls.Add(lblTitle);
        panelTopHeader.Controls.Add(lblUserInfo);

        Controls.Add(panelMainContent);
        Controls.Add(panelTopHeader);
        Controls.Add(panelSidebar);

        btnPOS.Click += (s, e) =>
        {
            if (CheckPermission("Admin", "Cashier"))
                OpenChildForm(
                    new FormPOS(),
                    "BÁN HÀNG POS",
                    btnPOS);
        };

        btnOrderHistory.Click += (_, _) =>
        {
            if (CheckPermission("Cashier"))
                OpenChildForm(new FormOrderHistory(), "ĐƠN ĐÃ BÁN", btnOrderHistory);
        };

        btnCategory.Click += (s, e) =>
        {
            if (CheckPermission("Admin", "Cashier", "Warehouse"))
                OpenChildForm(
                    new FormCategoryManagement(),
                    SessionManager.IsCashier ? "XEM DANH MỤC" : "QUẢN LÝ DANH MỤC",
                    btnCategory);
        };

        btnProduct.Click += (s, e) =>
        {
            if (CheckPermission("Admin", "Cashier", "Warehouse"))
                OpenChildForm(
                    new FormProductManagement(),
                    SessionManager.IsCashier ? "XEM SẢN PHẨM" : "QUẢN LÝ SẢN PHẨM",
                    btnProduct);
        };

        btnCustomer.Click += (s, e) =>
        {
            if (CheckPermission("Admin", "Cashier"))
                OpenChildForm(
                    new FormCustomerManagement(),
                    "QUẢN LÝ KHÁCH HÀNG",
                    btnCustomer);
        };

        btnReports.Click += (s, e) =>
        {
            if (CheckPermission("Admin"))
                OpenChildForm(
                    new FormQuickReport(),
                    "BÁO CÁO DOANH THU",
                    btnReports);
        };

        btnUserManage.Click += (s, e) =>
        {
            if (CheckPermission("Admin"))
                OpenChildForm(
                    new FormUserManagement(),
                    "QUẢN TRỊ TÀI KHOẢN",
                    btnUserManage);
        };

        btnLogout.Click += BtnLogout_Click;
    }

    private Button CreateButton(string text)
    {
        Button button = new Button
        {
            Text = text,
            Dock = DockStyle.Top,
            Height = 50,
            FlatStyle = FlatStyle.Flat,
            BackColor = sidebarColor,
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(15, 0, 0, 0),
            Cursor = Cursors.Hand
        };

        button.FlatAppearance.BorderSize = 0;

        return button;
    }

    private void FormMainShell_Load(object? sender, EventArgs e)
    {
        lblUserInfo.Text =
            $"Nhân viên: {SessionManager.CurrentUsername}" +
            $" | {SessionManager.CurrentRole}";

        ApplyRolePermissions();

        if (SessionManager.IsAdmin)
            btnCategory.PerformClick();

        else if (SessionManager.IsCashier)
            btnPOS.PerformClick();

        else if (SessionManager.IsWarehouse)
            btnProduct.PerformClick();

        else
        {
            MessageBox.Show("Vai trò không hợp lệ!");
            Close();
        }
    }

    private void ApplyRolePermissions()
    {
        btnOrderHistory.Visible = SessionManager.IsCashier;
        btnPOS.Visible =
            SessionManager.HasRole("Admin", "Cashier");

        btnCategory.Visible =
            SessionManager.HasRole("Admin", "Cashier", "Warehouse");

        btnProduct.Visible =
            SessionManager.HasRole("Admin", "Cashier", "Warehouse");

        btnCustomer.Visible =
            SessionManager.HasRole("Admin", "Cashier");

        btnReports.Visible =
            SessionManager.IsAdmin;

        btnUserManage.Visible =
            SessionManager.IsAdmin;
    }

    private bool CheckPermission(params string[] roles)
    {
        if (SessionManager.HasRole(roles))
            return true;

        MessageBox.Show(
            "Bạn không có quyền sử dụng chức năng này!",
            "Từ chối truy cập",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);

        return false;
    }

    private void OpenChildForm(
        Form child,
        string title,
        Button button)
    {
        activeForm?.Close();
        activeForm?.Dispose();

        activeForm = child;

        child.TopLevel = false;
        child.FormBorderStyle = FormBorderStyle.None;
        child.Dock = DockStyle.Fill;

        panelMainContent.Controls.Clear();
        panelMainContent.Controls.Add(child);

        lblTitle.Text = title;

        foreach (Control control in panelSidebar.Controls)
        {
            if (control is Button btn && btn != btnLogout)
                btn.BackColor = sidebarColor;
        }

        button.BackColor = activeColor;

        child.Show();
    }

    private void BtnLogout_Click(object? sender, EventArgs e)
    {
        var result = MessageBox.Show(
            "Bạn có chắc chắn muốn đăng xuất?",
            "Xác nhận",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (result != DialogResult.Yes)
            return;

        SessionManager.Clear();

        DialogResult = DialogResult.Retry;

        Close();
    }
}