namespace TimeKeeper;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            AppLog.Initialize();
            Database.Initialize();
            using var login = new LoginForm();
            Application.Run(login);
        }
        catch (Exception ex)
        {
            AppLog.Error(ex);
            MessageBox.Show($"TimeKeeper could not start.\n\n{ex.Message}", "Startup Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
