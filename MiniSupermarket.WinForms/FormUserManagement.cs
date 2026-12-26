using System.Drawing;
using System.Net.Http.Json;
using System.Windows.Forms;

namespace MiniSupermarket.WinForms;

public class FormUserManagement : Form
{
    private DataGridView dgvUsers = new();

    private TextBox txtUsername = new();
    private TextBox txtFullName = new();
    private TextBox txtPassword = new();

    private ComboBox cboRole = new();

    public FormUserManagement()
    {
        InitializeUI();

        Load += async (s, e) =>
            await LoadUsersAsync();
    }

    private void InitializeUI()
    {
        BackColor = Color.White;

        dgvUsers.Dock = DockStyle.Fill;
        dgvUsers.ReadOnly = true;
        dgvUsers.AllowUserToAddRows = false;
        dgvUsers.AutoSizeColumnsMode =
            DataGridViewAutoSizeColumnsMode.Fill;
        dgvUsers.SelectionMode =
            DataGridViewSelectionMode.FullRowSelect;

        FlowLayoutPanel right = new()
        {
            Dock = DockStyle.Right,
            Width = 290,
            Padding = new Padding(15),
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };

        txtPassword.UseSystemPasswordChar = true;

        cboRole.DropDownStyle = ComboBoxStyle.DropDownList;

        cboRole.Items.AddRange(new object[]
        {
            "Admin",
            "Cashier",
            "Warehouse"
        });

        cboRole.SelectedIndex = 1;

        AddField(right, "Tên đăng nhập", txtUsername);
        AddField(right, "Họ và tên", txtFullName);
        AddField(right, "Mật khẩu", txtPassword);
        AddField(right, "Vai trò", cboRole);

        Button btnAdd = new()
        {
            Text = "Thêm tài khoản",
            Width = 240,
            Height = 40,
            BackColor = Color.SeaGreen,
            ForeColor = Color.White
        };

        Button btnRefresh = new()
        {
            Text = "Làm mới",
            Width = 240,
            Height = 40
        };

        right.Controls.Add(btnAdd);
        right.Controls.Add(btnRefresh);

        Controls.Add(dgvUsers);
        Controls.Add(right);

        btnAdd.Click += async (s, e) =>
            await AddUserAsync();

        btnRefresh.Click += async (s, e) =>
            await LoadUsersAsync();
    }

    private void AddField(
        FlowLayoutPanel panel,
        string title,
        Control control)
    {
        panel.Controls.Add(new Label
        {
            Text = title,
            AutoSize = true
        });

        control.Width = 240;
        control.Margin = new Padding(0, 5, 0, 12);

        panel.Controls.Add(control);
    }

    private async Task LoadUsersAsync()
    {
        if (!SessionManager.IsAdmin)
        {
            MessageBox.Show("Bạn không có quyền!");
            return;
        }

        try
        {
            var users = await ApiClientService.Client
                .GetFromJsonAsync<List<UserDto>>("users");

            dgvUsers.DataSource = users;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async Task AddUserAsync()
    {
        if (!SessionManager.IsAdmin)
            return;

        if (string.IsNullOrWhiteSpace(txtUsername.Text) ||
            string.IsNullOrWhiteSpace(txtPassword.Text) ||
            string.IsNullOrWhiteSpace(txtFullName.Text))
        {
            MessageBox.Show("Vui lòng nhập đầy đủ thông tin!");
            return;
        }

        var user = new
        {
            Username = txtUsername.Text.Trim(),
            FullName = txtFullName.Text.Trim(),
            Password = txtPassword.Text,
            Role = cboRole.SelectedItem?.ToString()
                ?? "Cashier"
        };

        try
        {
            var response = await ApiClientService.Client
                .PostAsJsonAsync("users", user);

            if (response.IsSuccessStatusCode)
            {
                MessageBox.Show("Tạo tài khoản thành công!");

                txtUsername.Clear();
                txtFullName.Clear();
                txtPassword.Clear();

                await LoadUsersAsync();
            }
            else
            {
                MessageBox.Show(
                    await response.Content.ReadAsStringAsync());
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }
}

public class UserDto
{
    public int Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}