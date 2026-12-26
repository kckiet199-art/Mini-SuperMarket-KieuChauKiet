using System.Drawing;
using System.Text.Json;
using System.Windows.Forms;

namespace MiniSupermarket.WinForms;

public sealed class FormLogin : Form
{
    private readonly Color primaryColor =
        Color.FromArgb(24, 30, 48);

    private readonly Color buttonColor =
        Color.FromArgb(41, 100, 180);

    private readonly TextBox _username = new();
    private readonly TextBox _password = new();

    private readonly Button _login = new();
    private readonly Button _exit = new();

    private readonly CheckBox _showPassword = new();
    private readonly Label _message = new();

    public FormLogin()
    {
        InitializeUI();
    }

    private void InitializeUI()
    {
        Text = "MiniMart POS - Đăng nhập";
        StartPosition = FormStartPosition.CenterScreen;

        ClientSize = new Size(820, 480);

        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        BackColor = Color.White;
        Font = new Font("Segoe UI", 10);

        // ===================================
        // PANEL BÊN TRÁI
        // ===================================

        Panel panelLeft = new()
        {
            Dock = DockStyle.Left,
            Width = 320,
            BackColor = primaryColor
        };

        Label lblLogo = new()
        {
            Text = "MiniMart",
            Font = new Font(
                "Segoe UI", 34, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(0, 120),
            Size = new Size(320, 70),
            TextAlign = ContentAlignment.MiddleCenter
        };

        Label lblPOS = new()
        {
            Text = "POINT OF SALE",
            Font = new Font(
                "Segoe UI", 15, FontStyle.Bold),
            ForeColor = Color.LightSkyBlue,
            Location = new Point(0, 195),
            Size = new Size(320, 40),
            TextAlign = ContentAlignment.MiddleCenter
        };

        Label lblDescription = new()
        {
            Text = "HỆ THỐNG QUẢN LÝ\nSIÊU THỊ MINI",
            Font = new Font("Segoe UI", 12),
            ForeColor = Color.WhiteSmoke,
            Location = new Point(15, 255),
            Size = new Size(290, 70),
            TextAlign = ContentAlignment.MiddleCenter
        };

        Label lblVersion = new()
        {
            Text = "Daily Fresh | Version 1.0",
            ForeColor = Color.LightGray,
            Location = new Point(0, 430),
            Size = new Size(320, 30),
            TextAlign = ContentAlignment.MiddleCenter
        };

        panelLeft.Controls.Add(lblLogo);
        panelLeft.Controls.Add(lblPOS);
        panelLeft.Controls.Add(lblDescription);
        panelLeft.Controls.Add(lblVersion);

        // ===================================
        // PANEL ĐĂNG NHẬP
        // ===================================

        Panel panelRight = new()
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White
        };

        Label lblTitle = new()
        {
            Text = "ĐĂNG NHẬP",
            Font = new Font(
                "Segoe UI", 25, FontStyle.Bold),
            ForeColor = primaryColor,
            Location = new Point(50, 35),
            AutoSize = true
        };

        Label lblSubtitle = new()
        {
            Text = "Vui lòng đăng nhập để sử dụng hệ thống.",
            ForeColor = Color.Gray,
            Location = new Point(53, 90),
            AutoSize = true
        };

        // Tài khoản

        Label lblUsername = new()
        {
            Text = "Tên đăng nhập",
            Font = new Font(
                "Segoe UI", 11, FontStyle.Bold),
            ForeColor = primaryColor,
            Location = new Point(53, 135),
            AutoSize = true
        };

        _username.Location = new Point(53, 165);
        _username.Size = new Size(390, 38);
        _username.Font = new Font("Segoe UI", 13);
        _username.PlaceholderText = "Nhập tên đăng nhập";
        _username.BorderStyle = BorderStyle.FixedSingle;
        _username.TabIndex = 0;

        // Mật khẩu

        Label lblPassword = new()
        {
            Text = "Mật khẩu",
            Font = new Font(
                "Segoe UI", 11, FontStyle.Bold),
            ForeColor = primaryColor,
            Location = new Point(53, 215),
            AutoSize = true
        };

        _password.Location = new Point(53, 245);
        _password.Size = new Size(390, 38);
        _password.Font = new Font("Segoe UI", 13);
        _password.PlaceholderText = "Nhập mật khẩu";
        _password.UseSystemPasswordChar = true;
        _password.BorderStyle = BorderStyle.FixedSingle;
        _password.TabIndex = 1;

        // Hiện mật khẩu

        _showPassword.Text = "Hiển thị mật khẩu";
        _showPassword.Location = new Point(53, 285);
        _showPassword.AutoSize = true;
        _showPassword.ForeColor = Color.DimGray;
        _showPassword.TabIndex = 2;

        _showPassword.CheckedChanged += (s, e) =>
        {
            _password.UseSystemPasswordChar =
                !_showPassword.Checked;
        };

        // Nút đăng nhập

        _login.Text = "ĐĂNG NHẬP HỆ THỐNG";
        _login.Location = new Point(53, 325);
        _login.Size = new Size(390, 48);
        _login.BackColor = buttonColor;
        _login.ForeColor = Color.White;
        _login.FlatStyle = FlatStyle.Flat;
        _login.FlatAppearance.BorderSize = 0;
        _login.Font = new Font(
            "Segoe UI", 11, FontStyle.Bold);
        _login.Cursor = Cursors.Hand;
        _login.TabIndex = 3;

        _login.Click += LoginAsync;

        // Thông báo lỗi

        _message.Location = new Point(53, 380);
        _message.Size = new Size(390, 42);
        _message.ForeColor = Color.Firebrick;
        _message.TextAlign = ContentAlignment.MiddleCenter;

        // Nút thoát

        _exit.Text = "Thoát chương trình";
        _exit.Location = new Point(53, 430);
        _exit.Size = new Size(390, 32);
        _exit.FlatStyle = FlatStyle.Flat;
        _exit.FlatAppearance.BorderSize = 0;
        _exit.BackColor = Color.FromArgb(240, 242, 245);
        _exit.ForeColor = primaryColor;
        _exit.Cursor = Cursors.Hand;
        _exit.TabIndex = 4;

        _exit.Click += (s, e) => Close();

        // Thêm control

        panelRight.Controls.Add(lblTitle);
        panelRight.Controls.Add(lblSubtitle);
        panelRight.Controls.Add(lblUsername);
        panelRight.Controls.Add(_username);
        panelRight.Controls.Add(lblPassword);
        panelRight.Controls.Add(_password);
        panelRight.Controls.Add(_showPassword);
        panelRight.Controls.Add(_login);
        panelRight.Controls.Add(_message);
        panelRight.Controls.Add(_exit);

        Controls.Add(panelRight);
        Controls.Add(panelLeft);

        AcceptButton = _login;

        Shown += (s, e) => _username.Focus();
    }

