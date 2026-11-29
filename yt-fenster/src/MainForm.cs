using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace YTFenster;

/// <summary>
/// Phase 1 (Machbarkeitstest): ein Fenster mit WebView2, ohne Sperren und
/// ohne Härtung. Lädt die Google-Anmeldung mit Weiterleitung zu YouTube
/// und protokolliert, was dabei passiert.
/// </summary>
internal sealed class MainForm : Form
{
    /// <summary>
    /// Entspricht dem Anmelde-Link, den youtube.com selbst verwendet:
    /// Google-Anmeldung für den Dienst "youtube", danach über
    /// youtube.com/signin zurück zur YouTube-Startseite.
    /// </summary>
    private static readonly string StartUrl = BuildStartUrl();

    /// <summary>Für diese Adressen protokolliert die App die Cookie-Namen.</summary>
    private static readonly string[] CookieProbeUrls =
        ["https://accounts.google.com/", "https://www.youtube.com/"];

    private readonly string _dataDir;
    private readonly WebView2 _web = new() { Dock = DockStyle.Fill };
    private string _lastCookieSnapshot = "";

    public MainForm(string dataDir)
    {
        _dataDir = dataDir;
        Text = "YT-Fenster (Phase-1-Test)";
        WindowState = FormWindowState.Maximized;
        Controls.Add(_web);
        Load += OnLoad;
    }

    private static string BuildStartUrl()
    {
        const string home = "https://www.youtube.com/";
        var signin = "https://www.youtube.com/signin?action_handle_signin=true&app=desktop&next="
            + Uri.EscapeDataString(home);
        return "https://accounts.google.com/ServiceLogin?service=youtube&uilel=3&passive=true&continue="
            + Uri.EscapeDataString(signin);
    }

