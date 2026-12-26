using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MiniSupermarket.WinForms;

public abstract class ManagementForm<T> : Form where T : class
{
    private readonly string _route;
    private T? _selectedItem;
    private readonly TextBox _id = new() { ReadOnly = true, Width = 55 };
    private readonly TextBox _name = new() { Width = 185 };
    private readonly TextBox _extra = new() { Width = 220 };
    private readonly TextBox _keyword = new() { Width = 185 };
    private readonly TableLayoutPanel _layout = new();
    private readonly FlowLayoutPanel _fields = new() { AutoSize = true, Dock = DockStyle.Fill };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoGenerateColumns = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };

    protected ManagementForm(string title, string route, string nameLabel, string extraLabel,
        string idProperty, string nameProperty, string extraProperty, bool canDelete = true, bool canEdit = true)
    {
        _route = route;
        Text = $"{title} - Quyền hiện tại: {SessionManager.CurrentRole}";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(820, 480);
        MinimumSize = new Size(590, 360);

        var search = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        search.Controls.AddRange(new Control[] { LabelFor("Từ khóa"), _keyword });
        AddButton(search, "Tìm kiếm", () => LoadAsync($"?keyword={Uri.EscapeDataString(_keyword.Text.Trim())}"));
        AddButton(search, "Tải tất cả", () =>
        {
            _keyword.Clear();
            return LoadAsync();
        });

        _fields.Controls.AddRange(new Control[]
        {
            LabelFor("ID"), _id, LabelFor(nameLabel), _name, LabelFor(extraLabel), _extra
        });

        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        AddButton(actions, "Thêm", () => SaveAsync(false));
        AddButton(actions, "Sửa", () => SaveAsync(true));
        var delete = AddButton(actions, canDelete ? "Xóa" : "Xóa (Chỉ Admin)", DeleteAsync);
        delete.Enabled = canDelete;
        AddButton(actions, "Làm mới ô nhập", () =>
        {
            ClearFields();
            return Task.CompletedTask;
        });

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = idProperty, FillWeight = 25 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = nameLabel, DataPropertyName = nameProperty });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = extraLabel, DataPropertyName = extraProperty });
        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not T item)
                return;

            var values = ReadItem(item);
            _selectedItem = item;
            _id.Text = values.Id.ToString();
            _name.Text = values.Name;
            _extra.Text = values.Extra;
            ShowAdditionalFields(item);
        };

        _layout.Dock = DockStyle.Fill;
        _layout.Padding = new Padding(12);
        _layout.ColumnCount = 1;
        _layout.RowCount = 4;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 3; i++)
            _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _layout.Controls.Add(search, 0, 0);
        _fields.Visible = actions.Visible = canEdit;
        _layout.Controls.Add(_fields, 0, 1);
        _layout.Controls.Add(actions, 0, 2);
        _layout.Controls.Add(_grid, 0, 3);
        Controls.Add(_layout);
        Load += async (_, _) => await RunAsync(() => LoadAsync());
    }

    protected abstract T CreateItem(string name, string extra);
    protected void AddField(string label, Control input, string property)
    {
        _fields.Controls.AddRange(new[] { LabelFor(label), input });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = label, DataPropertyName = property });
    }

    protected virtual void ShowAdditionalFields(T? item) { }
    protected virtual T EditItem(T item, string name, string extra) => CreateItem(name, extra);
    protected abstract (int Id, string Name, string Extra) ReadItem(T item);

    private static Label LabelFor(string text)
        => new() { Text = text, AutoSize = true, Margin = new Padding(3, 6, 3, 0) };

    private Button AddButton(FlowLayoutPanel panel, string text, Func<Task> action)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += async (_, _) => await RunAsync(action);
        panel.Controls.Add(button);
        return button;
    }

    private async Task LoadAsync(string? query = null)
    {
        string path = query == null ? _route : $"{_route}/search{query}";
        using var response = await ApiClientService.SendAsync(HttpMethod.Get, path);
        if (await CheckResponseAsync(response))
        {
            _grid.DataSource = await response.Content.ReadFromJsonAsync<List<T>>() ?? new List<T>();
            ClearFields();
        }
    }

    private void ClearFields()
    {
        _grid.ClearSelection();
        _selectedItem = null;
        _id.Clear();
        _name.Clear();
        _extra.Clear();
        ShowAdditionalFields(null);
    }

    private async Task SaveAsync(bool update)
    {
        if (update && _selectedItem is null)
        {
            MessageBox.Show(this, "Hãy chọn dòng cần sửa.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            MessageBox.Show(this, "Vui lòng nhập tên.");
            return;
        }

        string name = _name.Text.Trim();
        string extra = _extra.Text.Trim();
        var item = update ? EditItem(_selectedItem!, name, extra) : CreateItem(name, extra);
        using var response = await ApiClientService.SendAsync(
            update ? HttpMethod.Put : HttpMethod.Post,
            update ? $"{_route}/{_id.Text}" : _route,
            JsonContent.Create(item));

        if (await CheckResponseAsync(response))
        {
            MessageBox.Show(this, update ? "Sửa thành công." : "Thêm thành công.");
            _keyword.Clear();
            await LoadAsync();
        }
    }

    private async Task DeleteAsync()
    {
        if (!int.TryParse(_id.Text, out int id))
        {
            MessageBox.Show(this, "Hãy chọn dòng cần xóa.");
            return;
        }

        if (MessageBox.Show(this, "Bạn có muốn xóa dòng đã chọn?", "Xác nhận", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;

        using var response = await ApiClientService.SendAsync(HttpMethod.Delete, $"{_route}/{id}");
        if (await CheckResponseAsync(response))
        {
            MessageBox.Show(this, "Xóa thành công.");
            _keyword.Clear();
            await LoadAsync();
        }
    }

    private async Task<bool> CheckResponseAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return true;

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            SessionManager.Clear();
            MessageBox.Show(this, "Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.");
            if (Parent?.FindForm() is FormMainShell shell)
                shell.DialogResult = DialogResult.Retry;
            else if (Owner is FormMain menu)
                menu.DialogResult = DialogResult.Retry;
            Close();
            return false;
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            MessageBox.Show(this, "Tài khoản hiện tại không có quyền thực hiện thao tác này.");
            return false;
        }

        string message = $"API trả về HTTP {(int)response.StatusCode}.";
        try
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (json.RootElement.TryGetProperty("message", out var value))
                message = value.GetString() ?? message;
            else if (json.RootElement.TryGetProperty("errors", out var errors))
                message = string.Join(Environment.NewLine, errors.EnumerateObject()
                    .SelectMany(error => error.Value.EnumerateArray())
                    .Select(error => error.GetString()));
        }
        catch (JsonException)
        {
            // Giữ thông báo HTTP khi phản hồi không có nội dung JSON.
        }

        MessageBox.Show(this, message);
        return false;
    }

    private async Task RunAsync(Func<Task> action)
    {
        _layout.Enabled = false;
        try
        {
            await action();
        }
        catch (HttpRequestException ex)
        {
            MessageBox.Show(this, "Lỗi khi gọi API. Kiểm tra Swagger và cổng HTTPS.\n" + ex.Message);
        }
        catch (TaskCanceledException)
        {
            MessageBox.Show(this, "API phản hồi quá lâu. Hãy thử lại.");
        }
        catch (JsonException)
        {
            MessageBox.Show(this, "Dữ liệu API trả về không đúng định dạng.");
        }
        finally
        {
            if (!IsDisposed)
                _layout.Enabled = true;
        }
    }
}
