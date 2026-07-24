using ClosedXML.Excel;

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
        var export = Button("Export Excel", (_, _) => ExportExcel());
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

    private void ExportExcel()
    {
        // Always rerun the report so the export matches the selected dates and latest completed shifts.
        if (!LoadReport(true)) return;

        using var dialog = new SaveFileDialog
        {
            Filter = "Excel workbooks (*.xlsx)|*.xlsx",
            DefaultExt = "xlsx",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"TimeKeeper_{_start.Value:yyyyMMdd}_{_end.Value:yyyyMMdd}.xlsx"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Time Report");

            worksheet.Cell(1, 1).Value = "Employee Time Report";
            var titleRange = worksheet.Range(1, 1, 1, 5);
            titleRange.Merge();
            titleRange.Style.Font.Bold = true;
            titleRange.Style.Font.FontSize = 16;
            titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Cell(2, 1).Value =
                $"Report Period: {_start.Value:MMMM d, yyyy} through {_end.Value:MMMM d, yyyy}";
            var periodRange = worksheet.Range(2, 1, 2, 5);
            periodRange.Merge();
            periodRange.Style.Font.Italic = true;
            periodRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            const int detailHeaderRow = 4;
            string[] detailHeaders = ["Employee ID", "Employee Name", "Clock In", "Clock Out", "Hours"];
            for (var column = 1; column <= detailHeaders.Length; column++)
                worksheet.Cell(detailHeaderRow, column).Value = detailHeaders[column - 1];

            var currentRow = detailHeaderRow + 1;
            foreach (var row in _reportRows)
            {
                worksheet.Cell(currentRow, 1).Value = row.EmployeeNumber;
                worksheet.Cell(currentRow, 1).Style.NumberFormat.Format = "@";
                worksheet.Cell(currentRow, 2).Value = SafeSpreadsheetText(row.EmployeeName);
                worksheet.Cell(currentRow, 3).Value = row.ClockInLocal;
                worksheet.Cell(currentRow, 4).Value = row.ClockOutLocal;
                worksheet.Cell(currentRow, 5).Value = (double)row.Hours;
                currentRow++;
            }

            var detailLastRow = currentRow - 1;
            var detailRange = worksheet.Range(detailHeaderRow, 1, detailLastRow, 5);
            ApplyTableStyle(detailRange, worksheet.Range(detailHeaderRow, 1, detailHeaderRow, 5));
            worksheet.Range(detailHeaderRow + 1, 3, detailLastRow, 4)
                .Style.NumberFormat.Format = "m/d/yyyy h:mm AM/PM";
            worksheet.Range(detailHeaderRow + 1, 5, detailLastRow, 5)
                .Style.NumberFormat.Format = "0.00";

            var summaryTitleRow = detailLastRow + 3;
            worksheet.Cell(summaryTitleRow, 1).Value = "Total Hours by Employee";
            var summaryTitleRange = worksheet.Range(summaryTitleRow, 1, summaryTitleRow, 3);
            summaryTitleRange.Merge();
            summaryTitleRange.Style.Font.Bold = true;
            summaryTitleRange.Style.Font.FontSize = 13;

            var summaryHeaderRow = summaryTitleRow + 1;
            string[] summaryHeaders = ["Employee ID", "Employee Name", "Total Hours"];
            for (var column = 1; column <= summaryHeaders.Length; column++)
                worksheet.Cell(summaryHeaderRow, column).Value = summaryHeaders[column - 1];

            currentRow = summaryHeaderRow + 1;
            foreach (var group in _reportRows
                         .GroupBy(r => new { r.EmployeeNumber, r.EmployeeName })
                         .OrderBy(g => int.Parse(g.Key.EmployeeNumber)))
            {
                worksheet.Cell(currentRow, 1).Value = group.Key.EmployeeNumber;
                worksheet.Cell(currentRow, 1).Style.NumberFormat.Format = "@";
                worksheet.Cell(currentRow, 2).Value = SafeSpreadsheetText(group.Key.EmployeeName);
                worksheet.Cell(currentRow, 3).Value = (double)group.Sum(r => r.Hours);
                currentRow++;
            }

            var summaryLastRow = currentRow - 1;
            var summaryRange = worksheet.Range(summaryHeaderRow, 1, summaryLastRow, 3);
            ApplyTableStyle(summaryRange, worksheet.Range(summaryHeaderRow, 1, summaryHeaderRow, 3));
            worksheet.Range(summaryHeaderRow + 1, 3, summaryLastRow, 3)
                .Style.NumberFormat.Format = "0.00";

            worksheet.Columns(1, 5).AdjustToContents();
            for (var column = 1; column <= 5; column++)
            {
                var reportColumn = worksheet.Column(column);
                reportColumn.Width = Math.Min(reportColumn.Width + 2, 38);
            }

            worksheet.SheetView.FreezeRows(detailHeaderRow);
            worksheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            worksheet.PageSetup.FitToPages(1, 0);
            worksheet.PageSetup.SetRowsToRepeatAtTop(detailHeaderRow, detailHeaderRow);
            worksheet.PageSetup.Margins.Top = 0.5;
            worksheet.PageSetup.Margins.Bottom = 0.5;
            worksheet.PageSetup.Margins.Left = 0.35;
            worksheet.PageSetup.Margins.Right = 0.35;
            worksheet.PageSetup.PrintAreas.Add($"A1:E{summaryLastRow}");
            worksheet.PageSetup.Footer.Center.AddText("Page ", XLHFOccurrence.AllPages);
            worksheet.PageSetup.Footer.Center.AddText(XLHFPredefinedText.PageNumber, XLHFOccurrence.AllPages);
            worksheet.PageSetup.Footer.Center.AddText(" of ", XLHFOccurrence.AllPages);
            worksheet.PageSetup.Footer.Center.AddText(XLHFPredefinedText.NumberOfPages, XLHFOccurrence.AllPages);

            workbook.SaveAs(dialog.FileName);
            MessageBox.Show($"Excel report exported successfully.\n\n{dialog.FileName}", "Export Complete",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private static void ApplyTableStyle(IXLRange tableRange, IXLRange headerRange)
    {
        tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        tableRange.Style.Border.InsideBorderColor = XLColor.Black;
        tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thick;
        tableRange.Style.Border.OutsideBorderColor = XLColor.Black;

        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E64B4");
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static string SafeSpreadsheetText(string value)
    {
        // Prevent Excel from interpreting user-controlled names as formulas.
        return value.Length > 0 && "=+-@".Contains(value[0]) ? "'" + value : value;
    }
    private static Button Button(string text, EventHandler click) { var button = new Button { Text = text, AutoSize = true, Height = 32 }; button.Click += click; return button; }
    private static DataGridView Grid() => new() { ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, RowHeadersVisible = false };
    private static void HideId(DataGridView grid) { if (grid.Columns[nameof(EmployeeRow.Id)] is { } column) column.Visible = false; }
    private static void ShowError(Exception ex) { AppLog.Error(ex); MessageBox.Show(ex.Message, "Operation Failed", MessageBoxButtons.OK, MessageBoxIcon.Error); }
}