    private async void OnLoad(object? sender, EventArgs e)
    {
        try
        {
            await InitWebViewAsync();
        }
        catch (WebView2RuntimeNotFoundException ex)
        {
            AppLog.Write("FEHLER", "WebView2-Runtime nicht gefunden: " + ex.Message);
            MessageBox.Show(this,
                "Die Microsoft Edge WebView2-Runtime wurde nicht gefunden.\n\n" +
                "Sie gehört bei Windows 11 normalerweise zum System.",
                "YT-Fenster", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
        catch (Exception ex)
        {
            AppLog.Write("FEHLER", "Initialisierung fehlgeschlagen: " + ex);
            MessageBox.Show(this,
                "YT-Fenster konnte nicht starten:\n\n" + ex.Message +
                "\n\nDetails im Log:\n" + AppLog.FilePath,
                "YT-Fenster", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
    }

    private async Task InitWebViewAsync()
    {
        // WebView2Loader.dll liegt neben der exe (siehe .csproj). Den Ordner
        // explizit setzen, damit der Loader nur von dort geladen wird.
        CoreWebView2Environment.SetLoaderDllFolderPath(AppContext.BaseDirectory);
        AppLog.Write("RUNTIME", "installierte WebView2-Runtime "
            + CoreWebView2Environment.GetAvailableBrowserVersionString(null));

        var env = await CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null, userDataFolder: _dataDir);
        await _web.EnsureCoreWebView2Async(env);
        var core = _web.CoreWebView2;

        AppLog.Write("RUNTIME", "Browser-Version " + env.BrowserVersionString);
        AppLog.Write("RUNTIME", "User-Agent (unverändert) " + core.Settings.UserAgent);
        AppLog.Write("RUNTIME", "Benutzerdaten " + _dataDir);

        core.NavigationStarting += OnNavigationStarting;
        core.NavigationCompleted += OnNavigationCompleted;
        core.SourceChanged += OnSourceChanged;
        core.NewWindowRequested += OnNewWindowRequested;
        core.ProcessFailed += OnProcessFailed;

        await LogCookiesAsync("beim Start");
        AppLog.Write("START", "lade " + AppLog.Url(StartUrl));
        core.Navigate(StartUrl);
    }

    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        var notes = new List<string>();
        if (e.IsRedirected)
        {
            notes.Add("Weiterleitung");
        }

        if (e.IsUserInitiated)
        {
            notes.Add("vom Nutzer");
        }

        AddPhase2Note(notes, e.Uri);
        AppLog.Write("NAV", $"#{e.NavigationId} {AppLog.Url(e.Uri)}{Format(notes)}");
    }

    private async void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        try
        {
            var core = _web.CoreWebView2;
            var url = AppLog.Url(core.Source);
            var title = TitleForLog(core);
            if (e.IsSuccess)
            {
                AppLog.Write("NAV-OK", $"#{e.NavigationId} HTTP {e.HttpStatusCode} {url}{title}");
            }
            else
            {
                AppLog.Write("NAV-FEHLER",
                    $"#{e.NavigationId} {e.WebErrorStatus}, HTTP {e.HttpStatusCode}, {url}{title}");
            }

            await LogCookiesAsync($"nach #{e.NavigationId}");
        }
        catch (Exception ex)
        {
            AppLog.Write("FEHLER", "NavigationCompleted: " + ex.Message);
        }
    }

    private void OnSourceChanged(object? sender, CoreWebView2SourceChangedEventArgs e)
    {
        // Neue Dokumente sind schon über NAV erfasst. Hier nur In-Page-
        // Navigationen (History-API), wie YouTube sie beim Klick auf ein
        // Video verwendet: Dafür feuert kein NavigationStarting.
        if (e.IsNewDocument)
        {
            return;
        }

        var source = _web.CoreWebView2.Source;
        var notes = new List<string>();
        AddPhase2Note(notes, source);
        AppLog.Write("SPA", AppLog.Url(source) + Format(notes));
    }

    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        // Phase 1: Standardverhalten von WebView2 (eigenes Popup-Fenster),
        // nur protokollieren.
        var notes = new List<string> { e.IsUserInitiated ? "vom Nutzer" : "per Skript" };
        AddPhase2Note(notes, e.Uri);
        AppLog.Write("POPUP", AppLog.Url(e.Uri) + Format(notes));
    }

    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        AppLog.Write("PROZESS",
            $"{e.ProcessFailedKind}, Grund {e.Reason}, Exit-Code {e.ExitCode}, {e.ProcessDescription}");
    }

    /// <summary>
    /// Protokolliert die Namen (nie die Werte) der Cookies, die an Google und
    /// YouTube gesendet würden, sobald sich die Menge der Namen ändert.
    /// Grundlage für die Wahl des Sitzungskriteriums in Phase 2.
    /// </summary>
    private async Task LogCookiesAsync(string when)
    {
        var manager = _web.CoreWebView2?.CookieManager;
        if (manager is null)
        {
            return;
        }

        var parts = new List<string>();
        foreach (var url in CookieProbeUrls)
        {
            var cookies = await manager.GetCookiesAsync(url);
            var names = cookies
                .Select(c => c.IsSession ? $"{c.Name}@{c.Domain}(Sitzung)" : $"{c.Name}@{c.Domain}")
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToList();
            var list = names.Count == 0 ? "(keine)" : string.Join(" ", names);
            parts.Add($"{new Uri(url).Host}: {list}");
        }

        var snapshot = string.Join(" | ", parts);
        if (snapshot == _lastCookieSnapshot)
        {
            return;
        }

        _lastCookieSnapshot = snapshot;
        AppLog.Write("COOKIES", $"({when}) {snapshot}");
    }

    /// <summary>
    /// Seitentitel nur für Nicht-YouTube-Seiten (Fehlermeldungen von Google
    /// stehen oft im Titel). YouTube-Titel wären Videotitel und bleiben draußen.
    /// </summary>
    private static string TitleForLog(CoreWebView2 core)
    {
        if (!Uri.TryCreate(core.Source, UriKind.Absolute, out var u)
            || u.Host == "youtube.com"
            || u.Host.EndsWith(".youtube.com", StringComparison.Ordinal))
        {
            return "";
        }

        return string.IsNullOrWhiteSpace(core.DocumentTitle) ? "" : $" Titel \"{core.DocumentTitle}\"";
    }

    private static void AddPhase2Note(List<string> notes, string? uri)
    {
        var reason = HostPolicy.WouldBlock(uri);
        if (reason is not null)
        {
            notes.Add("PHASE 2 WÜRDE BLOCKIEREN: " + reason);
        }
    }

    private static string Format(List<string> notes) =>
        notes.Count == 0 ? "" : " [" + string.Join("; ", notes) + "]";
}
