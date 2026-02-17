namespace DiscordRichPresenceMonitor;

static class Program
{
    private static Mutex? _mutex;

    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // マルチインスタンス防止
        const string mutexName = "NovelGameDiscordRichPresence_SingleInstance";
        _mutex = new Mutex(true, mutexName, out bool createdNew);

        if (!createdNew)
        {
            MessageBox.Show(
                "NovelGameDiscordRichPresenceは既に起動しています。",
                "多重起動エラー",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );
            return;
        }

        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());

        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
    }
}
