namespace MiniSupermarket.WinForms;

internal sealed class FormMain : Form
{
    public FormMain()
    {
        Text = $"Daily Fresh – Thu ngân và quản lý kho – {SessionManager.CurrentRole}";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(460, 120);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20) };
        var categories = new Button { Text = "Quản lý nhóm hàng", AutoSize = true };
        var customers = new Button { Text = "Quản lý khách hàng", AutoSize = true };
        var logout = new Button { Text = "Đăng xuất", AutoSize = true };

        categories.Click += (_, _) =>
        {
            using var form = new FormCategoryManagement();
            form.ShowDialog(this);
        };
        customers.Click += (_, _) =>
        {
            using var form = new FormCustomerManagement();
            form.ShowDialog(this);
        };
        logout.Click += (_, _) => DialogResult = DialogResult.Retry;

        buttons.Controls.AddRange(new Control[] { categories, customers, logout });
        Controls.Add(buttons);
    }
}
