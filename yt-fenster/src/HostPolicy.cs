namespace YTFenster;

/// <summary>
/// Vorgesehene Host-Liste für die Navigationssperre in Phase 2, fest
/// einkompiliert. In Phase 1 wird nichts blockiert: Die Liste dient nur
/// dazu, im Log zu markieren, welche Top-Level-Navigationen die Sperre
/// später treffen würde. Aus diesen Markierungen ergibt sich, ob die
/// Anmeldung oder die Elternzustimmung weitere Hosts braucht.
/// </summary>
internal static class HostPolicy
{
    /// <summary>Diese Domains samt allen Subdomains.</summary>
    private static readonly string[] DomainsWithSubdomains = ["youtube.com", "youtu.be"];

    /// <summary>Nur genau diese Hosts (Anmeldung, Einwilligung).</summary>
    private static readonly string[] ExactHosts = ["accounts.google.com", "consent.google.com"];

    /// <summary>
    /// Liefert null, wenn die Navigation nach der Phase-2-Liste erlaubt
    /// wäre, sonst den Grund, warum sie blockiert würde.
    /// </summary>
    public static string? WouldBlock(string? uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var u))
        {
            return "keine gültige URL";
        }

        if (u.Scheme != Uri.UriSchemeHttps)
        {
            return "Schema " + u.Scheme;
        }

        if (!u.IsDefaultPort)
        {
            return "Port " + u.Port;
        }

        // Uri.Host ist bereits kleingeschrieben.
        var host = u.Host;

        if (IsYouTubeHost(host))
        {
            // Ausgehende Links aus YouTube laufen über youtube.com/redirect.
            return u.AbsolutePath.StartsWith("/redirect", StringComparison.OrdinalIgnoreCase)
                ? "youtube.com/redirect (externer Link)"
                : null;
        }

        return ExactHosts.Contains(host) ? null : "Host nicht auf der Liste";
    }

    private static bool IsYouTubeHost(string host) =>
        DomainsWithSubdomains.Any(d => host == d || host.EndsWith("." + d, StringComparison.Ordinal));
}
