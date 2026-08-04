using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NpoiBorderStyle = NPOI.SS.UserModel.BorderStyle;
using NpoiHorizontalAlignment = NPOI.SS.UserModel.HorizontalAlignment;

namespace TimeKeeper;

internal enum ReportExportFormat
{
    Excel97To2003,
    ExcelOpenXml,
    Csv
}

internal static class ReportExporter
{
    private const int LegacyExcelMaximumRows = 65_536;
    private const int DetailHeaderRowIndex = 3;
    private static readonly string[] DetailHeaders = ["Employee ID", "Employee Name", "Clock In", "Clock Out", "Hours"];
    private static readonly string[] SummaryHeaders = ["Employee ID", "Employee Name", "Total Hours"];

    public static ReportExportFormat GetFormat(string fileName)
    {
        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".xls" => ReportExportFormat.Excel97To2003,
            ".xlsx" => ReportExportFormat.ExcelOpenXml,
            ".csv" => ReportExportFormat.Csv,
            _ => throw new InvalidOperationException("Choose an .xls, .xlsx, or .csv report file.")
        };
    }

    public static string GetFormatDescription(ReportExportFormat format) => format switch
    {
        ReportExportFormat.Excel97To2003 => "Excel 97-2003 workbook",
        ReportExportFormat.ExcelOpenXml => "Excel workbook",
        ReportExportFormat.Csv => "CSV report",
        _ => "report"
    };

    public static void Export(string fileName, IReadOnlyList<ReportRow> rows, DateTime startDate, DateTime endDate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(rows);

        if (startDate.Date > endDate.Date)
            throw new ArgumentException("The report start date must be on or before the end date.");
        if (rows.Count == 0)
            throw new InvalidOperationException("There are no completed shifts to export.");

        var fullPath = Path.GetFullPath(fileName);
        var format = GetFormat(fullPath);
        var directory = Path.GetDirectoryName(fullPath)
                        ?? throw new InvalidOperationException("The selected report location is invalid.");
        Directory.CreateDirectory(directory);

        var temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileNameWithoutExtension(fullPath)}.{Guid.NewGuid():N}.tmp{Path.GetExtension(fullPath)}");

        try
        {
            switch (format)
            {
                case ReportExportFormat.Excel97To2003:
                    ExportLegacyExcel(temporaryPath, rows, startDate.Date, endDate.Date);
                    break;
                case ReportExportFormat.ExcelOpenXml:
                    ExportOpenXmlExcel(temporaryPath, rows, startDate.Date, endDate.Date);
                    break;
                case ReportExportFormat.Csv:
                    ExportCsv(temporaryPath, rows, startDate.Date, endDate.Date);
                    break;
                default:
                    throw new InvalidOperationException("The selected report format is not supported.");
            }

            File.Move(temporaryPath, fullPath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    private static void ExportLegacyExcel(
        string fileName,
        IReadOnlyList<ReportRow> rows,
        DateTime startDate,
        DateTime endDate)
    {
        var summaries = BuildSummaries(rows);
        var summaryTitleRowIndex = DetailHeaderRowIndex + 1 + rows.Count + 2;
        var summaryHeaderRowIndex = summaryTitleRowIndex + 1;
        var summaryLastRowIndex = summaryHeaderRowIndex + summaries.Count;

        if (summaryLastRowIndex >= LegacyExcelMaximumRows)
        {
            throw new InvalidOperationException(
                "This report exceeds the 65,536-row limit of Excel 97-2003. Export it as .xlsx or .csv instead.");
        }

        using var workbook = new HSSFWorkbook();
        var sheet = workbook.CreateSheet("Time Report");
        var styles = new LegacyStyles(workbook);

        var titleRow = sheet.CreateRow(0);
        var titleCell = titleRow.CreateCell(0);
        titleCell.SetCellValue("Employee Time Report");
        titleCell.CellStyle = styles.Title;
        sheet.AddMergedRegion(new CellRangeAddress(0, 0, 0, 4));

        var periodRow = sheet.CreateRow(1);
        var periodCell = periodRow.CreateCell(0);
        periodCell.SetCellValue($"Report Period: {startDate:MMMM d, yyyy} through {endDate:MMMM d, yyyy}");
        periodCell.CellStyle = styles.Period;
        sheet.AddMergedRegion(new CellRangeAddress(1, 1, 0, 4));

        WriteLegacyHeader(
            sheet,
            DetailHeaderRowIndex,
            DetailHeaders,
            styles,
            5,
            DetailHeaderRowIndex,
            DetailHeaderRowIndex + rows.Count);

        var currentRowIndex = DetailHeaderRowIndex + 1;
        foreach (var reportRow in rows)
        {
            var row = sheet.CreateRow(currentRowIndex);
            WriteLegacyTextCell(row, 0, reportRow.EmployeeNumber,
                styles.Table(false, currentRowIndex, 0, DetailHeaderRowIndex, DetailHeaderRowIndex + rows.Count, 4));
            WriteLegacyTextCell(row, 1, SafeSpreadsheetText(reportRow.EmployeeName),
                styles.Table(false, currentRowIndex, 1, DetailHeaderRowIndex, DetailHeaderRowIndex + rows.Count, 4));
            WriteLegacyDateCell(row, 2, reportRow.ClockInLocal,
                styles.Table(false, currentRowIndex, 2, DetailHeaderRowIndex, DetailHeaderRowIndex + rows.Count, 4, LegacyCellFormat.DateTime));
            WriteLegacyDateCell(row, 3, reportRow.ClockOutLocal,
                styles.Table(false, currentRowIndex, 3, DetailHeaderRowIndex, DetailHeaderRowIndex + rows.Count, 4, LegacyCellFormat.DateTime));
            WriteLegacyNumberCell(row, 4, (double)reportRow.Hours,
                styles.Table(false, currentRowIndex, 4, DetailHeaderRowIndex, DetailHeaderRowIndex + rows.Count, 4, LegacyCellFormat.Hours));
            currentRowIndex++;
        }

        var summaryTitleRow = sheet.CreateRow(summaryTitleRowIndex);
        var summaryTitleCell = summaryTitleRow.CreateCell(0);
        summaryTitleCell.SetCellValue("Total Hours by Employee");
        summaryTitleCell.CellStyle = styles.SummaryTitle;
        sheet.AddMergedRegion(new CellRangeAddress(summaryTitleRowIndex, summaryTitleRowIndex, 0, 2));

        WriteLegacyHeader(
            sheet,
            summaryHeaderRowIndex,
            SummaryHeaders,
            styles,
            3,
            summaryHeaderRowIndex,
            summaryLastRowIndex);

        currentRowIndex = summaryHeaderRowIndex + 1;
        foreach (var summary in summaries)
        {
            var row = sheet.CreateRow(currentRowIndex);
            WriteLegacyTextCell(row, 0, summary.EmployeeNumber,
                styles.Table(false, currentRowIndex, 0, summaryHeaderRowIndex, summaryLastRowIndex, 2));
            WriteLegacyTextCell(row, 1, SafeSpreadsheetText(summary.EmployeeName),
                styles.Table(false, currentRowIndex, 1, summaryHeaderRowIndex, summaryLastRowIndex, 2));
            WriteLegacyNumberCell(row, 2, (double)summary.TotalHours,
                styles.Table(false, currentRowIndex, 2, summaryHeaderRowIndex, summaryLastRowIndex, 2, LegacyCellFormat.Hours));
            currentRowIndex++;
        }

        for (var column = 0; column < 5; column++)
        {
            sheet.AutoSizeColumn(column);
            sheet.SetColumnWidth(column, Math.Min(sheet.GetColumnWidth(column) + 512, 38 * 256));
        }

        sheet.CreateFreezePane(0, DetailHeaderRowIndex + 1);
        sheet.Autobreaks = true;
        sheet.FitToPage = true;
        sheet.PrintSetup.Landscape = true;
        sheet.PrintSetup.FitWidth = 1;
        sheet.PrintSetup.FitHeight = 0;
        sheet.SetMargin(MarginType.TopMargin, 0.5);
        sheet.SetMargin(MarginType.BottomMargin, 0.5);
        sheet.SetMargin(MarginType.LeftMargin, 0.35);
        sheet.SetMargin(MarginType.RightMargin, 0.35);
        sheet.Footer.Center = $"Page {HeaderFooter.Page} of {HeaderFooter.NumPages}";
        workbook.SetPrintArea(0, 0, 4, 0, summaryLastRowIndex);

        using var stream = new FileStream(fileName, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        workbook.Write(stream, leaveOpen: true);
    }

    private static void WriteLegacyHeader(
        ISheet sheet,
        int rowIndex,
        IReadOnlyList<string> headers,
        LegacyStyles styles,
        int columnCount,
        int firstRowIndex,
        int lastRowIndex)
    {
        var row = sheet.CreateRow(rowIndex);
        for (var column = 0; column < headers.Count; column++)
        {
            var cell = row.CreateCell(column);
            cell.SetCellValue(headers[column]);
            cell.CellStyle = styles.Table(
                true,
                rowIndex,
                column,
                firstRowIndex,
                lastRowIndex,
                columnCount - 1);
        }
    }

    private static void WriteLegacyTextCell(IRow row, int column, string value, ICellStyle style)
    {
        var cell = row.CreateCell(column, CellType.String);
        cell.SetCellValue(value);
        cell.CellStyle = style;
    }

    private static void WriteLegacyDateCell(IRow row, int column, DateTime value, ICellStyle style)
    {
        var cell = row.CreateCell(column, CellType.Numeric);
        cell.SetCellValue(value);
        cell.CellStyle = style;
    }

    private static void WriteLegacyNumberCell(IRow row, int column, double value, ICellStyle style)
    {
        var cell = row.CreateCell(column, CellType.Numeric);
        cell.SetCellValue(value);
        cell.CellStyle = style;
    }

    private static void ExportOpenXmlExcel(
        string fileName,
        IReadOnlyList<ReportRow> rows,
        DateTime startDate,
        DateTime endDate)
    {
        var summaries = BuildSummaries(rows);
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Time Report");

        worksheet.Cell(1, 1).Value = "Employee Time Report";
        var titleRange = worksheet.Range(1, 1, 1, 5);
        titleRange.Merge();
        titleRange.Style.Font.Bold = true;
        titleRange.Style.Font.FontSize = 16;
        titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        worksheet.Cell(2, 1).Value =
            $"Report Period: {startDate:MMMM d, yyyy} through {endDate:MMMM d, yyyy}";
        var periodRange = worksheet.Range(2, 1, 2, 5);
        periodRange.Merge();
        periodRange.Style.Font.Italic = true;
        periodRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        const int detailHeaderRow = 4;
        for (var column = 1; column <= DetailHeaders.Length; column++)
            worksheet.Cell(detailHeaderRow, column).Value = DetailHeaders[column - 1];

        var currentRow = detailHeaderRow + 1;
        foreach (var row in rows)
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
        ApplyOpenXmlTableStyle(detailRange, worksheet.Range(detailHeaderRow, 1, detailHeaderRow, 5));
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
        for (var column = 1; column <= SummaryHeaders.Length; column++)
            worksheet.Cell(summaryHeaderRow, column).Value = SummaryHeaders[column - 1];

        currentRow = summaryHeaderRow + 1;
        foreach (var summary in summaries)
        {
            worksheet.Cell(currentRow, 1).Value = summary.EmployeeNumber;
            worksheet.Cell(currentRow, 1).Style.NumberFormat.Format = "@";
            worksheet.Cell(currentRow, 2).Value = SafeSpreadsheetText(summary.EmployeeName);
            worksheet.Cell(currentRow, 3).Value = (double)summary.TotalHours;
            currentRow++;
        }

        var summaryLastRow = currentRow - 1;
        var summaryRange = worksheet.Range(summaryHeaderRow, 1, summaryLastRow, 3);
        ApplyOpenXmlTableStyle(summaryRange, worksheet.Range(summaryHeaderRow, 1, summaryHeaderRow, 3));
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

        workbook.SaveAs(fileName);
    }

    private static void ExportCsv(
        string fileName,
        IReadOnlyList<ReportRow> rows,
        DateTime startDate,
        DateTime endDate)
    {
        var summaries = BuildSummaries(rows);
        using var writer = new StreamWriter(
            fileName,
            false,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        WriteCsvRow(writer, "Employee Time Report");
        WriteCsvRow(writer, $"Report Period: {startDate:MMMM d, yyyy} through {endDate:MMMM d, yyyy}");
        writer.WriteLine();
        WriteCsvRow(writer, DetailHeaders);

        foreach (var row in rows)
        {
            WriteCsvRow(
                writer,
                CsvSpreadsheetText(row.EmployeeNumber),
                CsvSpreadsheetText(row.EmployeeName),
                row.ClockInLocal.ToString("M/d/yyyy h:mm tt", CultureInfo.InvariantCulture),
                row.ClockOutLocal.ToString("M/d/yyyy h:mm tt", CultureInfo.InvariantCulture),
                row.Hours.ToString("0.00", CultureInfo.InvariantCulture));
        }

        writer.WriteLine();
        WriteCsvRow(writer, "Total Hours by Employee");
        WriteCsvRow(writer, SummaryHeaders);
        foreach (var summary in summaries)
        {
            WriteCsvRow(
                writer,
                CsvSpreadsheetText(summary.EmployeeNumber),
                CsvSpreadsheetText(summary.EmployeeName),
                summary.TotalHours.ToString("0.00", CultureInfo.InvariantCulture));
        }
    }

    private static void WriteCsvRow(TextWriter writer, params string[] values)
    {
        writer.WriteLine(string.Join(",", values.Select(CsvField)));
    }

    private static string CsvField(string value)
    {
        var escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }

    private static string CsvSpreadsheetText(string value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        if (value.All(char.IsDigit) && value.Length > 1 && value[0] == '0') return "'" + value;
        return SafeSpreadsheetText(value);
    }

    private static List<EmployeeHoursSummary> BuildSummaries(IReadOnlyList<ReportRow> rows)
    {
        return rows
            .GroupBy(row => new { row.EmployeeNumber, row.EmployeeName })
            .OrderBy(group => EmployeeSortKey(group.Key.EmployeeNumber))
            .ThenBy(group => group.Key.EmployeeNumber, StringComparer.OrdinalIgnoreCase)
            .Select(group => new EmployeeHoursSummary(
                group.Key.EmployeeNumber,
                group.Key.EmployeeName,
                group.Sum(row => row.Hours)))
            .ToList();
    }

    private static int EmployeeSortKey(string employeeNumber)
    {
        return int.TryParse(employeeNumber, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : int.MaxValue;
    }

    private static void ApplyOpenXmlTableStyle(IXLRange tableRange, IXLRange headerRange)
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
        return value.Length > 0 && "=+-@".Contains(value[0]) ? "'" + value : value;
    }

    private sealed record EmployeeHoursSummary(string EmployeeNumber, string EmployeeName, decimal TotalHours);

    private enum LegacyCellFormat
    {
        General,
        DateTime,
        Hours
    }

    private sealed class LegacyStyles
    {
        private readonly HSSFWorkbook _workbook;
        private readonly IFont _headerFont;
        private readonly short _dateTimeFormat;
        private readonly short _hoursFormat;
        private readonly Dictionary<LegacyTableStyleKey, ICellStyle> _tableStyles = [];

        public LegacyStyles(HSSFWorkbook workbook)
        {
            _workbook = workbook;

            var titleFont = workbook.CreateFont();
            titleFont.IsBold = true;
            titleFont.FontHeightInPoints = 16;
            Title = workbook.CreateCellStyle();
            Title.Alignment = NpoiHorizontalAlignment.Center;
            Title.VerticalAlignment = VerticalAlignment.Center;
            Title.SetFont(titleFont);

            var periodFont = workbook.CreateFont();
            periodFont.IsItalic = true;
            Period = workbook.CreateCellStyle();
            Period.Alignment = NpoiHorizontalAlignment.Center;
            Period.VerticalAlignment = VerticalAlignment.Center;
            Period.SetFont(periodFont);

            var summaryTitleFont = workbook.CreateFont();
            summaryTitleFont.IsBold = true;
            summaryTitleFont.FontHeightInPoints = 13;
            SummaryTitle = workbook.CreateCellStyle();
            SummaryTitle.SetFont(summaryTitleFont);

            _headerFont = workbook.CreateFont();
            _headerFont.IsBold = true;
            _headerFont.Color = IndexedColors.White.Index;

            var dataFormat = workbook.CreateDataFormat();
            _dateTimeFormat = dataFormat.GetFormat("m/d/yyyy h:mm AM/PM");
            _hoursFormat = dataFormat.GetFormat("0.00");
        }

        public ICellStyle Title { get; }
        public ICellStyle Period { get; }
        public ICellStyle SummaryTitle { get; }

        public ICellStyle Table(
            bool header,
            int row,
            int column,
            int firstRow,
            int lastRow,
            int lastColumn,
            LegacyCellFormat format = LegacyCellFormat.General)
        {
            var key = new LegacyTableStyleKey(
                header,
                row == firstRow,
                row == lastRow,
                column == 0,
                column == lastColumn,
                format);

            if (_tableStyles.TryGetValue(key, out var existing)) return existing;

            var style = _workbook.CreateCellStyle();
            style.BorderTop = key.Top ? NpoiBorderStyle.Medium : NpoiBorderStyle.Thin;
            style.BorderBottom = key.Bottom ? NpoiBorderStyle.Medium : NpoiBorderStyle.Thin;
            style.BorderLeft = key.Left ? NpoiBorderStyle.Medium : NpoiBorderStyle.Thin;
            style.BorderRight = key.Right ? NpoiBorderStyle.Medium : NpoiBorderStyle.Thin;
            style.TopBorderColor = IndexedColors.Black.Index;
            style.BottomBorderColor = IndexedColors.Black.Index;
            style.LeftBorderColor = IndexedColors.Black.Index;
            style.RightBorderColor = IndexedColors.Black.Index;
            style.VerticalAlignment = VerticalAlignment.Center;

            if (header)
            {
                style.Alignment = NpoiHorizontalAlignment.Center;
                style.FillForegroundColor = IndexedColors.RoyalBlue.Index;
                style.FillPattern = FillPattern.SolidForeground;
                style.SetFont(_headerFont);
            }

            style.DataFormat = format switch
            {
                LegacyCellFormat.DateTime => _dateTimeFormat,
                LegacyCellFormat.Hours => _hoursFormat,
                _ => style.DataFormat
            };

            _tableStyles.Add(key, style);
            return style;
        }
    }

    private readonly record struct LegacyTableStyleKey(
        bool Header,
        bool Top,
        bool Bottom,
        bool Left,
        bool Right,
        LegacyCellFormat Format);
}
