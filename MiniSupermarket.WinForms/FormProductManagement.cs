using System.Net.Http.Json;

namespace MiniSupermarket.WinForms;

public sealed class FormProductManagement : Form
{
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false
    };
    private readonly TextBox _search = new() { Width = 220 };
    private readonly ComboBox _filterCategory = new() { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _id = new() { ReadOnly = true, Width = 80 };
    private readonly TextBox _barcode = new() { Width = 200, MaxLength = 50 };
    private readonly TextBox _name = new() { Width = 240, MaxLength = 150 };
    private readonly NumericUpDown _price = new() { Width = 160, Maximum = 1000000000, DecimalPlaces = 2, ThousandsSeparator = true };
    private readonly NumericUpDown _stock = new() { Width = 120, Maximum = 1000000 };
    private readonly ComboBox _category = new() { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };

    public FormProductManagement()
    {
        Text = "Quản lý sản phẩm";
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var searchBar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        searchBar.Controls.Add(new Label { Text = "Mã vạch/Tên", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        searchBar.Controls.Add(_search);
        searchBar.Controls.Add(new Label { Text = "Nhóm hàng", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        searchBar.Controls.Add(_filterCategory);
        AddButton(searchBar, "Tìm", SearchAsync);
        AddButton(searchBar, "Tải lại", LoadProductsAsync);

        var editor = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 8) };
        AddField(editor, "ID", _id);
        AddField(editor, "Mã vạch", _barcode);
        AddField(editor, "Tên sản phẩm", _name);
        AddField(editor, "Đơn giá", _price);
        AddField(editor, "Tồn kho", _stock);
        AddField(editor, "Nhóm hàng", _category);
        AddButton(editor, "Thêm", AddAsync);
        AddButton(editor, "Cập nhật", UpdateAsync);
        AddButton(editor, "Xóa", DeleteAsync);
        _grid.CellClick += Grid_CellClick;
        root.Controls.Add(searchBar, 0, 0);
        root.Controls.Add(editor, 0, 1);
        root.Controls.Add(_grid, 0, 2);
        Controls.Add(root);
        Shown += async (_, _) => await RunAsync(async () =>
        {
            await LoadCategoriesAsync();
            await LoadProductsAsync();
        });
    }

    private static void AddField(FlowLayoutPanel panel, string label, Control input)
    {
        var container = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Margin = new Padding(4) };
        container.Controls.Add(new Label { Text = label, AutoSize = true });
        container.Controls.Add(input);
        panel.Controls.Add(container);
    }

    private void AddButton(FlowLayoutPanel panel, string text, Func<Task> action)
    {
        var button = new Button { Text = text, AutoSize = true, Margin = new Padding(4, 18, 4, 4) };
        button.Click += async (_, _) => await RunAsync(action);
        panel.Controls.Add(button);
    }

    private async Task LoadCategoriesAsync()
    {
        using var response = await ApiClientService.SendAsync(HttpMethod.Get, "categories");
        if (!await ApiResponseHelper.EnsureSuccessAsync(this, response)) return;
        var categories = await response.Content.ReadFromJsonAsync<List<CategoryDto>>() ?? new();
        _category.DataSource = categories;
        _category.DisplayMember = nameof(CategoryDto.CategoryName);
        _category.ValueMember = nameof(CategoryDto.CategoryId);
        _filterCategory.DataSource = categories.ToList();
        _filterCategory.DisplayMember = nameof(CategoryDto.CategoryName);
        _filterCategory.ValueMember = nameof(CategoryDto.CategoryId);
        _filterCategory.SelectedIndex = -1;
    }

    private async Task LoadProductsAsync()
    {
        using var response = await ApiClientService.SendAsync(HttpMethod.Get, $"products{BuildFilterQuery()}");
        if (await ApiResponseHelper.EnsureSuccessAsync(this, response))
            _grid.DataSource = await response.Content.ReadFromJsonAsync<List<ProductDto>>() ?? new();
    }

    private Task SearchAsync() => LoadProductsAsync();

    private string BuildFilterQuery()
    {
        var parameters = new List<string>();
        if (!string.IsNullOrWhiteSpace(_search.Text))
            parameters.Add($"keyword={Uri.EscapeDataString(_search.Text.Trim())}");
        if (_filterCategory.SelectedValue is int categoryId)
            parameters.Add($"categoryId={categoryId}");
        return parameters.Count == 0 ? string.Empty : $"?{string.Join("&", parameters)}";
    }

    private async Task AddAsync()
    {
        if (!ValidateInput()) return;
        using var response = await ApiClientService.SendAsync(HttpMethod.Post, "products", JsonContent.Create(CreateProduct()));
        if (await ApiResponseHelper.EnsureSuccessAsync(this, response))
        {
            MessageBox.Show(this, "Đã thêm sản phẩm.");
            await LoadProductsAsync();
            ClearEditor();
        }
    }

    private async Task UpdateAsync()
    {
        if (!int.TryParse(_id.Text, out int id) || !ValidateInput())
        {
            MessageBox.Show(this, "Chọn sản phẩm cần cập nhật và kiểm tra dữ liệu.");
            return;
        }
        using var response = await ApiClientService.SendAsync(HttpMethod.Put, $"products/{id}", JsonContent.Create(CreateProduct()));
        if (await ApiResponseHelper.EnsureSuccessAsync(this, response))
        {
            MessageBox.Show(this, "Đã cập nhật sản phẩm.");
            await LoadProductsAsync();
        }
    }

    private async Task DeleteAsync()
    {
        if (!int.TryParse(_id.Text, out int id))
        {
            MessageBox.Show(this, "Chọn sản phẩm cần xóa.");
            return;
        }
        if (MessageBox.Show(this, "Xác nhận xóa sản phẩm đã chọn?", "Xác nhận", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;
        using var response = await ApiClientService.SendAsync(HttpMethod.Delete, $"products/{id}");
        if (await ApiResponseHelper.EnsureSuccessAsync(this, response))
        {
            await LoadProductsAsync();
            ClearEditor();
        }
    }

    private ProductDto CreateProduct() => new()
    {
        Barcode = _barcode.Text.Trim(),
        ProductName = _name.Text.Trim(),
        Price = _price.Value,
        StockQuantity = (int)_stock.Value,
        CategoryId = (int)(_category.SelectedValue ?? 0)
    };

    private bool ValidateInput()
    {
        if (string.IsNullOrWhiteSpace(_barcode.Text) || string.IsNullOrWhiteSpace(_name.Text) || _category.SelectedValue is null)
        {
            MessageBox.Show(this, "Nhập mã vạch, tên sản phẩm và chọn nhóm hàng.");
            return false;
        }
        return true;
    }

    private void Grid_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not ProductDto product) return;
        _id.Text = product.ProductId.ToString();
        _barcode.Text = product.Barcode;
        _name.Text = product.ProductName;
        _price.Value = Math.Min(_price.Maximum, product.Price);
        _stock.Value = Math.Min(_stock.Maximum, product.StockQuantity);
        _category.SelectedValue = product.CategoryId;
    }

    private void ClearEditor()
    {
        _id.Clear();
        _barcode.Clear();
        _name.Clear();
        _price.Value = 0;
        _stock.Value = 0;
    }

    private async Task RunAsync(Func<Task> action)
    {
        try { await action(); }
        catch (HttpRequestException ex) { MessageBox.Show(this, $"Không thể kết nối API: {ex.Message}"); }
        catch (TaskCanceledException) { MessageBox.Show(this, "API phản hồi quá lâu."); }
        catch (System.Text.Json.JsonException) { MessageBox.Show(this, "Dữ liệu API trả về không hợp lệ."); }
    }
}
