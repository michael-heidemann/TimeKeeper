# TimeKeeper 1.1.0

## Added

- Native Excel `.xlsx` report export using ClosedXML.
- Automatic report refresh immediately before every Excel export.
- Detailed completed-shift table with employee ID, employee name, clock-in, clock-out, and hours.
- Employee summary table with total hours for the selected date range.
- Employee IDs stored as worksheet text so leading zeros such as `005` are preserved.
- Bold, colored table headers.
- Thin internal cell borders and thick table outlines.
- Automatic column-width adjustment with practical maximum widths.
- Landscape print layout fitted to one page wide.
- Repeating detail headings on printed continuation pages.
- Centered `Page x of y` print footer.
- GitHub publishing and `.vs` index-recovery guide.

## Changed

- The administrator button is now **Export Excel** instead of **Export CSV**.
- Export always reloads records using the selected start and end dates, preventing stale report data.
- The end-user guide now documents formatted Excel reporting.

## Upgrade

1. Close TimeKeeper.
2. Back up `%LOCALAPPDATA%\TimeKeeper`.
3. Build or obtain `TimeKeeper-Setup-1.1.0-Windows.exe`.
4. Run the installer as administrator over version 1.0.0.
5. Launch TimeKeeper and confirm existing employee and time records.
6. Export and inspect a test workbook before operational use.

No database schema changes are included. Existing employee accounts and time records are preserved.
