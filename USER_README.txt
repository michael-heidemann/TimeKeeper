TIMEKEEPER EMPLOYEE TIME CLOCK
==============================

Version 1.2.0

OVERVIEW
--------
TimeKeeper is a local Windows desktop application used by employees to record
the beginning and end of their shifts. Managers use the administrator account
to create employee accounts, manage access, review completed shifts, and export
date-range reports to formatted Excel workbooks.

SYSTEM REQUIREMENTS
-------------------
- 32-bit or 64-bit Windows 10 or Windows 11
- Approximately 250 MB of available disk space
- Microsoft Excel or another compatible spreadsheet application is needed only
  to open and print exported reports
- Excel 97-2003 .xls is the default report format for older Office versions
- No separate .NET or SQLite installation is required

INSTALLATION
------------
1. Close any existing TimeKeeper window.
2. Right-click the TimeKeeper setup file and select "Run as administrator."
3. Approve the Windows User Account Control prompt.
4. Accept the default installation directory unless your administrator has
   instructed otherwise.
5. Select whether to create a desktop shortcut.
6. Complete setup and launch TimeKeeper.

The installer automatically chooses the correct 32-bit or 64-bit application.

FIRST-RUN ADMINISTRATOR SETUP
-----------------------------
On the first launch, create an administrator password containing at least eight
characters. Store this password securely.

Administrator employee ID: ADMIN

Only the administrator can create employees, activate or deactivate employee
accounts, reset employee passwords, run reports, and export records.

EMPLOYEE CLOCK-IN AND CLOCK-OUT
-------------------------------
1. Enter the assigned employee ID, such as 001.
2. Enter the employee password.
3. Select Log In.
4. Review the displayed CLOCK IN or CLOCK OUT action and current time.
5. Select Yes to record the action.
6. Verify that the success message appears.

An employee cannot have more than one open shift. Logging in while clocked in
offers CLOCK OUT; logging in while clocked out offers CLOCK IN.

ADMINISTRATOR REPORTING
-----------------------
1. Log in using employee ID ADMIN.
2. Open the Reports tab.
3. Select the start and end dates.
4. Select Run Report.
5. Review the completed shifts and calculated hours.
6. Select Export Report and choose a secure save location.
7. Keep the default Excel 97-2003 (*.xls) format for older Office versions.
   Select .xlsx for Excel 2007 or newer, or .csv as a basic compatibility
   fallback if the computer still cannot open either workbook format.

Export Report automatically refreshes the report using the selected dates before
creating the file. Both .xls and .xlsx workbooks include completed-shift details,
total hours by employee, preserved leading zeros in employee IDs, print
formatting, and page numbering. CSV contains the same report data and totals but
does not support workbook formatting or print layout.

Only completed shifts appear in reports. A shift is not included until the
employee clocks out.

DATA STORAGE AND BACKUP
-----------------------
TimeKeeper stores its database under the Windows account that runs the program:

%LOCALAPPDATA%\TimeKeeper\timekeeper.db

All employees must use TimeKeeper through the same dedicated Windows account.
Using different Windows accounts creates separate local data locations.

To create a manual backup:
1. Close TimeKeeper.
2. Confirm TimeKeeper.exe is not running in Task Manager.
3. Press Windows+R and enter: %LOCALAPPDATA%\TimeKeeper
4. Copy the entire TimeKeeper folder to a secured backup location.

Time records and password hashes are sensitive employment data. Restrict access
to the database, exported reports, and backups.

UPDATES
-------
1. Close TimeKeeper.
2. Back up the TimeKeeper data folder.
3. Run the newer setup file as administrator.
4. Install it over the existing application.
5. Launch TimeKeeper and verify existing employees and records.

Application updates preserve the database because it is stored separately from
the installation directory.

UNINSTALLATION
--------------
TimeKeeper can be removed from Windows Settings > Apps > Installed apps.
Uninstalling the application intentionally leaves the TimeKeeper database in
%LOCALAPPDATA%. This protects records from accidental deletion. A qualified
administrator should remove that data manually only after a verified backup and
explicit authorization to permanently destroy the records.

SUPPORT
-------
For password resets, employee account changes, missing time entries, reporting
questions, or technical support, contact the manager or organization that
provided this installation.
