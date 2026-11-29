namespace YTFenster;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Kommandozeilenargumente werden bewusst nicht ausgewertet.
        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "YTFenster");

        AppLog.Init(dataDir);
        AppLog.Write("START",
            $"YT-Fenster {Application.ProductVersion} (Phase 1), " +
            $"Windows {Environment.OSVersion.Version}, exe {Environment.ProcessPath}");

        Application.ThreadException += (_, e) =>
            AppLog.Write("FEHLER", "unbehandelt: " + e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            AppLog.Write("FEHLER", "unbehandelt: " + e.ExceptionObject);

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(dataDir));

        AppLog.Write("ENDE", "beendet");
    }
}
