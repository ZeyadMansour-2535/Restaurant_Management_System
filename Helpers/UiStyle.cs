namespace RestaurantManagementSystem.Helpers;

public static class UiStyle
{
    public static void ConfigureWindow(Form form, Size preferredSize, Size minimumSize, bool maximize = false)
    {
        var workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
        var maxWidth = Math.Max(640, workingArea.Width - 32);
        var maxHeight = Math.Max(480, workingArea.Height - 48);
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.StartPosition = FormStartPosition.CenterParent;
        form.BackColor = Color.FromArgb(245, 247, 250);
        form.Font = new Font("Segoe UI", 10F);
        form.MinimumSize = new Size(
            Math.Min(minimumSize.Width, maxWidth),
            Math.Min(minimumSize.Height, maxHeight));
        form.Size = new Size(
            Math.Min(preferredSize.Width, maxWidth),
            Math.Min(preferredSize.Height, maxHeight));
        if (maximize)
        {
            form.WindowState = FormWindowState.Maximized;
        }
    }

    public static void ConfigureGrid(DataGridView grid)
    {
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.GridColor = Color.FromArgb(228, 233, 240);
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(31, 54, 86);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6);
        grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.ColumnHeadersHeight = 42;
        grid.DefaultCellStyle.Padding = new Padding(5, 2, 5, 2);
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 232, 247);
        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 45, 68);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247, 249, 252);
        grid.RowTemplate.Height = 34;
        grid.CellFormatting += (_, e) =>
        {
            if (e.Value is string text)
            {
                var formatted = UiLanguage.FormatGridValue(text);
                if (!ReferenceEquals(formatted, text))
                {
                    e.Value = formatted;
                    e.FormattingApplied = true;
                }
            }
        };
    }
}