    // ===================================
    // XỬ LÝ ĐĂNG NHẬP
    // ===================================

    private async void LoginAsync(
        object? sender,
        EventArgs e)
    {
        string username = _username.Text.Trim();
        string password = _password.Text;

        _message.Text = "";

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            ShowError(
                "Vui lòng nhập đầy đủ tài khoản và mật khẩu.");

            return;
        }

        _login.Enabled = false;
        _username.Enabled = false;
        _password.Enabled = false;

        _login.Text = "ĐANG ĐĂNG NHẬP...";

        try
        {
            bool signedIn =
                await ApiClientService.LoginAsync(
                    username,
                    password);

            if (IsDisposed)
                return;

            if (!signedIn)
            {
                ShowError(
                    "Sai tài khoản hoặc mật khẩu!");

                _password.Clear();
                return;
            }

            _password.Clear();
            _showPassword.Checked = false;

            Hide();

            // Mở giao diện chính Buổi 4

            using var main = new FormMainShell();

            DialogResult result = main.ShowDialog();

            ApiClientService.Logout();

            if (result == DialogResult.Retry)
            {
                _username.Clear();
                _password.Clear();
                _message.Text = "";

                Show();
            }
            else
            {
                Close();
            }
        }
        catch (HttpRequestException)
        {
            ShowError(
                "Không thể kết nối đến máy chủ API.");
        }
        catch (TaskCanceledException)
        {
            ShowError(
                "Máy chủ phản hồi quá lâu. Hãy thử lại.");
        }
        catch (JsonException)
        {
            ShowError(
                "Phản hồi đăng nhập không hợp lệ.");
        }
        finally
        {
            if (!IsDisposed)
            {
                _login.Enabled = true;
                _username.Enabled = true;
                _password.Enabled = true;

                _login.Text = "ĐĂNG NHẬP HỆ THỐNG";

                if (Visible)
                    _username.Focus();
            }
        }
    }

    private void ShowError(string message)
    {
        _message.ForeColor = Color.Firebrick;
        _message.Text = message;
    }
}