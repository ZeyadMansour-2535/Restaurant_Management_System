using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;

namespace RestaurantManagementSystem.Forms;

public sealed class CustomersForm : Form
{
    private readonly CustomerService _service = new();
    private readonly DataGridView _grid = new();
    private readonly TextBox _search = new();
    private readonly TextBox _name = new();
    private readonly TextBox _phone = new();
    private List<Customer> _customers = [];

    public CustomersForm()
    {
        Text = "Customer Management";
        UiStyle.ConfigureWindow(this, new Size(1000, 680), new Size(800, 560));
        BuildLayout();
        Shown += async (_, _) => await LoadCustomersAsync();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            ColumnCount = 1,
            RowCount = 3
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
        Controls.Add(root);
        root.Controls.Add(new Label
        {
            Text = "Customer Management",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 45, 68)
        }, 0, 0);

        var listPanel = new Panel { Dock = DockStyle.Fill };
        root.Controls.Add(listPanel, 0, 1);
        var filters = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false };
        _search.Width = 320;
        _search.PlaceholderText = "Search customer name or phone";
        _search.TextChanged += (_, _) => ApplyFilter();
        var refresh = CreateButton("Refresh");
        refresh.Click += async (_, _) => await LoadCustomersAsync();
        var history = CreateButton("Order history");
        history.Click += async (_, _) => await ShowOrderHistoryAsync();
        filters.Controls.AddRange([_search, refresh, history]);
        ConfigureGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.SelectionChanged += (_, _) => PopulateEditor();
        listPanel.Controls.Add(_grid);
        listPanel.Controls.Add(filters);

        var editor = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(0, 14, 0, 0)
        };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var fields = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        AddEditorField(fields, "Customer name", _name, 300);
        AddEditorField(fields, "Phone (optional)", _phone, 220);
        editor.Controls.Add(fields, 0, 0);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true };
        var add = CreateButton("Add");
        add.Click += async (_, _) => await CreateCustomerAsync();
        var update = CreateButton("Save changes");
        update.Click += async (_, _) => await UpdateCustomerAsync();
        var delete = CreateButton("Delete");
        delete.Click += async (_, _) => await DeleteCustomerAsync();
        actions.Controls.AddRange([add, update, delete]);
        editor.Controls.Add(actions, 0, 1);
        root.Controls.Add(editor, 0, 2);
    }

    private async Task LoadCustomersAsync()
    {
        try
        {
            _customers = (await _service.GetAllAsync()).ToList();
            ApplyFilter();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowUnexpectedError(this, exception, "Loading customers");
        }
    }

    private void ApplyFilter()
    {
        var query = _search.Text.Trim();
        _grid.DataSource = _customers.Where(customer =>
            customer.CustomerName.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
            (customer.Phone?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        if (_grid.Columns["CustomerId"] is { } customerIdColumn) customerIdColumn.HeaderText = "ID";
        if (_grid.Columns["CustomerName"] is { } customerNameColumn) customerNameColumn.HeaderText = "Name";
        UiLanguage.Apply(this);
    }

    private async Task CreateCustomerAsync()
    {
        if (!ValidateEditor())
        {
            return;
        }

        try
        {
            await _service.CreateAsync(_name.Text, _phone.Text);
            await LoadCustomersAsync();
            ClearEditor();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, "Adding customer");
        }
    }

    private async Task UpdateCustomerAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not Customer selected || !ValidateEditor())
        {
            if (_grid.CurrentRow?.DataBoundItem is not Customer)
            {
                MessageBox.Show(this, "Select a customer first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            return;
        }

        try
        {
            await _service.UpdateAsync(selected.CustomerId, _name.Text, _phone.Text);
            await LoadCustomersAsync();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, "Updating customer");
        }
    }

    private async Task DeleteCustomerAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not Customer selected)
        {
            MessageBox.Show(this, "Select a customer first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (MessageBox.Show(this, $"Delete customer '{selected.CustomerName}'?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            await _service.DeleteAsync(selected.CustomerId);
            await LoadCustomersAsync();
            ClearEditor();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, "Deleting customer");
        }
    }

    private async Task ShowOrderHistoryAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not Customer selected)
        {
            MessageBox.Show(this, "Select a customer first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var history = await _service.GetOrderHistoryAsync(selected.CustomerId);
            using var dialog = new OrderHistoryForm(selected.CustomerName, history);
            dialog.ShowDialog(this);
        }
        catch (Exception exception)
        {
            UiFeedback.ShowUnexpectedError(this, exception, "Loading customer order history");
        }
    }

    private bool ValidateEditor()
    {
        if (string.IsNullOrWhiteSpace(_name.Text) || !ValidationHelper.IsValidPhone(_phone.Text))
        {
            MessageBox.Show(this, "Enter a customer name and a valid phone number.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        return true;
    }

    private void PopulateEditor()
    {
        if (_grid.CurrentRow?.DataBoundItem is not Customer selected)
        {
            return;
        }

        _name.Text = selected.CustomerName;
        _phone.Text = selected.Phone ?? "";
    }

    private void ClearEditor()
    {
        _grid.ClearSelection();
        _name.Clear();
        _phone.Clear();
        _name.Focus();
    }

    private static void AddEditorField(FlowLayoutPanel panel, string caption, Control input, int width)
    {
        var field = new TableLayoutPanel
        {
            Width = width,
            Height = 52,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, 10, 0)
        };
        field.RowStyles.Add(new RowStyle(SizeType.Absolute, 21));
        field.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        field.Controls.Add(new Label
        {
            Text = caption,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        }, 0, 0);
        input.Dock = DockStyle.Fill;
        field.Controls.Add(input, 0, 1);
        panel.Controls.Add(field);
    }

    private static Button CreateButton(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Height = 36,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(31, 78, 121),
        ForeColor = Color.White,
        Margin = new Padding(4)
    };

    private static void ConfigureGrid(DataGridView grid)
    {
        UiStyle.ConfigureGrid(grid);
    }
}

public sealed class OrderHistoryForm : Form
{
    public OrderHistoryForm(string customerName, IReadOnlyList<OrderListItem> orders)
    {
        Text = $"{customerName} - Order History";
        UiStyle.ConfigureWindow(this, new Size(900, 520), new Size(680, 420));
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            DataSource = orders.ToList()
        };
        UiStyle.ConfigureGrid(grid);
        Controls.Add(grid);
        UiLanguage.Apply(this);
    }
}
