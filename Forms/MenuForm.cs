using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;
using MenuItem = RestaurantManagementSystem.Models.MenuItem;

namespace RestaurantManagementSystem.Forms;

public sealed class MenuForm : Form
{
    private readonly MenuService _service = new();
    private readonly DataGridView _grid = new();
    private readonly TextBox _search = new();
    private readonly ComboBox _categoryFilter = new();
    private readonly TextBox _name = new();
    private readonly TextBox _category = new();
    private readonly TextBox _price = new();
    private readonly CheckBox _available = new();
    private List<MenuItem> _items = [];

    public MenuForm()
    {
        Text = "Menu Management";
        UiStyle.ConfigureWindow(this, new Size(1080, 720), new Size(850, 580));
        BuildLayout();
        Shown += async (_, _) => await LoadItemsAsync();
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 138));
        Controls.Add(root);

        var title = new Label
        {
            Text = "Menu Management",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 45, 68)
        };
        root.Controls.Add(title, 0, 0);

        var listPanel = new Panel { Dock = DockStyle.Fill };
        root.Controls.Add(listPanel, 0, 1);
        var filters = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            WrapContents = false
        };
        _search.Width = 270;
        _search.PlaceholderText = "Search item name";
        _search.TextChanged += (_, _) => ApplyFilter();
        _categoryFilter.Width = 180;
        _categoryFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        _categoryFilter.SelectedIndexChanged += (_, _) => ApplyFilter();
        var refresh = CreateButton("Refresh");
        refresh.Click += async (_, _) => await LoadItemsAsync();
        filters.Controls.AddRange([_search, _categoryFilter, refresh]);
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
            Padding = new Padding(0, 12, 0, 0)
        };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var fields = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            AutoScroll = true
        };
        AddEditorField(fields, "Item name", _name, 250);
        AddEditorField(fields, "Category", _category, 180);
        AddEditorField(fields, "Price", _price, 110);
        _available.Text = "Available";
        _available.Checked = true;
        _available.AutoSize = true;
        _available.Margin = new Padding(14, 24, 6, 0);
        fields.Controls.Add(_available);
        editor.Controls.Add(fields, 0, 0);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false
        };
        var create = CreateButton("Add item");
        create.Click += async (_, _) => await CreateItemAsync();
        var update = CreateButton("Save changes");
        update.Click += async (_, _) => await UpdateItemAsync();
        var delete = CreateButton("Remove selected");
        delete.Click += async (_, _) => await DeleteItemAsync();
        var clear = CreateButton("Clear");
        clear.Click += (_, _) => ClearEditor();
        actions.Controls.AddRange([create, update, delete, clear]);
        editor.Controls.Add(actions, 0, 1);
        root.Controls.Add(editor, 0, 2);
    }

    private async Task LoadItemsAsync()
    {
        try
        {
            _items = (await _service.GetAllAsync()).ToList();
            var selectedCategory = _categoryFilter.SelectedItem?.ToString();
            _categoryFilter.Items.Clear();
            _categoryFilter.Items.Add("All categories");
            foreach (var category in _items.Select(item => item.Category).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(value => value))
            {
                _categoryFilter.Items.Add(category);
            }

            var index = selectedCategory is null ? 0 : _categoryFilter.Items.IndexOf(selectedCategory);
            _categoryFilter.SelectedIndex = index < 0 ? 0 : index;
            ApplyFilter();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowUnexpectedError(this, exception, "Loading menu items");
        }
    }

    private void ApplyFilter()
    {
        if (_grid.IsDisposed)
        {
            return;
        }

        var query = _search.Text.Trim();
        var category = _categoryFilter.SelectedIndex <= 0 ? null : _categoryFilter.SelectedItem?.ToString();
        _grid.DataSource = _items
            .Where(item => item.ItemName.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .Where(item => category is null || item.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (_grid.Columns["ItemId"] is { } itemIdColumn)
        {
            itemIdColumn.HeaderText = "ID";
        }
        if (_grid.Columns["ItemName"] is { } itemNameColumn) itemNameColumn.HeaderText = "Item";
        if (_grid.Columns["IsAvailable"] is { } availableColumn) availableColumn.HeaderText = "Available";
        UiLanguage.Apply(this);
    }

    private async Task CreateItemAsync()
    {
        if (!TryReadEditor(out var name, out var category, out var price))
        {
            return;
        }

        try
        {
            await _service.CreateAsync(name, category, price, _available.Checked);
            await LoadItemsAsync();
            ClearEditor();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, "Adding menu item");
        }
    }

    private async Task UpdateItemAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not MenuItem selected)
        {
            MessageBox.Show(this, "Select a menu item first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!TryReadEditor(out var name, out var category, out var price))
        {
            return;
        }

        try
        {
            await _service.UpdateAsync(selected.ItemId, name, category, price, _available.Checked);
            await LoadItemsAsync();
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, "Updating menu item");
        }
    }

    private async Task DeleteItemAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not MenuItem selected)
        {
            MessageBox.Show(this, "Select a menu item first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (MessageBox.Show(
            this,
            $"Remove '{selected.ItemName}' from the menu? Existing order history will be kept.",
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            var deleted = await _service.DeleteAsync(selected.ItemId);
            await LoadItemsAsync();
            ClearEditor();
            MessageBox.Show(
                this,
                deleted
                    ? "The item was deleted."
                    : "The item was removed from new orders. Its existing order history was kept.",
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, "Deleting menu item");
        }
    }

    private bool TryReadEditor(out string name, out string category, out decimal price)
    {
        name = _name.Text.Trim();
        category = _category.Text.Trim();
        price = 0;
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(category) ||
            !ValidationHelper.TryParsePrice(_price.Text, out price))
        {
            MessageBox.Show(this, "Enter an item name, category, and a price greater than zero.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        return true;
    }

    private void PopulateEditor()
    {
        if (_grid.CurrentRow?.DataBoundItem is not MenuItem selected)
        {
            return;
        }

        _name.Text = selected.ItemName;
        _category.Text = selected.Category;
        _price.Text = selected.Price.ToString("0.00");
        _available.Checked = selected.IsAvailable;
    }

    private void ClearEditor()
    {
        _grid.ClearSelection();
        _name.Clear();
        _category.Clear();
        _price.Clear();
        _available.Checked = true;
        _name.Focus();
    }

    private static void AddEditorField(FlowLayoutPanel panel, string caption, Control input, int width)
    {
        var field = new TableLayoutPanel
        {
            Width = width,
            Height = 50,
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
