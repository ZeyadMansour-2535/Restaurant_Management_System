using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;

namespace RestaurantManagementSystem.Forms;

public sealed class TablesForm : Form
{
    private readonly TableService _service = new();
    private readonly DataGridView _grid = new();
    private readonly TextBox _search = new();
    private readonly TextBox _tableNumber = new();
    private List<RestaurantTable> _tables = [];

    public TablesForm()
    {
        Text = "Table Management";
        UiStyle.ConfigureWindow(this, new Size(850, 620), new Size(700, 500));
        BuildLayout();
        Shown += async (_, _) => await LoadTablesAsync();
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 102));
        Controls.Add(root);
        root.Controls.Add(new Label
        {
            Text = "Table Management",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 45, 68)
        }, 0, 0);

        var listPanel = new Panel { Dock = DockStyle.Fill };
        root.Controls.Add(listPanel, 0, 1);
        var filters = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false };
        _search.Width = 280;
        _search.PlaceholderText = "Search table number or status";
        _search.TextChanged += (_, _) => ApplyFilter();
        var refresh = CreateButton("Refresh");
        refresh.Click += async (_, _) => await LoadTablesAsync();
        filters.Controls.AddRange([_search, refresh]);
        ConfigureGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.SelectionChanged += (_, _) => PopulateEditor();
        listPanel.Controls.Add(_grid);
        listPanel.Controls.Add(filters);

        var editor = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 18, 0, 0),
            WrapContents = true,
            AutoScroll = true
        };
        editor.Controls.Add(new Label
        {
            Text = "Table number",
            AutoSize = true,
            Margin = new Padding(0, 9, 8, 0)
        });
        _tableNumber.Width = 100;
        editor.Controls.Add(_tableNumber);
        var add = CreateButton("Add");
        add.Click += async (_, _) => await CreateTableAsync();
        var update = CreateButton("Renumber selected");
        update.Click += async (_, _) => await UpdateTableAsync();
        var delete = CreateButton("Delete selected");
        delete.Click += async (_, _) => await DeleteTableAsync();
        editor.Controls.AddRange([add, update, delete]);
        root.Controls.Add(editor, 0, 2);
    }

    private async Task LoadTablesAsync()
    {
        try
        {
            _tables = (await _service.GetAllAsync()).ToList();
            ApplyFilter();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowUnexpectedError(this, exception, "Loading tables");
        }
    }

    private void ApplyFilter()
    {
        var query = _search.Text.Trim();
        _grid.DataSource = _tables.Where(table =>
            table.TableNumber.ToString().Contains(query, StringComparison.OrdinalIgnoreCase) ||
            table.Status.Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToList();
        if (_grid.Columns["TableId"] is { } tableIdColumn) tableIdColumn.HeaderText = "ID";
        if (_grid.Columns["TableNumber"] is { } tableNumberColumn) tableNumberColumn.HeaderText = "Table";
        UiLanguage.Apply(this);
    }

    private async Task CreateTableAsync()
    {
        if (!int.TryParse(_tableNumber.Text, out var number) || number <= 0)
        {
            MessageBox.Show(this, "Enter a positive table number.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            await _service.CreateAsync(number);
            _tableNumber.Clear();
            await LoadTablesAsync();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, "Adding table");
        }
    }

    private async Task UpdateTableAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not RestaurantTable selected ||
            !int.TryParse(_tableNumber.Text, out var number) || number <= 0)
        {
            MessageBox.Show(this, "Select an available table and enter a positive number.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            await _service.UpdateAsync(selected.TableId, number);
            await LoadTablesAsync();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, "Updating table");
        }
    }

    private async Task DeleteTableAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not RestaurantTable selected)
        {
            MessageBox.Show(this, "Select a table first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (MessageBox.Show(this, $"Delete table {selected.TableNumber}?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            await _service.DeleteAsync(selected.TableId);
            await LoadTablesAsync();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, "Deleting table");
        }
    }

    private void PopulateEditor()
    {
        if (_grid.CurrentRow?.DataBoundItem is RestaurantTable selected)
        {
            _tableNumber.Text = selected.TableNumber.ToString();
        }
    }

    private static Button CreateButton(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Height = 36,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(31, 78, 121),
        ForeColor = Color.White,
        Margin = new Padding(5, 0, 5, 0)
    };

    private static void ConfigureGrid(DataGridView grid)
    {
        UiStyle.ConfigureGrid(grid);
    }
}
