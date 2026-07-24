namespace TimeKeeper;

internal sealed class EmployeeDialog : Form
{
    private readonly TextBox _name = new() { Width = 320 };
    private readonly TextBox _password = new() { Width = 320, UseSystemPasswordChar = true };
    public string EmployeeName => _name.Text.Trim();
    public string Password => _password.Text;

    public EmployeeDialog()
    {
        Text = "Add Employee"; StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(390, 230);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; Font = new Font("Segoe UI", 9.5F);
        var save = new Button { Text = "Create", Width = 100 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 100 };
        save.Click += (_, _) =>
        {
            if (EmployeeName.Length < 2) { MessageBox.Show("Enter the employee's full name."); return; }
            if (Password.Length < 8) { MessageBox.Show("The initial password must contain at least 8 characters."); return; }
            DialogResult = DialogResult.OK;
        };
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(30, 20, 30, 20) };
        layout.Controls.AddRange([new Label { Text = "Employee name", AutoSize = true }, _name,
            new Label { Text = "Initial password", AutoSize = true, Margin = new Padding(3, 12, 3, 2) }, _password,
            new Label { Text = "The employee ID will be assigned automatically.", AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(3, 8, 3, 2) },
            new FlowLayoutPanel { AutoSize = true, Controls = { save, cancel }, Margin = new Padding(0, 15, 0, 0) }]);
        Controls.Add(layout); AcceptButton = save; CancelButton = cancel;
    }
}
