namespace TimeKeeper;

internal sealed record UserRecord(long Id, string EmployeeNumber, string DisplayName, string Role, bool IsActive,
    string PasswordHash, string PasswordSalt, int PasswordIterations);

internal sealed record EmployeeRow(long Id, string EmployeeNumber, string DisplayName, bool IsActive, string Status);

internal sealed record ReportRow(string EmployeeNumber, string EmployeeName, DateTime ClockInLocal,
    DateTime ClockOutLocal, decimal Hours);
