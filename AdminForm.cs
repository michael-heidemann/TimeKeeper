namespace TimeKeeper;

internal sealed class AdminForm : Form
{
    private readonly UserRecord _admin;
    private readonly DataGridView _employees = Grid();
    private readonly DataGridView _report = Grid();
    private readonly DateTimePicker _start = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-6) };
    private readonly DateTimePicker _end = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
    private List<ReportRow> _reportRows = [];

    public AdminForm(UserRecord admin)
    {
        _admin = admin; Text = "TimeKeeper Administration"; StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(850, 560); Size = new Size(1000, 680); Font = new Font("Segoe UI", 9.5F);
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(BuildEmployeesTab());
        tabs.TabPages.Add(BuildReportsTab());
        Controls.Add(tabs);
        Shown += (_, _) => { LoadEmployees(); LoadReport(); };
    }

    private TabPage BuildEmployeesTab()
    {
        var tab = new TabPage("Employees");
        var add = Button("Add Employee", (_, _) => AddEmployee());
        var active = Button("Activate / Deactivate", (_, _) => ToggleActive());
        var reset = Button("Reset Password", (_, _) => ResetPassword());
        var refresh = Button("Refresh", (_, _) => LoadEmployees());
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(8), Controls = { add, active, reset, refresh } };
        tab.Controls.Add(_employees); tab.Controls.Add(buttons); _employees.Dock = DockStyle.Fill;
        return tab;
    }

    private TabPage BuildReportsTab()
    {
        var tab = new TabPage("Reports");
        var run = Button("Run Report", (_, _) => LoadReport(true));
        var export = Button("Export Report", (_, _) => ExportReport());
        var controls = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(8) };
        controls.Controls.AddRange([new Label { Text = "Start:", AutoSize = true, Margin = new Padding(3, 8, 2, 0) }, _start,
            new Label { Text = "End:", AutoSize = true, Margin = new Padding(15, 8, 2, 0) }, _end, run, export]);
        tab.Controls.Add(_report); tab.Controls.Add(controls); _report.Dock = DockStyle.Fill;
        return tab;
    }

    private void LoadEmployees()
    {
        try { _employees.DataSource = Database.GetEmployees(); HideId(_employees); }
        catch (Exception ex) { ShowError(ex); }
    }

    private void AddEmployee()
    {
        using var dialog = new EmployeeDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var number = Database.CreateEmployee(dialog.EmployeeName, dialog.Password, _admin.Id);
            LoadEmployees();
            MessageBox.Show($"Employee created.\n\nEmployee ID: {number}\nName: {dialog.EmployeeName}", "Employee Created", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private void ToggleActive()
    {
        var employee = SelectedEmployee(); if (employee is null) return;
        var action = employee.IsActive ? "deactivate" : "activate";
        if (MessageBox.Show($"{char.ToUpper(action[0]) + action[1..]} {employee.DisplayName} ({employee.EmployeeNumber})?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { Database.SetEmployeeActive(employee.Id, !employee.IsActive, _admin.Id); LoadEmployees(); }
        catch (Exception ex) { ShowError(ex); }
    }

    private void ResetPassword()
    {
        var employee = SelectedEmployee(); if (employee is null) return;
        using var dialog = new PasswordDialog("Reset Employee Password", $"Enter a new password for {employee.DisplayName}:");
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try { Database.ResetPassword(employee.Id, dialog.Password, _admin.Id); MessageBox.Show("Password reset successfully."); }
        catch (Exception ex) { ShowError(ex); }
    }

    private EmployeeRow? SelectedEmployee()
    {
        if (_employees.CurrentRow?.DataBoundItem is EmployeeRow employee) return employee;
        MessageBox.Show("Select an employee first."); return null;
    }

    private bool LoadReport(bool notifyIfEmpty = false)
    {
        if (_start.Value.Date > _end.Value.Date)
        {
            _reportRows = [];
            _report.DataSource = null;
            MessageBox.Show("The start date must be on or before the end date.");
            return false;
        }

        try
        {
            _reportRows = Database.GetReport(_start.Value.Date, _end.Value.Date);
            var display = _reportRows.Select(r => new
            {
                r.EmployeeNumber,
                r.EmployeeName,
                ClockIn = r.ClockInLocal.ToString("g"),
                ClockOut = r.ClockOutLocal.ToString("g"),
                r.Hours
            }).ToList();
            _report.DataSource = display;
            if (notifyIfEmpty && _reportRows.Count == 0)
                MessageBox.Show("No completed shifts were found within the selected date range.", "No Report Data",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            return _reportRows.Count > 0;
        }
        catch (Exception ex)
        {
            _reportRows = [];
            _report.DataSource = null;
            ShowError(ex);
            return false;
        }
    }

    private void ExportReport()
    {
        // Always rerun the report so the export matches the selected dates and latest completed shifts.
        if (!LoadReport(true)) return;

        using var dialog = new SaveFileDialog
        {
            Filter = "Excel 97-2003 workbooks (*.xls)|*.xls|Excel workbooks (*.xlsx)|*.xlsx|CSV files (*.csv)|*.csv",
            FilterIndex = 1,
            DefaultExt = "xls",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"TimeKeeper_{_start.Value:yyyyMMdd}_{_end.Value:yyyyMMdd}",
            Title = "Export TimeKeeper Report"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            var format = ReportExporter.GetFormat(dialog.FileName);
            ReportExporter.Export(dialog.FileName, _reportRows, _start.Value.Date, _end.Value.Date);
            MessageBox.Show($"{ReportExporter.GetFormatDescription(format)} exported successfully.\n\n{dialog.FileName}", "Export Complete",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { ShowError(ex); }
    }
    private static Button Button(string text, EventHandler click) { var button = new Button { Text = text, AutoSize = true, Height = 32 }; button.Click += click; return button; }
    private static DataGridView Grid() => new() { ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, RowHeadersVisible = false };
    private static void HideId(DataGridView grid) { if (grid.Columns[nameof(EmployeeRow.Id)] is { } column) column.Visible = false; }
    private static void ShowError(Exception ex) { AppLog.Error(ex); MessageBox.Show(ex.Message, "Operation Failed", MessageBoxButtons.OK, MessageBoxIcon.Error); }
}
