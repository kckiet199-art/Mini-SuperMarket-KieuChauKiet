using System.Text.Json;

namespace MiniSupermarket.WinForms;

public sealed class FormLogin : Form
{
    private readonly TextBox _username = new() { Dock = DockStyle.Top };
    private readonly TextBox _password = new() { Dock = DockStyle.Top, UseSystemPasswordChar = true };
    private readonly Button _login = new() { Text = "Đăng nhập hệ thống", AutoSize = true };

    public FormLogin()
    {
        Text = "Daily Fresh – Đăng nhập";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(365, 180);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 1, RowCount = 5
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < layout.RowCount; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = "Tài khoản", AutoSize = true }, 0, 0);
        layout.Controls.Add(_username, 0, 1);
        layout.Controls.Add(new Label { Text = "Mật khẩu", AutoSize = true }, 0, 2);
        layout.Controls.Add(_password, 0, 3);
        layout.Controls.Add(_login, 0, 4);
        Controls.Add(layout);
        AcceptButton = _login;
        _login.Click += LoginAsync;
    }

    private async void LoginAsync(object? sender, EventArgs e)
    {
        string username = _username.Text.Trim();
        string password = _password.Text;
        if (string.IsNullOrEmpty(username) || string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show(this, "Vui lòng nhập đầy đủ tài khoản và mật khẩu.");
            return;
        }

        _login.Enabled = false;
        try
        {
            bool signedIn = await ApiClientService.LoginAsync(username, password);
            if (IsDisposed)
                return;

            if (!signedIn)
            {
                MessageBox.Show(this, "Sai tài khoản hoặc mật khẩu.");
                return;
            }

            _password.Clear();
            Hide();
            using var menu = new FormMainShell();
            menu.ShowDialog();
            SessionManager.Clear();
            if (menu.DialogResult == DialogResult.Retry)
            {
                Show();
                _username.Focus();
            }
            else
            {
                Close();
            }
        }
        catch (HttpRequestException)
        {
            MessageBox.Show(this, "Không thể đăng nhập. Kiểm tra API và chứng chỉ HTTPS tại cổng 7123.");
        }
        catch (TaskCanceledException)
        {
            MessageBox.Show(this, "API phản hồi quá lâu. Hãy thử lại.");
        }
        catch (JsonException)
        {
            MessageBox.Show(this, "Phản hồi đăng nhập không hợp lệ.");
        }
        finally
        {
            if (!IsDisposed)
                _login.Enabled = true;
        }
    }
}
