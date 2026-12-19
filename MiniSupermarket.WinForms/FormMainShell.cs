using System.Drawing;

namespace MiniSupermarket.WinForms;

public sealed class FormMainShell : Form
{
    private static readonly Color SidebarColor = Color.FromArgb(24, 30, 48);
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = Color.FromArgb(244, 245, 247) };
    private readonly Label _title = new()
    {
        Text = "BÀN LÀM VIỆC HỆ THỐNG",
        AutoSize = true,
        Font = new Font("Segoe UI", 14, FontStyle.Bold),
        Location = new Point(24, 16)
    };
    private readonly Label _userInfo = new() { AutoSize = true, Font = new Font("Segoe UI", 10) };
    private readonly List<Button> _menuButtons = new();
    private Form? _activeForm;

    public FormMainShell()
    {
        Text = "Hệ thống Quản lý Bán lẻ & Tồn kho Siêu thị Mini";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1280, 720);
        MinimumSize = new Size(960, 600);

        var sidebar = new Panel { Dock = DockStyle.Left, Width = 230, BackColor = SidebarColor };
        var logo = new Label
        {
            Text = "MiniMart POS",
            Dock = DockStyle.Top,
            Height = 74,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        };
        var navigation = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(8, 8, 8, 0),
            BackColor = SidebarColor
        };
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 66, Padding = new Padding(8), BackColor = SidebarColor };
        var logout = CreateMenuButton("Đăng xuất");
        logout.Dock = DockStyle.Fill;
        logout.Click += Logout_Click;
        footer.Controls.Add(logout);

        AddMenu(navigation, "Bán hàng (POS)", "POS");
        AddMenu(navigation, "Quản lý Danh mục", "Category");
        AddMenu(navigation, "Quản lý Sản phẩm", "Product");
        AddMenu(navigation, "Quản lý Khách hàng", "Customer");
        AddMenu(navigation, "Báo cáo Doanh thu", "Reports");
        AddMenu(navigation, "Quản trị Tài khoản", "Users");

        sidebar.Controls.Add(navigation);
        sidebar.Controls.Add(logo);
        sidebar.Controls.Add(footer);

        var header = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Color.White };
        _userInfo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _userInfo.Location = new Point(770, 20);
        header.Controls.Add(_userInfo);
        header.Controls.Add(_title);
        var workspace = new Panel { Dock = DockStyle.Fill };
        workspace.Controls.Add(_content);
        workspace.Controls.Add(header);
        Controls.Add(workspace);
        Controls.Add(sidebar);
        Load += FormMainShell_Load;
    }

    private void FormMainShell_Load(object? sender, EventArgs e)
    {
        string role = SessionManager.CurrentRole;
        if (role is not ("Admin" or "Cashier" or "Warehouse"))
        {
            MessageBox.Show(this, "Tài khoản chưa được cấp quyền hạn hợp lệ!", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }
        _userInfo.Text = $"Nhân viên: {SessionManager.CurrentFullName} ({SessionManager.CurrentUsername}) | Vai trò: {role}";
        foreach (var button in _menuButtons)
            button.Visible = IsAllowed(button.Tag?.ToString() ?? string.Empty, role);

        string initialScreen = role switch
        {
            "Admin" => "Category",
            "Cashier" => "POS",
            "Warehouse" => "Product",
            _ => throw new InvalidOperationException("Vai trò không hợp lệ.")
        };
        _menuButtons.Single(button => Equals(button.Tag, initialScreen)).PerformClick();
    }

    private void AddMenu(FlowLayoutPanel navigation, string text, string screen)
    {
        var button = CreateMenuButton(text);
        button.Tag = screen;
        button.Click += (_, _) => OpenScreen(screen, button);
        navigation.Controls.Add(button);
        _menuButtons.Add(button);
    }

    private static Button CreateMenuButton(string text)
    {
        var button = new Button
        {
            Text = text,
            Height = 46,
            Width = 198,
            Margin = new Padding(0, 3, 0, 3),
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            BackColor = SidebarColor,
            Font = new Font("Segoe UI", 10),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static bool IsAllowed(string screen, string role) => role switch
    {
        "Admin" => true,
        "Cashier" => screen is "POS" or "Customer",
        "Warehouse" => screen is "Category" or "Product",
        _ => false
    };

    private void OpenScreen(string screen, Button button)
    {
        if (!IsAllowed(screen, SessionManager.CurrentRole))
        {
            MessageBox.Show(this, "Bạn không có quyền truy cập chức năng này.", "Từ chối", MessageBoxButtons.OK, MessageBoxIcon.Stop);
            return;
        }

        Form child = screen switch
        {
            "Category" => new FormCategoryManagement(),
            "Product" => new FormProductManagement(),
            "Customer" => new FormCustomerManagement(),
            "POS" => new FormPOS(),
            "Reports" => new FormQuickReport(),
            "Users" => new FormUserManagement(),
            _ => throw new InvalidOperationException($"Không nhận diện màn hình: {screen}")
        };
        if (_activeForm is not null)
        {
            _activeForm.Close();
            _activeForm.Dispose();
        }
        foreach (var menuButton in _menuButtons)
            menuButton.BackColor = SidebarColor;
        button.BackColor = Color.FromArgb(41, 100, 180);
        _activeForm = child;
        child.TopLevel = false;
        child.FormBorderStyle = FormBorderStyle.None;
        child.Dock = DockStyle.Fill;
        _content.Controls.Clear();
        _content.Controls.Add(child);
        _title.Text = button.Text.ToUpperInvariant();
        child.Show();
    }

    private void Logout_Click(object? sender, EventArgs e)
    {
        if (MessageBox.Show(this, "Bạn có chắc chắn muốn đăng xuất phiên làm việc?", "Xác nhận", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        SessionManager.Clear();
        DialogResult = DialogResult.Retry;
        Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _activeForm?.Dispose();
        base.OnFormClosed(e);
    }
}
