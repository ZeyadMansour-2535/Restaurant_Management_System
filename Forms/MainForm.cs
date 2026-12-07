using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;
using RestaurantManagementSystem.Helpers;

namespace RestaurantManagementSystem.Forms;

public sealed class MainForm : Form
{
    private readonly User _user;
    private readonly DashboardService _dashboardService = new();
    private readonly FlowLayoutPanel _cards = new();
    private readonly DataGridView _recentOrders = new();
    private readonly Label _date = new();
    private readonly Button _refresh = new();

    public MainForm(User user)
    {
        _user = user;
        Text = "Restaurant Management System";
        UiStyle.ConfigureWindow(this, new Size(1440, 900), new Size(920, 620), maximize: true);
        BuildLayout();
        UiLanguage.Apply(this);
        Shown += async (_, _) => await RefreshDashboardAsync();
    }

    private void BuildLayout()
    {
        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 210,
            BackColor = Color.FromArgb(21, 37, 64),
            Padding = new Padding(18, 22, 18, 18)
        };
        var brand = new Label
        {
            Text = "RESTAURANT\nMANAGEMENT",
            Dock = DockStyle.Top,
            Height = 76,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
        var navigation = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };
        navigation.SizeChanged += (_, _) =>
        {
            foreach (Control control in navigation.Controls)
            {
                if (control is Button button)
                {
                    button.Width = Math.Max(120, navigation.ClientSize.Width -
                        SystemInformation.VerticalScrollBarWidth - button.Margin.Horizontal);
                }
            }
        };
        navigation.Controls.Add(CreateNavButton("Dashboard", true));
        var orders = CreateNavButton("Orders", false);
        orders.Click += (_, _) => OpenPage(() => new OrdersForm());
        navigation.Controls.Add(orders);
        if (_user.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            var menu = CreateNavButton("Menu items", false);
            menu.Click += (_, _) => OpenPage(() => new MenuForm());
            navigation.Controls.Add(menu);
            var tables = CreateNavButton("Tables", false);
            tables.Click += (_, _) => OpenPage(() => new TablesForm());
            navigation.Controls.Add(tables);
            var customers = CreateNavButton("Customers", false);
            customers.Click += (_, _) => OpenPage(() => new CustomersForm());
            navigation.Controls.Add(customers);
        }
        var logout = CreateNavButton("Log out", false);
        logout.Dock = DockStyle.Bottom;
        logout.Click += (_, _) => Close();
        sidebar.Controls.Add(navigation);
        sidebar.Controls.Add(brand);
        sidebar.Controls.Add(logout);

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28, 22, 28, 26)
        };
        Controls.Add(body);
        Controls.Add(sidebar);

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 112
        };
        var headingPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 260
        };
        var heading = new Label
        {
            Text = "Dashboard",
            AutoSize = true,
            Location = new Point(0, 3),
            Font = new Font("Segoe UI Semibold", 21F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 45, 68)
        };
        _date.AutoSize = true;
        _date.Location = new Point(2, 45);
        _date.ForeColor = Color.FromArgb(98, 110, 128);
        _date.Text = UiLanguage.FormatCurrentDate(DateTime.Now);
        headingPanel.Controls.Add(heading);
        headingPanel.Controls.Add(_date);

        var identity = new Label
        {
            Text = $"{_user.Username}  ·  {_user.Role}",
            AutoSize = true,
            ForeColor = Color.FromArgb(76, 91, 112),
            MaximumSize = new Size(150, 34),
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(6, 8, 6, 0)
        };
        _refresh.Text = "Refresh";
        _refresh.Size = new Size(94, 36);
        _refresh.FlatStyle = FlatStyle.Flat;
        _refresh.BackColor = Color.FromArgb(31, 78, 121);
        _refresh.ForeColor = Color.White;
        _refresh.Click += async (_, _) => await RefreshDashboardAsync();
        var language = new Button
        {
            Text = "العربية",
            Size = new Size(86, 36),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(31, 78, 121)
        };
        language.Click += async (_, _) =>
        {
            UiLanguage.Toggle();
            UiLanguage.Apply(this);
            language.Text = UiLanguage.IsArabic ? "English" : "العربية";
            await RefreshDashboardAsync();
        };
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 440,
            Height = 94,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = true,
            Padding = new Padding(0, 8, 0, 0)
        };
        actions.Controls.Add(identity);
        actions.Controls.Add(language);
        actions.Controls.Add(_refresh);
        header.Controls.Add(actions);
        header.Controls.Add(headingPanel);
        header.Resize += (_, _) => actions.Width = Math.Max(240, header.ClientSize.Width - headingPanel.Width);
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(0, 8, 0, 0)
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 138));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _cards.Dock = DockStyle.Fill;
        _cards.WrapContents = false;
        _cards.AutoScroll = true;
        _cards.Padding = new Padding(0, 8, 0, 8);
        content.Controls.Add(_cards, 0, 0);

        var recentHeading = new Label
        {
            Text = "Recent orders",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 45, 68)
        };
        content.Controls.Add(recentHeading, 0, 1);
        ConfigureGrid(_recentOrders);
        content.Controls.Add(_recentOrders, 0, 2);
        body.Controls.Add(content);
        body.Controls.Add(header);
    }

    private void OpenPage(Func<Form> createForm)
    {
        using var form = createForm();
        UiLanguage.Apply(form);
        form.ShowDialog(this);
        _ = RefreshDashboardAsync();
    }

    private async Task RefreshDashboardAsync()
    {
        _refresh.Enabled = false;
        try
        {
            var stats = await _dashboardService.GetStatsAsync();
            var recent = await _dashboardService.GetRecentOrdersAsync();
            _cards.Controls.Clear();
            _cards.Controls.Add(CreateStatCard("Orders today", stats.OrdersToday.ToString()));
            _cards.Controls.Add(CreateStatCard("Sales today", stats.SalesToday.ToString("C")));
            _cards.Controls.Add(CreateStatCard("Pending orders", stats.PendingOrders.ToString()));
            _cards.Controls.Add(CreateStatCard("Available tables", stats.AvailableTables.ToString()));
            _cards.Controls.Add(CreateStatCard("Occupied tables", stats.OccupiedTables.ToString()));
            _recentOrders.DataSource = recent.ToList();
            SetHeader(_recentOrders, "OrderId", "Order");
            SetHeader(_recentOrders, "CustomerName", "Customer");
            SetHeader(_recentOrders, "TableNumber", "Table");
            SetHeader(_recentOrders, "OrderType", "Type");
            SetHeader(_recentOrders, "OrderDate", "Date");
            SetHeader(_recentOrders, "Total", "Total");
            SetHeader(_recentOrders, "Status", "Status");
            if (_recentOrders.Columns["CustomerId"] is { } customerIdColumn) customerIdColumn.Visible = false;
            if (_recentOrders.Columns["TableId"] is { } tableIdColumn) tableIdColumn.Visible = false;
            _date.Text = UiLanguage.FormatCurrentDate(DateTime.Now);
            UiLanguage.Apply(this);
        }
        catch (Exception exception)
        {
            UiFeedback.ShowUnexpectedError(this, exception, "Dashboard refresh");
        }
        finally
        {
            _refresh.Enabled = true;
        }
    }

    private static Button CreateNavButton(string text, bool selected)
    {
        return new Button
        {
            Text = text,
            Width = 160,
            Height = 44,
            TextAlign = ContentAlignment.MiddleLeft,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            BackColor = selected ? Color.FromArgb(43, 69, 105) : Color.FromArgb(21, 37, 64),
            ForeColor = Color.White,
            Margin = new Padding(0, 2, 0, 7),
            Padding = new Padding(12, 0, 0, 0),
            Cursor = Cursors.Hand
        };
    }

    private static Control CreateStatCard(string title, string value)
    {
        var panel = new TableLayoutPanel
        {
            Width = 196,
            Height = 112,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 14, 0),
            Padding = new Padding(16, 13, 12, 10),
            ColumnCount = 1,
            RowCount = 2
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 30,
            ForeColor = Color.FromArgb(98, 110, 128),
            Font = new Font("Segoe UI", 9.5F)
        }, 0, 0);
        panel.Controls.Add(new Label
        {
            Text = value,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(31, 78, 121),
            Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold)
        }, 0, 1);
        return panel;
    }

    private static void ConfigureGrid(DataGridView grid)
    {
        UiStyle.ConfigureGrid(grid);
    }

    private static void SetHeader(DataGridView grid, string columnName, string title)
    {
        if (grid.Columns[columnName] is { } column)
        {
            column.HeaderText = title;
        }
    }
}
