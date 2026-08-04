# TimeKeeper report compatibility

## Root cause

TimeKeeper 1.1.0 generated reports with ClosedXML as Office Open XML workbooks using the `.xlsx` extension. ClosedXML writes the workbook directly; it does not call Microsoft Excel and does not require Office to be installed.

Microsoft identifies `.xlsx` as the XML-based workbook format introduced with Excel 2007. Microsoft identifies `.xls` as the Excel 97-2003 BIFF8 binary workbook format. Consequently, Excel 2003 or earlier may report a valid `.xlsx` file as unknown or unrecognized when no compatible Open XML reader is installed.

Renaming an `.xlsx` file to `.xls` is not a conversion. The bytes would remain Open XML and older Excel would still be unable to read the file correctly.

## TimeKeeper 1.2.0 solution

The **Export Report** dialog offers three actual output formats:

1. **Excel 97-2003 workbook (`.xls`)** — default. NPOI HSSF writes a genuine BIFF8 workbook for Excel 97 through Excel 2003.
2. **Excel workbook (`.xlsx`)** — ClosedXML writes the existing modern Open XML workbook for Excel 2007 or newer.
3. **CSV (`.csv`)** — UTF-8 fallback containing the detail records and employee total-hours section. CSV cannot retain workbook styling or print setup.

The application does not use COM, Office Interop, or a locally installed copy of Excel. Reports can therefore be created on computers with no Office installation.

## Preserved workbook behavior

Both `.xls` and `.xlsx` exports contain:

- selected report date range;
- employee ID, employee name, clock-in, clock-out, and hours;
- a separate total-hours row for every employee;
- employee IDs stored as text so values such as `005` retain leading zeros;
- bold colored headers;
- thin interior borders and heavier outside borders;
- automatically sized columns;
- landscape, one-page-wide print settings; and
- a `Page x of y` print footer.

The existing `.xlsx` export also repeats the detail header row on printed continuation pages. All formats refresh the report immediately before export so changed dates or newly completed shifts cannot produce stale data.

## Verification procedure

1. Build and install TimeKeeper 1.2.0 over the existing version.
2. Confirm existing employees and shifts remain available.
3. Log in as `ADMIN`, open **Reports**, and select a short date range containing completed shifts.
4. Select **Export Report** and keep **Excel 97-2003 workbooks (`*.xls`)** selected.
5. Open the file on the older Office workstation.
6. Confirm IDs retain leading zeros, detail hours are correct, and every employee appears in the totals section.
7. Print Preview and confirm landscape layout and the page-number footer.
8. Export the same range as `.xlsx` on a modern computer and compare totals.
9. Export as `.csv` and confirm it opens if the older workstation still rejects `.xls`.

If `.xls` and `.csv` are both unrecognized, the likely problem is the Office installation, Windows file associations, or file transfer—not the TimeKeeper workbook serializer.

## Format limitation

BIFF8 `.xls` supports at most 65,536 worksheet rows. TimeKeeper detects an oversized legacy report and directs the administrator to `.xlsx` or `.csv` instead. This limit is not expected to affect the intended dozen-employee deployment.

## References

- Microsoft Support: https://support.microsoft.com/en-us/excel/file-formats-that-are-supported-in-excel
- Microsoft Support: https://support.microsoft.com/en-us/excel/save-an-excel-workbook-for-compatibility-with-earlier-versions-of-excel
- NPOI project: https://github.com/nissl-lab/npoi
- NPOI 2.7.6 package: https://www.nuget.org/packages/NPOI/2.7.6
