namespace TimeKeeper;

internal sealed class LoginForm : Form
{
    private readonly TextBox _login = new() { PlaceholderText = "Employee ID (for example, 001)", Width = 300 };
    private readonly TextBox _password = new() { PlaceholderText = "Password", UseSystemPasswordChar = true, Width = 300 };
    private readonly Label _status = new() { AutoSize = true, ForeColor = Color.Firebrick, MaximumSize = new Size(340, 0) };

    public LoginForm()
    {
        Text = "TimeKeeper";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(430, 390);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 10F);

        var title = new Label { Text = "Employee Time Clock", Font = new Font("Segoe UI", 22F, FontStyle.Bold), AutoSize = true };
        var clock = new Label { Text = DateTime.Now.ToString("dddd, MMMM d, yyyy\nh:mm:ss tt"), AutoSize = true, TextAlign = ContentAlignment.MiddleCenter };
        var timer = new System.Windows.Forms.Timer { Interval = 1000, Enabled = true };
        timer.Tick += (_, _) => clock.Text = DateTime.Now.ToString("dddd, MMMM d, yyyy\nh:mm:ss tt");
        var button = new Button { Text = "Log In", Width = 300, Height = 42, BackColor = Color.FromArgb(30, 100, 180), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        button.Click += (_, _) => Login();
        _password.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { Login(); e.SuppressKeyPress = true; } };

        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(55, 35, 55, 35), AutoSize = true };
        panel.Controls.AddRange([title, Spacer(10), clock, Spacer(20), _login, Spacer(5), _password, Spacer(10), button, Spacer(8), _status]);
        Controls.Add(panel);
        Shown += (_, _) => EnsureAdministrator();
    }

    private void EnsureAdministrator()
    {
        if (Database.AdministratorExists()) return;
        using var setup = new PasswordDialog("First-Run Administrator Setup", "Create the administrator password (minimum 8 characters):");
        if (setup.ShowDialog(this) != DialogResult.OK) { Close(); return; }
        Database.CreateAdministrator(setup.Password);
        MessageBox.Show("Administrator created. Log in with ID ADMIN.", "Setup Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void Login()
    {
        try
        {
            _status.Text = string.Empty;
            var user = Database.Authenticate(_login.Text, _password.Text);
            if (user is null) { _status.Text = "Invalid employee ID or password."; _password.Clear(); return; }
            if (user.Role == "Administrator")
            {
                Hide();
                using var admin = new AdminForm(user);
                admin.ShowDialog(this);
                Show();
            }
            else
            {
                var clockedIn = Database.IsClockedIn(user.Id);
                var action = clockedIn ? "CLOCK OUT" : "CLOCK IN";
                var answer = MessageBox.Show($"{user.DisplayName}\n\nConfirm {action} at {DateTime.Now:g}?", "Confirm Time Entry", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes)
                {
                    Database.ToggleClock(user.Id);
                    MessageBox.Show($"{user.DisplayName} successfully clocked {(clockedIn ? "out" : "in")} at {DateTime.Now:t}.", "Recorded", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            _login.Clear(); _password.Clear(); _login.Focus();
        }
        catch (Exception ex) { AppLog.Error(ex); _status.Text = $"The operation failed: {ex.Message}"; }
    }

    private static Control Spacer(int height) => new Panel { Height = height, Width = 1 };
}
