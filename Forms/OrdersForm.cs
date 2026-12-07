using System.ComponentModel;
using System.Globalization;
using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;
using MenuItem = RestaurantManagementSystem.Models.MenuItem;

namespace RestaurantManagementSystem.Forms;

public sealed class OrdersForm : Form
{
    private readonly OrderService _orders = new();
    private readonly MenuService _menu = new();
    private readonly TableService _tables = new();
    private readonly CustomerService _customers = new();
    private readonly DataGridView _menuGrid = new();
    private readonly DataGridView _cartGrid = new();
    private readonly DataGridView _ordersGrid = new();
    private readonly ComboBox _type = new();
    private readonly ComboBox _customer = new();
    private readonly ComboBox _table = new();
    private readonly ComboBox _category = new();
    private readonly TextBox _search = new();
    private readonly Label _total = new();
    private readonly Button _save = new();
    private List<MenuItem> _menuItems = [];
    private BindingList<CartLine> _cart = [];
    private List<OrderListItem> _orderItems = [];
    private int? _editingOrderId;

    public OrdersForm()
    {
        Text = "Orders and Billing";
        UiStyle.ConfigureWindow(this, new Size(1240, 850), new Size(860, 600), maximize: true);
        BuildLayout();
        Shown += async (_, _) => await LoadAllAsync();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 1,
            RowCount = 3
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 66));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 34));
        Controls.Add(root);
        root.Controls.Add(new Label
        {
            Text = "Orders and Billing",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI Semibold", 19F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 45, 68)
        }, 0, 0);

        var workArea = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        workArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        workArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        root.Controls.Add(workArea, 0, 1);
        BuildMenuPanel(workArea);
        BuildCartPanel(workArea);

        var ordersPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 12, 0, 0) };
        root.Controls.Add(ordersPanel, 0, 2);
        var orderActions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 78, WrapContents = true, AutoScroll = true };
        var refresh = CreateButton("Refresh orders");
        refresh.Click += async (_, _) => await LoadOrdersAsync();
        var edit = CreateButton("Edit pending");
        edit.Click += async (_, _) => await EditSelectedOrderAsync();
        var complete = CreateButton("Complete");
        complete.Click += async (_, _) => await ChangeOrderStatusAsync(completeOrder: true);
        var cancel = CreateButton("Cancel");
        cancel.Click += async (_, _) => await ChangeOrderStatusAsync(completeOrder: false);
        var details = CreateButton("View receipt");
        details.Click += async (_, _) => await ShowReceiptAsync();
        orderActions.Controls.AddRange([refresh, edit, complete, cancel, details]);
        ConfigureGrid(_ordersGrid);
        _ordersGrid.Dock = DockStyle.Fill;
        ordersPanel.Controls.Add(_ordersGrid);
        ordersPanel.Controls.Add(orderActions);
    }

    private void BuildMenuPanel(TableLayoutPanel parent)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(0, 0, 10, 0)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        parent.Controls.Add(panel, 0, 0);

        var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        _search.Width = 210;
        _search.PlaceholderText = "Search menu";
        _search.TextChanged += (_, _) => ApplyMenuFilter();
        _category.Width = 150;
        _category.DropDownStyle = ComboBoxStyle.DropDownList;
        _category.SelectedIndexChanged += (_, _) => ApplyMenuFilter();
        filters.Controls.AddRange([_search, _category]);
        panel.Controls.Add(filters, 0, 0);
        ConfigureGrid(_menuGrid);
        _menuGrid.Dock = DockStyle.Fill;
        _menuGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        panel.Controls.Add(_menuGrid, 0, 1);
    }

    private void BuildCartPanel(TableLayoutPanel parent)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(10, 0, 0, 0)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        parent.Controls.Add(panel, 1, 0);

        var selectors = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2 };
        selectors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        selectors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        selectors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        selectors.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        selectors.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        AddSelector(selectors, "Order type", _type, 0);
        AddSelector(selectors, "Customer", _customer, 1);
        AddSelector(selectors, "Table", _table, 2);
        _type.DropDownStyle = ComboBoxStyle.DropDownList;
        _type.FormattingEnabled = true;
        _type.Items.AddRange(["Dine-In", "Takeaway"]);
        _type.Format += (_, e) =>
        {
            if (e.ListItem is string value)
            {
                e.Value = UiLanguage.FormatGridValue(value);
            }
        };
        _type.SelectedIndex = 0;
        _type.SelectedIndexChanged += (_, _) => UpdateTableSelection();
        panel.Controls.Add(selectors, 0, 0);

        var add = CreateButton("Add selected menu item");
        add.Dock = DockStyle.Fill;
        add.Click += (_, _) => AddSelectedMenuItem();
        panel.Controls.Add(add, 0, 1);
        ConfigureGrid(_cartGrid);
        _cartGrid.Dock = DockStyle.Fill;
        _cartGrid.ReadOnly = false;
        _cartGrid.DataError += (_, e) =>
        {
            e.ThrowException = false;
            MessageBox.Show(this, "Quantity must be a positive whole number.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
        _cartGrid.CellEndEdit += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == 2)
            {
                RecalculateCart();
            }
        };
        panel.Controls.Add(_cartGrid, 0, 2);

        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        _total.Text = "Total: 0.00";
        _total.Dock = DockStyle.Fill;
        _total.TextAlign = ContentAlignment.MiddleLeft;
        _total.Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold);
        var remove = CreateButton("Remove item");
        remove.Click += (_, _) => RemoveSelectedCartLine();
        _save.Text = "Save order";
        _save.Dock = DockStyle.Fill;
        _save.FlatStyle = FlatStyle.Flat;
        _save.BackColor = Color.FromArgb(31, 78, 121);
        _save.ForeColor = Color.White;
        _save.Click += async (_, _) => await SaveOrderAsync();
        footer.Controls.Add(_total, 0, 0);
        footer.Controls.Add(remove, 1, 0);
        footer.Controls.Add(_save, 2, 0);
        panel.Controls.Add(footer, 0, 3);
    }

    private async Task LoadAllAsync()
    {
        try
        {
            _menuItems = (await _menu.GetAllAsync()).ToList();
            _category.Items.Clear();
            _category.Items.Add("All categories");
            _category.Items.AddRange(_menuItems.Select(item => item.Category)
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(value => value).Cast<object>().ToArray());
            _category.SelectedIndex = 0;

            var customers = await _customers.GetAllAsync();
            _customer.DataSource = new[] { new SelectionOption(null, "Walk-in customer") }
                .Concat(customers.Select(customer => new SelectionOption(customer.CustomerId, customer.CustomerName)))
                .ToList();
            _customer.DisplayMember = nameof(SelectionOption.Label);
            _customer.ValueMember = nameof(SelectionOption.Id);
            await LoadTablesAsync();
            ApplyMenuFilter();
            await LoadOrdersAsync();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowUnexpectedError(this, exception, "Loading order data");
        }
    }

    private async Task LoadTablesAsync()
    {
        var tables = await _tables.GetAvailableAsync();
        _table.DataSource = tables.Select(table => new SelectionOption(table.TableId, $"Table {table.TableNumber}")).ToList();
        _table.DisplayMember = nameof(SelectionOption.Label);
        _table.ValueMember = nameof(SelectionOption.Id);
        UpdateTableSelection();
    }

    private async Task EditSelectedOrderAsync()
    {
        if (_ordersGrid.CurrentRow?.DataBoundItem is not OrderListItem selected)
        {
            MessageBox.Show(this, "Select an order first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!selected.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "Only pending orders can be edited.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var lines = await _orders.GetDetailsAsync(selected.OrderId);
            var allTables = await _tables.GetAllAsync();
            _table.DataSource = allTables
                .Select(table => new SelectionOption(table.TableId, $"Table {table.TableNumber} ({table.Status})"))
                .ToList();
            _table.DisplayMember = nameof(SelectionOption.Label);
            _table.ValueMember = nameof(SelectionOption.Id);
            _type.SelectedItem = selected.OrderType;
            _customer.SelectedItem = _customer.Items.Cast<SelectionOption>()
                .FirstOrDefault(option => option.Id == selected.CustomerId);
            _table.SelectedItem = _table.Items.Cast<SelectionOption>()
                .FirstOrDefault(option => option.Id == selected.TableId);
            _cart = new BindingList<CartLine>(lines
                .Select(line => new CartLine(line.ItemId, line.ItemName, line.Quantity, line.UnitPrice))
                .ToList());
            _cartGrid.DataSource = _cart;
            ConfigureCartColumns();
            _editingOrderId = selected.OrderId;
            _save.Text = $"Save changes #{selected.OrderId}";
            UpdateTotal();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowUnexpectedError(this, exception, "Preparing order edit");
        }
    }

    private async Task LoadOrdersAsync()
    {
        try
        {
            _orderItems = (await _orders.GetAllAsync()).ToList();
            _ordersGrid.DataSource = _orderItems;
            SetHeader(_ordersGrid, "OrderId", "Order");
            SetHeader(_ordersGrid, "CustomerName", "Customer");
            SetHeader(_ordersGrid, "TableNumber", "Table");
            SetHeader(_ordersGrid, "OrderType", "Type");
            SetHeader(_ordersGrid, "OrderDate", "Date");
            SetHeader(_ordersGrid, "Total", "Total");
            SetHeader(_ordersGrid, "Status", "Status");
            if (_ordersGrid.Columns["CustomerId"] is { } customerIdColumn) customerIdColumn.Visible = false;
            if (_ordersGrid.Columns["TableId"] is { } tableIdColumn) tableIdColumn.Visible = false;
            UiLanguage.Apply(this);
        }
        catch (Exception exception)
        {
            UiFeedback.ShowUnexpectedError(this, exception, "Loading orders");
        }
    }

    private void ApplyMenuFilter()
    {
        var query = _search.Text.Trim();
        var category = _category.SelectedIndex <= 0 ? null : _category.SelectedItem?.ToString();
        _menuGrid.DataSource = _menuItems
            .Where(item => item.IsAvailable)
            .Where(item => item.ItemName.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .Where(item => category is null || item.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .ToList();
        SetHeader(_menuGrid, "ItemId", "ID");
        SetHeader(_menuGrid, "ItemName", "Item");
        UiLanguage.Apply(this);
    }

    private void AddSelectedMenuItem()
    {
        if (_menuGrid.CurrentRow?.DataBoundItem is not MenuItem selected)
        {
            MessageBox.Show(this, "Select an available menu item first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var existing = _cart.FirstOrDefault(line => line.ItemId == selected.ItemId);
        if (existing is not null)
        {
            existing.Quantity++;
            existing.LineTotal = existing.Quantity * existing.UnitPrice;
        }
        else
        {
            _cart.Add(new CartLine(selected.ItemId, selected.ItemName, 1, selected.Price));
        }

        _cartGrid.DataSource = null;
        _cartGrid.DataSource = _cart;
        ConfigureCartColumns();
        UpdateTotal();
    }

    private async Task SaveOrderAsync()
    {
        if (_cart.Count == 0)
        {
            MessageBox.Show(this, "Add at least one menu item to the order.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_cart.Any(line => line.Quantity <= 0))
        {
            MessageBox.Show(this, "All quantities must be positive.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var orderType = _type.SelectedItem?.ToString() ?? "";
        var customerId = (_customer.SelectedItem as SelectionOption)?.Id;
        var tableId = orderType == "Dine-In" ? (_table.SelectedItem as SelectionOption)?.Id : null;
        if (orderType == "Dine-In" && !tableId.HasValue)
        {
            MessageBox.Show(this, "Select an available table for a Dine-In order.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _save.Enabled = false;
        try
        {
            var draft = new OrderDraft(orderType, customerId, tableId,
                _cart.Select(line => new OrderLineDraft(line.ItemId, line.Quantity)).ToArray());
            int orderId;
            if (_editingOrderId.HasValue)
            {
                orderId = _editingOrderId.Value;
                await _orders.UpdatePendingAsync(orderId, draft);
            }
            else
            {
                orderId = await _orders.CreateAsync(draft);
            }

            _cart.Clear();
            _cartGrid.DataSource = null;
            _editingOrderId = null;
            _save.Text = "Save order";
            _type.SelectedIndex = 0;
            _customer.SelectedIndex = 0;
            UpdateTotal();
            await LoadTablesAsync();
            await LoadOrdersAsync();
            MessageBox.Show(this, $"Order #{orderId} saved successfully.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, "Saving order");
        }
        finally
        {
            _save.Enabled = true;
        }
    }

    private async Task ChangeOrderStatusAsync(bool completeOrder)
    {
        if (_ordersGrid.CurrentRow?.DataBoundItem is not OrderListItem selected)
        {
            MessageBox.Show(this, "Select an order first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            if (completeOrder)
            {
                await _orders.CompleteAsync(selected.OrderId);
            }
            else
            {
                if (MessageBox.Show(this, $"Cancel order #{selected.OrderId}?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }

                await _orders.CancelAsync(selected.OrderId);
            }

            await LoadTablesAsync();
            await LoadOrdersAsync();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, completeOrder ? "Completing order" : "Cancelling order");
        }
    }

    private async Task ShowReceiptAsync()
    {
        if (_ordersGrid.CurrentRow?.DataBoundItem is not OrderListItem selected)
        {
            MessageBox.Show(this, "Select an order first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var lines = await _orders.GetDetailsAsync(selected.OrderId);
            using var receipt = new ReceiptForm(selected, lines);
            receipt.ShowDialog(this);
        }
        catch (Exception exception)
        {
            UiFeedback.ShowUnexpectedError(this, exception, "Loading order receipt");
        }
    }

    private void RecalculateCart()
    {
        foreach (var line in _cart)
        {
            if (line.Quantity < 1)
            {
                line.Quantity = 1;
            }

            line.LineTotal = line.Quantity * line.UnitPrice;
        }

        _cartGrid.Refresh();
        UpdateTotal();
    }

    private void RemoveSelectedCartLine()
    {
        if (_cartGrid.CurrentRow?.DataBoundItem is not CartLine line)
        {
            return;
        }

        _cart.Remove(line);
        _cartGrid.DataSource = null;
        _cartGrid.DataSource = _cart;
        ConfigureCartColumns();
        UpdateTotal();
    }

    private void UpdateTotal()
    {
        _total.Text = $"Total: {_cart.Sum(line => line.LineTotal).ToString("C", CultureInfo.CurrentCulture)}";
    }

    private void UpdateTableSelection()
    {
        var dineIn = _type.SelectedItem?.ToString() == "Dine-In";
        _table.Enabled = dineIn;
        if (!dineIn)
        {
            _table.SelectedIndex = -1;
        }
    }

    private void ConfigureCartColumns()
    {
        SetHeader(_cartGrid, "ItemId", "ID");
        SetHeader(_cartGrid, "ItemName", "Item");
        SetHeader(_cartGrid, "UnitPrice", "Unit price");
        SetHeader(_cartGrid, "LineTotal", "Line total");
        if (_cartGrid.Columns["ItemId"] is { } itemIdColumn) itemIdColumn.Visible = false;
        if (_cartGrid.Columns["ItemName"] is { } itemNameColumn) itemNameColumn.ReadOnly = true;
        if (_cartGrid.Columns["UnitPrice"] is { } unitPriceColumn) unitPriceColumn.ReadOnly = true;
        if (_cartGrid.Columns["LineTotal"] is { } lineTotalColumn) lineTotalColumn.ReadOnly = true;
        SetHeader(_cartGrid, "Quantity", "Qty");
        if (_cartGrid.Columns["Quantity"] is { } quantityColumn) quantityColumn.ReadOnly = false;
        UiLanguage.Apply(this);
    }

    private static void AddSelector(TableLayoutPanel panel, string title, ComboBox combo, int column)
    {
        panel.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, column, 0);
        combo.Dock = DockStyle.Fill;
        panel.Controls.Add(combo, column, 1);
    }

    private static void SetHeader(DataGridView grid, string columnName, string title)
    {
        if (grid.Columns[columnName] is { } column)
        {
            column.HeaderText = title;
        }
    }

    private static Button CreateButton(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Height = 34,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(31, 78, 121),
        ForeColor = Color.White,
        Margin = new Padding(4)
    };

    private static void ConfigureGrid(DataGridView grid)
    {
        UiStyle.ConfigureGrid(grid);
    }

    private sealed record SelectionOption(int? Id, string Label);

    private sealed class CartLine(int itemId, string itemName, int quantity, decimal unitPrice)
    {
        public int ItemId { get; } = itemId;
        public string ItemName { get; } = itemName;
        public int Quantity { get; set; } = quantity;
        public decimal UnitPrice { get; } = unitPrice;
        public decimal LineTotal { get; set; } = quantity * unitPrice;
    }
}

public sealed class ReceiptForm : Form
{
    private readonly OrderListItem _order;
    private readonly IReadOnlyList<ReceiptLine> _lines;
    private readonly System.Drawing.Printing.PrintDocument _printDocument = new();

    public ReceiptForm(OrderListItem order, IReadOnlyList<ReceiptLine> lines)
    {
        _order = order;
        _lines = lines;
        Text = $"Receipt - Order #{order.OrderId}";
        UiStyle.ConfigureWindow(this, new Size(560, 650), new Size(440, 450));
        _printDocument.PrintPage += PrintReceiptPage;

        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24), AutoScroll = true };
        var content = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 11F),
            Text = BuildReceiptText()
        };
        var print = new Button
        {
            Text = "Print receipt",
            Dock = DockStyle.Bottom,
            Height = 42,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(31, 78, 121),
            ForeColor = Color.White
        };
        print.Click += (_, _) =>
        {
            using var preview = new PrintPreviewDialog { Document = _printDocument, Width = 900, Height = 700 };
            preview.ShowDialog(this);
        };
        panel.Controls.Add(content);
        panel.Controls.Add(print);
        Controls.Add(panel);
        UiLanguage.Apply(this);
    }

    private string BuildReceiptText()
    {
        var lines = new List<string>
        {
            "            RESTAURANT RECEIPT",
            $"Order: #{_order.OrderId}",
            $"Date:  {_order.OrderDate:g}",
            $"Type:  {_order.OrderType}",
            $"Customer: {_order.CustomerName ?? "Walk-in"}",
            $"Table: {_order.TableNumber?.ToString() ?? "-"}",
            $"Status: {_order.Status}",
            new string('-', 42),
            "Item                  Qty   Price    Total"
        };
        lines.AddRange(_lines.Select(line =>
            $"{TrimForReceipt(line.ItemName),-20} {line.Quantity,3} {line.UnitPrice,7:0.00} {line.LineTotal,8:0.00}"));
        lines.Add(new string('-', 42));
        lines.Add($"GRAND TOTAL: {_order.Total:C}");
        return string.Join(Environment.NewLine, lines);
    }

    private void PrintReceiptPage(object? sender, System.Drawing.Printing.PrintPageEventArgs e)
    {
        e.Graphics?.DrawString(BuildReceiptText(), new Font("Consolas", 10F), Brushes.Black, e.MarginBounds);
        e.HasMorePages = false;
    }

    private static string TrimForReceipt(string value) => value.Length > 20 ? value[..20] : value;
}
