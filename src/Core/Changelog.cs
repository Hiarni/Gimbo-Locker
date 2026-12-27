using System.Text.RegularExpressions;

namespace GimboLocker;

public sealed record ChangelogFix(string Area, string Text);

public sealed record ChangelogEntry(string Version, string[] Points, ChangelogFix[] Fixes)
{
    public string Teaser => Points.Length > 0 ? Points[0] : "";
    public bool HasFixes => Fixes.Length > 0;
    public string FixesTitle => Fixes.Length == 1 ? L.T("1 Fehlerbehebung", "1 fix") : L.T($"{Fixes.Length} Fehlerbehebungen", $"{Fixes.Length} fixes");
}

/// <summary>Reads CHANGELOG(.en).md (embedded, so it works offline) and the main points of release notes.</summary>
public static partial class Changelog
{
    public static List<ChangelogEntry> Embedded()
    {
        using var s = typeof(Changelog).Assembly.GetManifestResourceStream(L.German ? "changelog.de" : "changelog.en");
        if (s is null) return [];
        using var r = new StreamReader(s);
        return Parse(r.ReadToEnd());
    }

    public static List<ChangelogEntry> Parse(string markdown)
    {
        var entries = new List<ChangelogEntry>();
        string? version = null;
        List<string> points = [];
        List<ChangelogFix> fixes = [];
        foreach (var raw in markdown.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith("## ", StringComparison.Ordinal)) { Flush(); version = line[3..].Trim(); }
            else if (version is null) continue;
            else if (line.StartsWith("- ", StringComparison.Ordinal)) points.Add(Clean(line[2..]));
            // fix rows: "| <picture>…alt="area"…</picture> | text |"; head and separator rows have no badge
            else if (FixRow().Match(line) is { Success: true } row) fixes.Add(new ChangelogFix(row.Groups["area"].Value, Clean(row.Groups["text"].Value)));
        }
        Flush();
        return entries;

        void Flush()
        {
            if (version is not null) entries.Add(new ChangelogEntry(version, [.. points], [.. fixes]));
            points = [];
            fixes = [];
        }
    }

    /// <summary>Main points from the release notes, German or English part.</summary>
    public static string[] ReleasePoints(string? notes, bool german)
    {
        var (wanted, other) = german ? ("Deutsch", "English") : ("English", "Deutsch");
        var part = Regex.Match(notes ?? "", $@"^#+[^\r\n]*\b{wanted}\b[^\r\n]*\r?\n(?<t>.*?)(?=^#+[^\r\n]*\b{other}\b|\z)", RegexOptions.Singleline | RegexOptions.Multiline);
        return !part.Success ? [] :
            [.. part.Groups["t"].Value.Split('\n').Where(l => l.StartsWith("- ", StringComparison.Ordinal) || l.StartsWith("* ", StringComparison.Ordinal)).Select(l => Clean(l[2..]))];
    }

    static string Clean(string line) => Regex.Replace(line, @"\[([^\]]+)\]\([^)]*\)", "$1").Replace("**", "").Replace("`", "").Trim();

    [GeneratedRegex(@"^\|\s*<picture>.*?alt=""(?<area>[^""]*)"".*?</picture>\s*\|(?<text>.*)\|\s*$")]
    private static partial Regex FixRow();
}
