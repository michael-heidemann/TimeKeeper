namespace TimeKeeper;

internal sealed class PasswordDialog : Form
{
    private readonly TextBox _password = new() { UseSystemPasswordChar = true, Width = 320 };
    private readonly TextBox _confirm = new() { UseSystemPasswordChar = true, Width = 320 };
    public string Password => _password.Text;

    public PasswordDialog(string title, string prompt)
    {
        Text = title; StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(390, 230);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = new Font("Segoe UI", 9.5F);
        var ok = new Button { Text = "Save", DialogResult = DialogResult.None, Width = 100 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 100 };
        ok.Click += (_, _) =>
        {
            if (_password.Text.Length < 8) { MessageBox.Show("Password must contain at least 8 characters."); return; }
            if (_password.Text != _confirm.Text) { MessageBox.Show("Passwords do not match."); return; }
            DialogResult = DialogResult.OK;
        };
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(30, 20, 30, 20) };
        layout.Controls.AddRange([new Label { Text = prompt, AutoSize = true, MaximumSize = new Size(325, 0) }, new Label { Text = "Password", AutoSize = true, Margin = new Padding(3, 12, 3, 2) }, _password,
            new Label { Text = "Confirm password", AutoSize = true, Margin = new Padding(3, 8, 3, 2) }, _confirm,
            new FlowLayoutPanel { AutoSize = true, Controls = { ok, cancel }, Margin = new Padding(0, 15, 0, 0) }]);
        Controls.Add(layout); AcceptButton = ok; CancelButton = cancel;
    }
}
