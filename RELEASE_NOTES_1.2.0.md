# TimeKeeper 1.2.0

## Fixed

- Resolved WinForms/NPOI compile-time namespace collisions for the `HorizontalAlignment` and `BorderStyle` enums by explicitly aliasing the NPOI types in `ReportExporter.cs`.
- Added a genuine Excel 97-2003 Binary Workbook (`.xls`) export for computers running Excel 97 through Excel 2003.
- Made `.xls` the default export choice so an older Office installation does not need to recognize the newer Open XML `.xlsx` format.
- Retained modern `.xlsx` export for Excel 2007 or newer.
- Added CSV export as a maximum-compatibility fallback when no compatible Excel workbook reader is available.
- Export files are built in a temporary file and moved into place only after generation succeeds, reducing the possibility of leaving a partially written report.

## Reporting

- The administrator button is now **Export Report**.
- The save dialog offers:
  1. Excel 97-2003 workbook (`.xls`) — default and recommended for the older hotel workstation.
  2. Excel workbook (`.xlsx`) — recommended for Excel 2007 or newer.
  3. CSV (`.csv`) — basic fallback without spreadsheet formatting.
- Both Excel workbook formats include completed-shift details, per-employee total hours, leading-zero employee IDs, bold headers, borders, automatic column widths, landscape print setup, and `Page x of y` footers.
- CSV includes the same detail records and per-employee totals, uses UTF-8 encoding, and protects employee IDs and names from spreadsheet formula interpretation.
- Export still reruns the selected date-range report immediately before writing the file.

## Technical implementation

- `.xlsx` files continue to be generated directly with ClosedXML.
- `.xls` files are genuine BIFF8 workbooks generated directly with NPOI 2.7.6; they are not renamed `.xlsx` files and do not use Microsoft Office automation.
- NPOI 2.7.6 targets compatible .NET frameworks and is licensed under Apache-2.0. Version 2.8.0 was intentionally not selected because its binary distribution introduced an additional maintenance-fee EULA for revenue-generating users.
- Excel 97-2003 workbooks have a 65,536-row format limit. TimeKeeper shows a clear error directing the administrator to `.xlsx` or `.csv` if a selected report exceeds that limit.
- No database schema changes are included. Existing users, passwords, employees, and time records remain unchanged.

## Upgrade

1. Close TimeKeeper.
2. Back up `%LOCALAPPDATA%\TimeKeeper`.
3. Build or obtain `TimeKeeper-Setup-1.2.0-Windows.exe`.
4. Install version 1.2.0 over the existing installation.
5. Log in as `ADMIN`, open Reports, and select a short date range.
6. Select **Export Report** and keep the default `.xls` file type.
7. Copy the report to the older workstation and verify that it opens in Excel.
8. If it still does not open, export the same report as `.csv`; that result would indicate an Office/file-association problem rather than an `.xlsx` compatibility problem.
