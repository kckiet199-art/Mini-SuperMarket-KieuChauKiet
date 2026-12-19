using System.Net.Http.Json;

namespace MiniSupermarket.WinForms;

public sealed class FormUserManagement : Form
{
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false };
    private readonly TextBox _username = new() { Width = 170 };
    private readonly TextBox _fullName = new() { Width = 200 };
    private readonly TextBox _password = new() { Width = 140, UseSystemPasswordChar = true };
    private readonly ComboBox _role = new() { Width = 130, DropDownStyle = ComboBoxStyle.DropDownList };
    private UserDto? _selected;

    public FormUserManagement()
    {
        Text = "Quản trị tài khoản";
        _role.Items.AddRange(new object[] { "Admin", "Cashier", "Warehouse" });
        _role.SelectedIndex = 1;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 4 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var entry = new FlowLayoutPanel { AutoSize = true };
        AddField(entry, "Username", _username);
        AddField(entry, "Họ tên", _fullName);
        AddField(entry, "Mật khẩu", _password);
        AddField(entry, "Vai trò", _role);
        AddButton(entry, "Tạo tài khoản", CreateUserAsync);
        var actions = new FlowLayoutPanel { AutoSize = true };
        AddButton(actions, "Nạp danh sách", LoadUsersAsync);
        AddButton(actions, "Đặt lại mật khẩu", ResetPasswordAsync);
        AddButton(actions, "Khóa/Mở khóa", ToggleStatusAsync);
        _grid.SelectionChanged += (_, _) => _selected = _grid.CurrentRow?.DataBoundItem as UserDto;
        root.Controls.Add(new Label { Text = "Chỉ Admin được quản trị tài khoản.", AutoSize = true, Padding = new Padding(0, 0, 0, 8) }, 0, 0);
        root.Controls.Add(entry, 0, 1);
        root.Controls.Add(actions, 0, 2);
        var content = new Panel { Dock = DockStyle.Fill };
        content.Controls.Add(_grid);
        root.Controls.Add(content, 0, 3);
        Controls.Add(root);
        Shown += async (_, _) => await RunAsync(LoadUsersAsync);
    }

    private static void AddField(FlowLayoutPanel panel, string label, Control control)
    {
        var field = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Margin = new Padding(4) };
        field.Controls.Add(new Label { Text = label, AutoSize = true });
        field.Controls.Add(control);
        panel.Controls.Add(field);
    }

    private void AddButton(FlowLayoutPanel panel, string text, Func<Task> action)
    {
        var button = new Button { Text = text, AutoSize = true, Margin = new Padding(4, 18, 4, 4) };
        button.Click += async (_, _) => await RunAsync(action);
        panel.Controls.Add(button);
    }

    private async Task LoadUsersAsync()
    {
        using var response = await ApiClientService.SendAsync(HttpMethod.Get, "users");
        if (await ApiResponseHelper.EnsureSuccessAsync(this, response))
            _grid.DataSource = await response.Content.ReadFromJsonAsync<List<UserDto>>() ?? new();
    }

    private async Task CreateUserAsync()
    {
        if (string.IsNullOrWhiteSpace(_username.Text) || string.IsNullOrWhiteSpace(_fullName.Text) || string.IsNullOrWhiteSpace(_password.Text))
        {
            MessageBox.Show(this, "Nhập username, họ tên và mật khẩu.");
            return;
        }
        var request = new CreateUserRequest(_username.Text.Trim(), _fullName.Text.Trim(), _password.Text, _role.SelectedItem!.ToString()!);
        using var response = await ApiClientService.SendAsync(HttpMethod.Post, "users", JsonContent.Create(request));
        if (await ApiResponseHelper.EnsureSuccessAsync(this, response))
        {
            _username.Clear(); _fullName.Clear(); _password.Clear();
            await LoadUsersAsync();
        }
    }

    private async Task ResetPasswordAsync()
    {
        if (_selected is null) { MessageBox.Show(this, "Chọn tài khoản trước."); return; }
        string password = _password.Text;
        if (string.IsNullOrWhiteSpace(password)) { MessageBox.Show(this, "Nhập mật khẩu mới vào ô Mật khẩu."); return; }
        using var response = await ApiClientService.SendAsync(HttpMethod.Put, $"users/{_selected.UserAccountId}/password", JsonContent.Create(new { password }));
        if (await ApiResponseHelper.EnsureSuccessAsync(this, response)) { _password.Clear(); MessageBox.Show(this, "Đã đặt lại mật khẩu."); }
    }

    private async Task ToggleStatusAsync()
    {
        if (_selected is null) { MessageBox.Show(this, "Chọn tài khoản trước."); return; }
        bool active = !_selected.IsActive;
        using var response = await ApiClientService.SendAsync(HttpMethod.Put, $"users/{_selected.UserAccountId}/status", JsonContent.Create(new { isActive = active }));
        if (await ApiResponseHelper.EnsureSuccessAsync(this, response)) await LoadUsersAsync();
    }

    private async Task RunAsync(Func<Task> action)
    {
        try { await action(); }
        catch (HttpRequestException ex) { MessageBox.Show(this, $"Không thể kết nối API: {ex.Message}"); }
        catch (TaskCanceledException) { MessageBox.Show(this, "API phản hồi quá lâu."); }
        catch (System.Text.Json.JsonException) { MessageBox.Show(this, "Dữ liệu API trả về không hợp lệ."); }
    }

    private sealed record UserDto(int UserAccountId, string Username, string FullName, string Role, bool IsActive);
    private sealed record CreateUserRequest(string Username, string FullName, string Password, string Role);
}
