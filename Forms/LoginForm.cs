using RestaurantManagementSystem.Data;
using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;

namespace RestaurantManagementSystem.Forms;

public sealed class LoginForm : Form
{
    private readonly AuthenticationService _authenticationService = new();
    private readonly TextBox _username = new();
    private readonly TextBox _password = new();
    private readonly TextBox _confirmPassword = new();
    private readonly Label _status = new();
    private readonly Label _confirmPasswordCaption = new();
    private readonly Button _submit = new();
    private TableLayoutPanel _card = null!;
    private bool _initialSetup;

    public LoginForm()
    {
        Text = "Restaurant Management System";
        UiStyle.ConfigureWindow(this, new Size(520, 620), new Size(450, 540));
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = true;

        BuildLayout();
        Shown += CheckDatabaseAsync;
    }

    private void BuildLayout()
    {
        _card = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(48, 30, 48, 28),
            ColumnCount = 1,
            RowCount = 12,
            BackColor = Color.White
        };
        _card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _card.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        _card.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        _card.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        _card.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        _card.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        _card.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        _card.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        _card.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        _card.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        _card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _card.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        _card.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        Controls.Add(_card);

        var title = new Label
        {
            Text = "RESTAURANT POS",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(6, 0, 0, 0),
            Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold),
            ForeColor = Color.FromArgb(24, 42, 74)
        };
        var heading = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 0, 0, 6)
        };
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        heading.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        heading.Controls.Add(title);
        var language = new Button
        {
            Text = "العربية",
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(31, 78, 121),
            Margin = new Padding(4)
        };
        language.Click += (_, _) =>
        {
            UiLanguage.Toggle();
            UiLanguage.Apply(this);
            language.Text = UiLanguage.IsArabic ? "English" : "العربية";
        };
        heading.Controls.Add(language, 1, 0);
        heading.SetColumn(title, 0);
        _card.Controls.Add(heading, 0, 0);

        var subtitle = new Label
        {
            Text = "Sign in to continue",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold),
            ForeColor = Color.FromArgb(46, 58, 76)
        };
        _card.Controls.Add(subtitle, 0, 1);
        AddCaption(_card, "Username", 2);
        ConfigureInput(_username);
        _card.Controls.Add(_username, 0, 3);
        AddCaption(_card, "Password", 4);
        ConfigureInput(_password);
        _password.UseSystemPasswordChar = true;
        _card.Controls.Add(_password, 0, 5);

        var visibility = new CheckBox
        {
            Text = "Show password",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = Color.FromArgb(79, 91, 109)
        };
        visibility.CheckedChanged += (_, _) => _password.UseSystemPasswordChar = !visibility.Checked;
        _card.Controls.Add(visibility, 0, 6);

        _confirmPasswordCaption.Text = "Confirm password (first setup only)";
        _confirmPasswordCaption.Dock = DockStyle.Fill;
        _confirmPasswordCaption.TextAlign = ContentAlignment.BottomLeft;
        _confirmPasswordCaption.ForeColor = Color.FromArgb(79, 91, 109);
        _card.Controls.Add(_confirmPasswordCaption, 0, 7);
        ConfigureInput(_confirmPassword);
        _confirmPassword.UseSystemPasswordChar = true;
        _confirmPassword.Visible = false;
        _card.Controls.Add(_confirmPassword, 0, 8);

        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.ForeColor = Color.FromArgb(82, 98, 120);
        _status.AutoEllipsis = true;
        _card.Controls.Add(_status, 0, 10);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        _submit.Text = "Sign in";
        _submit.Width = 155;
        _submit.Height = 40;
        _submit.FlatStyle = FlatStyle.Flat;
        _submit.FlatAppearance.BorderSize = 0;
        _submit.BackColor = Color.FromArgb(31, 78, 121);
        _submit.ForeColor = Color.White;
        _submit.Click += SubmitAsync;
        var clear = new Button
        {
            Text = "Clear",
            Width = 90,
            Height = 40,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(237, 241, 246),
            ForeColor = Color.FromArgb(46, 58, 76)
        };
        clear.Click += (_, _) =>
        {
            _username.Clear();
            _password.Clear();
            _confirmPassword.Clear();
            _username.Focus();
        };
        buttons.Controls.Add(_submit);
        buttons.Controls.Add(clear);
        _card.Controls.Add(buttons, 0, 11);
    }

    private async void CheckDatabaseAsync(object? sender, EventArgs e)
    {
        _submit.Enabled = false;
        try
        {
            await DbConnectionFactory.TestConnectionAsync();
            _initialSetup = await _authenticationService.RequiresInitialAdminSetupAsync();
            _confirmPasswordCaption.Visible = _initialSetup;
            _confirmPassword.Visible = _initialSetup;
            _card.RowStyles[7].Height = _initialSetup ? 36 : 0;
            _card.RowStyles[8].Height = _initialSetup ? 44 : 0;
            _submit.Text = _initialSetup ? "Create first administrator" : "Sign in";
            _status.Text = _initialSetup
                ? "No users exist. Create an administrator with a 12+ character password."
                : "Database connected.";
            _status.ForeColor = Color.FromArgb(37, 112, 78);
        }
        catch (Exception exception)
        {
            UiFeedback.ShowUnexpectedError(this, exception, "Database connection");
            _status.Text = "Unable to connect to the configured database.";
            _status.ForeColor = Color.Firebrick;
        }
        finally
        {
            _submit.Enabled = true;
            UiLanguage.Apply(this);
        }
    }

    private async void SubmitAsync(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_username.Text) || string.IsNullOrEmpty(_password.Text))
        {
            MessageBox.Show(this, "Enter both username and password.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _submit.Enabled = false;
        try
        {
            if (_initialSetup)
            {
                if (_password.Text != _confirmPassword.Text)
                {
                    throw new ArgumentException("The password and confirmation do not match.");
                }

                await _authenticationService.CreateFirstAdminAsync(_username.Text, _password.Text);
                _initialSetup = false;
                _confirmPassword.Visible = false;
                _status.Text = "Administrator created. Signing in…";
            }

            var user = await _authenticationService.LoginAsync(_username.Text, _password.Text);
            if (user is null)
            {
                MessageBox.Show(this, "Invalid username or password.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            OpenMainWindow(user);
        }
        catch (Exception exception)
        {
            UiFeedback.ShowError(this, exception, _initialSetup ? "Administrator setup" : "Sign in");
        }
        finally
        {
            _submit.Enabled = true;
        }
    }

    private void OpenMainWindow(User user)
    {
        Hide();
        using (var mainForm = new MainForm(user))
        {
            mainForm.ShowDialog(this);
        }

        if (!IsDisposed)
        {
            _password.Clear();
            Show();
            Activate();
        }
    }

    private static void AddCaption(TableLayoutPanel panel, string text, int row)
    {
        panel.Controls.Add(new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft,
            ForeColor = Color.FromArgb(79, 91, 109)
        }, 0, row);
    }

    private static void ConfigureInput(TextBox textBox)
    {
        textBox.Dock = DockStyle.Fill;
        textBox.BorderStyle = BorderStyle.FixedSingle;
        textBox.Font = new Font("Segoe UI", 11F);
    }
}
