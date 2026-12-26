using System.Drawing;
using System.Net.Http.Json;
using System.Windows.Forms;

namespace MiniSupermarket.WinForms;

public class FormProductManagement : Form
{
    private DataGridView dgvProducts = new();
    private TextBox txtId = new();
    private TextBox txtBarcode = new();
    private TextBox txtName = new();
    private TextBox txtSearch = new();

    private NumericUpDown nudPrice = new();
    private NumericUpDown nudStock = new();
    private NumericUpDown nudCategory = new();

    private List<ProductDto> products = new();

    public FormProductManagement()
    {
        InitializeUI();

        Load += async (s, e) =>
            await LoadProductsAsync();
    }

    private void InitializeUI()
    {
        BackColor = Color.White;

        FlowLayoutPanel top = new()
        {
            Dock = DockStyle.Top,
            Height = 55,
            Padding = new Padding(10)
        };

        txtSearch.Width = 250;
        txtSearch.PlaceholderText = "Nhập tên hoặc mã vạch";

        Button btnSearch = new()
        {
            Text = "Tìm kiếm",
            Width = 100
        };

        Button btnRefresh = new()
        {
            Text = "Làm mới",
            Width = 100
        };

        top.Controls.Add(txtSearch);
        top.Controls.Add(btnSearch);
        top.Controls.Add(btnRefresh);

        dgvProducts.Dock = DockStyle.Fill;
        dgvProducts.ReadOnly = true;
        dgvProducts.AllowUserToAddRows = false;
        dgvProducts.AutoSizeColumnsMode =
            DataGridViewAutoSizeColumnsMode.Fill;
        dgvProducts.SelectionMode =
            DataGridViewSelectionMode.FullRowSelect;

        FlowLayoutPanel right = new()
        {
            Dock = DockStyle.Right,
            Width = 280,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(15)
        };

        txtId.ReadOnly = true;

        nudPrice.Maximum = 1000000000;
        nudPrice.ThousandsSeparator = true;

        nudStock.Maximum = 1000000;
        nudCategory.Minimum = 1;
        nudCategory.Maximum = 100000;

        AddField(right, "Mã sản phẩm", txtId);
        AddField(right, "Mã vạch", txtBarcode);
        AddField(right, "Tên sản phẩm", txtName);
        AddField(right, "Đơn giá", nudPrice);
        AddField(right, "Tồn kho", nudStock);
        AddField(right, "Mã danh mục", nudCategory);

        Button btnAdd = CreateButton("Thêm", Color.SeaGreen);
        Button btnUpdate = CreateButton("Cập nhật", Color.RoyalBlue);
        Button btnDelete = CreateButton("Xóa", Color.Firebrick);
        Button btnClear = CreateButton("Làm trống", Color.Gray);

        right.Controls.Add(btnAdd);
        right.Controls.Add(btnUpdate);
        right.Controls.Add(btnDelete);
        right.Controls.Add(btnClear);

        Controls.Add(dgvProducts);
        right.Visible = SessionManager.HasRole("Admin", "Warehouse");
        Controls.Add(right);
        Controls.Add(top);

        btnSearch.Click += (s, e) =>
        {
            string keyword = txtSearch.Text.Trim();

            dgvProducts.DataSource = products
                .Where(p =>
                    p.ProductName.Contains(
                        keyword,
                        StringComparison.OrdinalIgnoreCase)
                    || p.Barcode.Contains(keyword))
                .ToList();
        };

        btnRefresh.Click += async (s, e) =>
            await LoadProductsAsync();

        btnAdd.Click += async (s, e) =>
            await SaveProductAsync(false);

        btnUpdate.Click += async (s, e) =>
            await SaveProductAsync(true);

        btnDelete.Click += async (s, e) =>
            await DeleteProductAsync();

        btnClear.Click += (s, e) => ClearInputs();

        dgvProducts.CellClick += (s, e) =>
        {
            if (e.RowIndex < 0) return;

            if (dgvProducts.Rows[e.RowIndex].DataBoundItem
                is ProductDto product)
            {
                txtId.Text = product.ProductId.ToString();
                txtBarcode.Text = product.Barcode;
                txtName.Text = product.ProductName;
                nudPrice.Value = product.Price;
                nudStock.Value = product.StockQuantity;
                nudCategory.Value =
                    Math.Max(1, product.CategoryId);
            }
        };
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

        control.Width = 230;
        control.Margin = new Padding(0, 3, 0, 10);

        panel.Controls.Add(control);
    }

    private Button CreateButton(string text, Color color)
    {
        return new Button
        {
            Text = text,
            Width = 230,
            Height = 38,
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
    }

    private async Task LoadProductsAsync()
    {
        try
        {
            products = await ApiClientService.Client
                .GetFromJsonAsync<List<ProductDto>>("products")
                ?? new List<ProductDto>();

            dgvProducts.DataSource = null;
            dgvProducts.DataSource = products;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async Task SaveProductAsync(bool update)
    {
        if (!SessionManager.HasRole("Admin", "Warehouse"))
            return;

        if (string.IsNullOrWhiteSpace(txtName.Text) ||
            string.IsNullOrWhiteSpace(txtBarcode.Text))
        {
            MessageBox.Show("Vui lòng nhập đầy đủ thông tin!");
            return;
        }

        int.TryParse(txtId.Text, out int id);

        if (update && id <= 0)
        {
            MessageBox.Show("Vui lòng chọn sản phẩm!");
            return;
        }

        var product = new ProductDto
        {
            ProductId = id,
            Barcode = txtBarcode.Text.Trim(),
            ProductName = txtName.Text.Trim(),
            Price = nudPrice.Value,
            StockQuantity = (int)nudStock.Value,
            CategoryId = (int)nudCategory.Value
        };

        try
        {
            var response = update
                ? await ApiClientService.Client
                    .PutAsJsonAsync($"products/{id}", product)
                : await ApiClientService.Client
                    .PostAsJsonAsync("products", product);

            if (response.IsSuccessStatusCode)
            {
                MessageBox.Show("Lưu sản phẩm thành công!");
                ClearInputs();
                await LoadProductsAsync();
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

    private async Task DeleteProductAsync()
    {
        if (!SessionManager.HasRole("Admin", "Warehouse"))
            return;

        if (!int.TryParse(txtId.Text, out int id))
            return;

        if (MessageBox.Show(
            "Bạn có muốn xóa sản phẩm?",
            "Xác nhận",
            MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;

        try
        {
            var response = await ApiClientService.Client
                .DeleteAsync($"products/{id}");

            if (response.IsSuccessStatusCode)
            {
                ClearInputs();
                await LoadProductsAsync();
            }
            else
            {
                MessageBox.Show("Xóa thất bại!");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private void ClearInputs()
    {
        txtId.Clear();
        txtBarcode.Clear();
        txtName.Clear();
        nudPrice.Value = 0;
        nudStock.Value = 0;
        nudCategory.Value = 1;
    }
}