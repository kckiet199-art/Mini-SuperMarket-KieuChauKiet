using System.Net.Http.Json;

namespace MiniSupermarket.WinForms;

internal sealed class FormPosProductPicker : Form
{
    private readonly TextBox search = new() { Width = 230, PlaceholderText = "Tên hoặc mã vạch" };
    private readonly ComboBox categories = new() { Width = 175, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown quantity = new() { Minimum = 1, Maximum = 1000000, Width = 75 };
    private readonly DataGridView products = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, AllowUserToAddRows = false,
        MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, RowHeadersVisible = false
    };
    private readonly Button add = new() { Text = "Thêm vào giỏ", AutoSize = true, MinimumSize = new Size(110, 30) };
    private List<ProductDto> catalog = new();

    public string? SelectedBarcode { get; private set; }
    public int Quantity => (int)quantity.Value;

    public FormPosProductPicker()
    {
        Text = "Thêm nhanh sản phẩm";
        ClientSize = new Size(760, 470);
        MinimumSize = new Size(610, 330);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        toolbar.Controls.AddRange(new Control[] { search, categories });
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };
        var close = new Button { Text = "Đóng", AutoSize = true, DialogResult = DialogResult.Cancel };
        footer.Controls.AddRange(new Control[]
        {
            new Label { Text = "Số lượng", AutoSize = true, Margin = new Padding(3, 7, 3, 0) }, quantity, add, close
        });

        AddColumn("Mã vạch", nameof(ProductDto.Barcode), 85);
        AddColumn("Tên sản phẩm", nameof(ProductDto.ProductName), 160);
        AddColumn("Đơn giá", nameof(ProductDto.Price), 65, "N0");
        AddColumn("Tồn kho", nameof(ProductDto.StockQuantity), 45, "N0");
        Controls.Add(products);
        Controls.Add(footer);
        Controls.Add(toolbar);
        AcceptButton = add;
        CancelButton = close;
        search.TextChanged += (_, _) => ApplyFilter();
        categories.SelectedValueChanged += (_, _) => ApplyFilter();
        add.Click += (_, _) => SelectProduct();
        products.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                SelectProduct();
        };
        Shown += async (_, _) => await LoadCatalogAsync();
    }

    private async Task LoadCatalogAsync()
    {
        add.Enabled = false;
        try
        {
            var client = ApiClientService.Client;
            var itemsTask = client.GetFromJsonAsync<List<ProductDto>>("products");
            var groupsTask = client.GetFromJsonAsync<List<CategoryDto>>("categories");
            await Task.WhenAll(itemsTask, groupsTask);
            if (IsDisposed)
                return;

            catalog = await itemsTask ?? new();
            var groups = await groupsTask ?? new();
            categories.DisplayMember = nameof(CategoryDto.CategoryName);
            categories.ValueMember = nameof(CategoryDto.CategoryId);
            categories.DataSource = new[] { new CategoryDto { CategoryName = "Tất cả danh mục" } }
                .Concat(groups).ToList();
            ApplyFilter();
            add.Enabled = true;
            search.Focus();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            if (!IsDisposed)
                MessageBox.Show(this, "Không tải được danh sách sản phẩm. Hãy kiểm tra kết nối API.");
        }
    }

    private void ApplyFilter()
    {
        var keyword = search.Text.Trim();
        var categoryId = categories.SelectedValue is int id ? id : 0;
        var compare = System.Globalization.CultureInfo.GetCultureInfo("vi-VN").CompareInfo;
        products.DataSource = catalog.Where(product =>
            (categoryId == 0 || product.CategoryId == categoryId) &&
            (product.Barcode.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
             compare.IndexOf(product.ProductName, keyword,
                 System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0))
            .ToList();
    }

    private void SelectProduct()
    {
        var selected = products.CurrentRow ?? (products.Rows.Count > 0 ? products.Rows[0] : null);
        if (selected?.DataBoundItem is not ProductDto product)
            return;

        if (Quantity > product.StockQuantity)
        {
            MessageBox.Show(this, "Số lượng vượt quá tồn kho của sản phẩm đã chọn.");
            return;
        }

        SelectedBarcode = product.Barcode;
        DialogResult = DialogResult.OK;
    }

    private void AddColumn(string title, string property, float weight, string format = "") =>
        products.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = title, DataPropertyName = property, FillWeight = weight,
            DefaultCellStyle = new DataGridViewCellStyle { Format = format }
        });
}