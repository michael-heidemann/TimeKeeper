using Microsoft.Data.Sqlite;

namespace TimeKeeper;

internal static class Database
{
    private static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TimeKeeper");
    private static readonly string DatabasePath = Path.Combine(DirectoryPath, "timekeeper.db");
    private static string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = DatabasePath,
        Mode = SqliteOpenMode.ReadWriteCreate,
        Cache = SqliteCacheMode.Shared,
        ForeignKeys = true,
        DefaultTimeout = 10
    }.ToString();

    public static void Initialize()
    {
        Directory.CreateDirectory(DirectoryPath);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode=WAL;
            PRAGMA foreign_keys=ON;
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                EmployeeNumber TEXT NOT NULL UNIQUE,
                DisplayName TEXT NOT NULL,
                Role TEXT NOT NULL CHECK(Role IN ('Administrator','Employee')),
                PasswordHash TEXT NOT NULL,
                PasswordSalt TEXT NOT NULL,
                PasswordIterations INTEGER NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                CreatedUtc TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS TimeEntries (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                ClockInUtc TEXT NOT NULL,
                ClockOutUtc TEXT NULL,
                FOREIGN KEY(UserId) REFERENCES Users(Id)
            );
            CREATE UNIQUE INDEX IF NOT EXISTS UX_TimeEntries_OneOpenShift
                ON TimeEntries(UserId) WHERE ClockOutUtc IS NULL;
            CREATE TABLE IF NOT EXISTS AuditEvents (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ActorUserId INTEGER NULL,
                Action TEXT NOT NULL,
                Details TEXT NOT NULL,
                CreatedUtc TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();
    }

    public static bool AdministratorExists()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM Users WHERE Role='Administrator');";
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public static void CreateAdministrator(string password)
    {
        if (AdministratorExists()) throw new InvalidOperationException("An administrator already exists.");
        var credentials = PasswordHasher.Hash(password);
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        Execute(connection, transaction,
            "INSERT INTO Users(EmployeeNumber,DisplayName,Role,PasswordHash,PasswordSalt,PasswordIterations,CreatedUtc) VALUES('ADMIN','Administrator','Administrator',$hash,$salt,$iterations,$now);",
            ("$hash", credentials.Hash), ("$salt", credentials.Salt), ("$iterations", credentials.Iterations), ("$now", UtcText(DateTime.UtcNow)));
        Execute(connection, transaction,
            "INSERT INTO AuditEvents(Action,Details,CreatedUtc) VALUES('AdministratorCreated','Initial administrator account created',$now);",
            ("$now", UtcText(DateTime.UtcNow)));
        transaction.Commit();
    }

    public static UserRecord? Authenticate(string login, string password)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id,EmployeeNumber,DisplayName,Role,IsActive,PasswordHash,PasswordSalt,PasswordIterations FROM Users WHERE EmployeeNumber=$login COLLATE NOCASE;";
        command.Parameters.AddWithValue("$login", login.Trim());
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        var user = new UserRecord(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
            reader.GetBoolean(4), reader.GetString(5), reader.GetString(6), reader.GetInt32(7));
        return user.IsActive && PasswordHasher.Verify(password, user.PasswordHash, user.PasswordSalt, user.PasswordIterations) ? user : null;
    }

    public static bool IsClockedIn(long userId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM TimeEntries WHERE UserId=$id AND ClockOutUtc IS NULL);";
        command.Parameters.AddWithValue("$id", userId);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public static void ToggleClock(long userId)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction(System.Data.IsolationLevel.Serializable);
        using var check = connection.CreateCommand();
        check.Transaction = transaction;
        check.CommandText = "SELECT Id FROM TimeEntries WHERE UserId=$id AND ClockOutUtc IS NULL LIMIT 1;";
        check.Parameters.AddWithValue("$id", userId);
        var openId = check.ExecuteScalar();
        var now = UtcText(DateTime.UtcNow);
        if (openId is null)
        {
            Execute(connection, transaction, "INSERT INTO TimeEntries(UserId,ClockInUtc) VALUES($id,$now);", ("$id", userId), ("$now", now));
            Audit(connection, transaction, userId, "ClockIn", "Employee clocked in");
        }
        else
        {
            Execute(connection, transaction, "UPDATE TimeEntries SET ClockOutUtc=$now WHERE Id=$entryId AND ClockOutUtc IS NULL;", ("$now", now), ("$entryId", Convert.ToInt64(openId)));
            Audit(connection, transaction, userId, "ClockOut", "Employee clocked out");
        }
        transaction.Commit();
    }

    public static List<EmployeeRow> GetEmployees()
    {
        var result = new List<EmployeeRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT u.Id,u.EmployeeNumber,u.DisplayName,u.IsActive,
                   CASE WHEN EXISTS(SELECT 1 FROM TimeEntries t WHERE t.UserId=u.Id AND t.ClockOutUtc IS NULL) THEN 'Clocked In' ELSE 'Clocked Out' END
            FROM Users u WHERE u.Role='Employee' ORDER BY CAST(u.EmployeeNumber AS INTEGER);
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read()) result.Add(new EmployeeRow(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetBoolean(3), reader.GetString(4)));
        return result;
    }

    public static string CreateEmployee(string name, string password, long adminId)
    {
        var credentials = PasswordHasher.Hash(password);
        using var connection = Open();
        using var transaction = connection.BeginTransaction(System.Data.IsolationLevel.Serializable);
        using var next = connection.CreateCommand();
        next.Transaction = transaction;
        next.CommandText = "SELECT COALESCE(MAX(CAST(EmployeeNumber AS INTEGER)),0)+1 FROM Users WHERE Role='Employee';";
        var number = Convert.ToInt32(next.ExecuteScalar()).ToString("D3");
        Execute(connection, transaction,
            "INSERT INTO Users(EmployeeNumber,DisplayName,Role,PasswordHash,PasswordSalt,PasswordIterations,CreatedUtc) VALUES($number,$name,'Employee',$hash,$salt,$iterations,$now);",
            ("$number", number), ("$name", name.Trim()), ("$hash", credentials.Hash), ("$salt", credentials.Salt),
            ("$iterations", credentials.Iterations), ("$now", UtcText(DateTime.UtcNow)));
        Audit(connection, transaction, adminId, "EmployeeCreated", $"Employee {number} ({name.Trim()}) created");
        transaction.Commit();
        return number;
    }

    public static void SetEmployeeActive(long employeeId, bool isActive, long adminId)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        if (!isActive)
        {
            using var check = connection.CreateCommand();
            check.Transaction = transaction;
            check.CommandText = "SELECT EXISTS(SELECT 1 FROM TimeEntries WHERE UserId=$id AND ClockOutUtc IS NULL);";
            check.Parameters.AddWithValue("$id", employeeId);
            if (Convert.ToInt32(check.ExecuteScalar()) == 1) throw new InvalidOperationException("Clock the employee out before deactivating the account.");
        }
        Execute(connection, transaction, "UPDATE Users SET IsActive=$active WHERE Id=$id AND Role='Employee';", ("$active", isActive ? 1 : 0), ("$id", employeeId));
        Audit(connection, transaction, adminId, isActive ? "EmployeeActivated" : "EmployeeDeactivated", $"Employee database ID {employeeId}");
        transaction.Commit();
    }

    public static void ResetPassword(long employeeId, string password, long adminId)
    {
        var credentials = PasswordHasher.Hash(password);
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        Execute(connection, transaction, "UPDATE Users SET PasswordHash=$hash,PasswordSalt=$salt,PasswordIterations=$iterations WHERE Id=$id AND Role='Employee';",
            ("$hash", credentials.Hash), ("$salt", credentials.Salt), ("$iterations", credentials.Iterations), ("$id", employeeId));
        Audit(connection, transaction, adminId, "PasswordReset", $"Password reset for employee database ID {employeeId}");
        transaction.Commit();
    }

    public static List<ReportRow> GetReport(DateTime startLocal, DateTime endLocalInclusive)
    {
        var startUtc = startLocal.Date.ToUniversalTime();
        var endUtc = endLocalInclusive.Date.AddDays(1).ToUniversalTime();
        var result = new List<ReportRow>();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT u.EmployeeNumber,u.DisplayName,t.ClockInUtc,t.ClockOutUtc
            FROM TimeEntries t JOIN Users u ON u.Id=t.UserId
            WHERE t.ClockOutUtc IS NOT NULL AND t.ClockInUtc < $end AND t.ClockOutUtc >= $start
            ORDER BY CAST(u.EmployeeNumber AS INTEGER),t.ClockInUtc;
            """;
        command.Parameters.AddWithValue("$start", UtcText(startUtc));
        command.Parameters.AddWithValue("$end", UtcText(endUtc));
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var rawIn = ParseUtc(reader.GetString(2));
            var rawOut = ParseUtc(reader.GetString(3));
            var effectiveIn = rawIn < startUtc ? startUtc : rawIn;
            var effectiveOut = rawOut > endUtc ? endUtc : rawOut;
            result.Add(new ReportRow(reader.GetString(0), reader.GetString(1), rawIn.ToLocalTime(), rawOut.ToLocalTime(),
                Math.Round((decimal)(effectiveOut - effectiveIn).TotalHours, 2)));
        }
        return result;
    }

    private static SqliteConnection Open()
    {
        var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    private static void Audit(SqliteConnection connection, SqliteTransaction transaction, long actor, string action, string details) =>
        Execute(connection, transaction, "INSERT INTO AuditEvents(ActorUserId,Action,Details,CreatedUtc) VALUES($actor,$action,$details,$now);",
            ("$actor", actor), ("$action", action), ("$details", details), ("$now", UtcText(DateTime.UtcNow)));

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        command.ExecuteNonQuery();
    }

    private static string UtcText(DateTime value) => value.ToUniversalTime().ToString("O");
    private static DateTime ParseUtc(string value) => DateTime.Parse(value, null, System.Globalization.DateTimeStyles.RoundtripKind).ToUniversalTime();
}
