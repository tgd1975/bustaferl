using System.Text;

namespace YTFenster;

/// <summary>
/// Einfaches Logfile unter %LOCALAPPDATA%\YTFenster\YTFenster.log.
/// Protokolliert werden Hosts, Pfade, Namen von Query-Parametern und
/// Cookie-Namen, aber keine Werte. Das Log enthält damit weder
/// Sitzungs-Cookies noch Suchbegriffe, Video-IDs aus ?v= oder
/// E-Mail-Adressen aus URL-Parametern.
/// </summary>
internal static class AppLog
{
    private const long MaxBytes = 2 * 1024 * 1024;
    private static readonly object Gate = new();
    private static string? _file;

    public static string? FilePath => _file;

    public static void Init(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            _file = Path.Combine(directory, "YTFenster.log");
            var info = new FileInfo(_file);
            if (info.Exists && info.Length > MaxBytes)
            {
                File.Move(_file, Path.Combine(directory, "YTFenster.old.log"), overwrite: true);
            }
        }
        catch (Exception)
        {
            // Ohne Log weiterlaufen: das Fenster ist wichtiger als das Protokoll.
        }
    }

    public static void Write(string category, string message)
    {
        if (_file is null)
        {
            return;
        }

        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}  {category,-10} {message}{Environment.NewLine}";
        lock (Gate)
        {
            try
            {
                File.AppendAllText(_file, line, Encoding.UTF8);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>
    /// URL ohne Query-Werte und Fragment, z. B.
    /// "https://www.youtube.com/watch?[v,list]".
    /// </summary>
    public static string Url(string? uri)
    {
        if (string.IsNullOrEmpty(uri))
        {
            return "(leer)";
        }

        if (!Uri.TryCreate(uri, UriKind.Absolute, out var u))
        {
            return "(keine gültige URL)";
        }

        if (u.Scheme == "about")
        {
            return uri.Length <= 64 ? uri : "about:(…)";
        }

        if (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps)
        {
            return u.Scheme + ":(…)";
        }

        var sb = new StringBuilder();
        sb.Append(u.Scheme).Append("://").Append(u.Host);
        if (!u.IsDefaultPort)
        {
            sb.Append(':').Append(u.Port);
        }

        sb.Append(u.AbsolutePath);

        var query = u.Query.TrimStart('?');
        if (query.Length > 0)
        {
            var names = query
                .Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Select(pair => pair.Split('=', 2)[0]);
            sb.Append("?[").Append(string.Join(",", names)).Append(']');
        }

        return sb.ToString();
    }
}
