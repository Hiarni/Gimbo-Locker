using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GimboLocker;

/// <param name="Signed">the checksum is signed with the Gimbo key; only then the package is installed</param>
sealed record AppPackage(Uri Url, string? Sha256, bool Signed);

/// <param name="Zip">portable version (only the EXE)</param>
/// <param name="Setup">installed version: brings the DLLs that lie next to the EXE</param>
sealed record AppRelease(Version Version, AppPackage? Zip, AppPackage? Setup, string? Notes)
{
    public string[] News => Changelog.ReleasePoints(Notes, L.German);
    public string VersionText => Version.ToString(3);
}

/// <summary>Update from the GitHub releases: checksum, signature and version are checked before anything is replaced.</summary>
static partial class AppUpdate
{
    const string Repo = "Hiarni/Gimbo-Locker";
    public const string ExeName = "GimboLocker.exe";
    const string SetupPrefix = "Gimbo-Locker-Setup-";
    // public Gimbo release key (ECDSA P-256); the private key stays on the maintainer's PC
    internal const string ReleasePublicKey =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEY17IkfehibhVpfmGC4h0kt1b6QXaCzVynZzdr0Ibz7iSvvnkT+8VSGMuR5zUBccxXTsyIMCxtP+lw90BXVDVWg==";

    [GeneratedRegex(@"v?(?<v>\d+\.\d+(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex VersionRx();

    public static Version? ParseVersion(string? text)
    {
        var m = VersionRx().Match(text ?? "");
        return m.Success && Version.TryParse(m.Groups["v"].Value, out var v) ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : null;
    }

    public static HttpClient CreateClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("GimboLocker");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }

    public static async Task<AppRelease?> CheckAsync(HttpClient http)
    {
        using var resp = await http.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest");
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        resp.EnsureSuccessStatusCode();
        return Parse(await resp.Content.ReadAsStringAsync());
    }

    public static AppRelease? Parse(string json, string publicKey = ReleasePublicKey)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.TryGetProperty("draft", out var d) && d.ValueKind == JsonValueKind.True) return null;
        if (root.TryGetProperty("prerelease", out var p) && p.ValueKind == JsonValueKind.True) return null;
        var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
        var notes = root.TryGetProperty("body", out var b) ? b.GetString() : null;
        var version = ParseVersion(tag);
        if (version is null || !root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
        AppPackage? zip = null, setup = null;
        foreach (var a in assets.EnumerateArray())
        {
            var name = a.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            bool isZip = name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
            bool isSetup = name.StartsWith(SetupPrefix, StringComparison.OrdinalIgnoreCase) && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
            if (!isZip && !isSetup) continue;
            var url = a.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) continue;
            var digest = a.TryGetProperty("digest", out var g) ? g.GetString() : null;
            var sha = digest is not null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..].ToLowerInvariant() : null;
            // the signature counts only for a package of exactly this version (an old signed package is no new one)
            var package = new AppPackage(uri, sha, sha is not null && name.Contains("-" + tag, StringComparison.OrdinalIgnoreCase) && IsSigned(notes, name, sha, publicKey));
            if (isZip) zip ??= package; else setup ??= package;
        }
        return zip is null && setup is null ? null : new AppRelease(version, zip, setup, notes);
    }

    /// <summary>The notes end with a hidden block, one line per package "&lt;name&gt; &lt;base64&gt;", signed over "&lt;name&gt;\n&lt;sha256&gt;".</summary>
    internal static bool IsSigned(string? notes, string assetName, string sha256, string publicKey = ReleasePublicKey)
    {
        if (string.IsNullOrEmpty(notes)) return false;
        var m = Regex.Match(notes, $@"^{Regex.Escape(assetName)} ([A-Za-z0-9+/]+={{0,2}})\s*$", RegexOptions.Multiline);
        if (!m.Success) return false;
        try
        {
            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
            return key.VerifyData(System.Text.Encoding.UTF8.GetBytes($"{assetName}\n{sha256.ToLowerInvariant()}"),
                Convert.FromBase64String(m.Groups[1].Value), HashAlgorithmName.SHA256);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            return false;
        }
    }

    /// <summary>Inno Setup puts its uninstaller next to the EXE.</summary>
    public static bool IsInstalled(string exePath) => File.Exists(Path.Combine(Path.GetDirectoryName(exePath)!, "unins000.exe"));

    /// <summary>
    /// Installed, but without the DLLs next to the EXE: versions up to 1.2.3 put the portable EXE into the program folder. It unpacks its DLLs
    /// to %TEMP%, which a program with admin rights should not load from, so the setup of the same version is fetched once.
    /// </summary>
    public static bool NeedsSetup(string exePath) => IsInstalled(exePath) && !File.Exists(Path.Combine(Path.GetDirectoryName(exePath)!, "wpfgfx_cor3.dll"));

    /// <summary>Loads the portable update and puts the new EXE as "…exe.new" next to the running one.</summary>
    public static async Task<string> PrepareAsync(HttpClient http, AppRelease release, string exePath, IProgress<double> progress, CancellationToken ct)
    {
        var newExe = exePath + ".new";
        var download = await DownloadAsync(http, release.Zip, exePath, ".zip", progress, ct);
        try
        {
            DeleteFile(newExe);
            using (var zip = ZipFile.OpenRead(download))
            {
                var entry = zip.Entries.FirstOrDefault(e => e.Name.Equals(ExeName, StringComparison.OrdinalIgnoreCase))
                            ?? throw new InvalidOperationException(L.T("Im Update fehlt das Programm.", "The update does not contain the program."));
                entry.ExtractToFile(newExe);
            }
            CheckVersion(newExe, release);
            return newExe;
        }
        catch
        {
            try { DeleteFile(newExe); } catch { }
            throw;
        }
        finally
        {
            try { DeleteFile(download); } catch { }
        }
    }

    /// <summary>Loads the setup into the program folder: only administrators can write there.</summary>
    public static async Task<string> PrepareSetupAsync(HttpClient http, AppRelease release, string exePath, IProgress<double> progress, CancellationToken ct)
    {
        var setup = await DownloadAsync(http, release.Setup, exePath, ".exe", progress, ct);
        try { CheckVersion(setup, release); return setup; }
        catch
        {
            try { DeleteFile(setup); } catch { }
            throw;
        }
    }

    /// <summary>The setup closes this program and starts the new version with --updated (see [Run] in GimboLocker.iss).</summary>
    public static void RunSetup(string setup)
    {
        using var p = Process.Start(new ProcessStartInfo(setup, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /AppUpdate=1") { UseShellExecute = false })
                      ?? throw new InvalidOperationException(L.T("Das Setup ließ sich nicht starten.", "The setup could not be started."));
    }

    static void CheckVersion(string exe, AppRelease release)
    {
        var info = FileVersionInfo.GetVersionInfo(exe);
        if (new FileInfo(exe).Length < 1_000_000 || (ParseVersion(info.ProductVersion) ?? ParseVersion(info.FileVersion)) is not { } v || v < release.Version)
            throw new InvalidOperationException(L.T($"Das Update hat nicht die erwartete Version {release.VersionText}. Es wurde nichts geändert.", $"The update does not have the expected version {release.VersionText}. Nothing was changed."));
    }

    static async Task<string> DownloadAsync(HttpClient http, AppPackage? package, string exePath, string extension, IProgress<double> progress, CancellationToken ct)
    {
        // without the Gimbo signature nothing is loaded: a hijacked GitHub account alone must not ship an update
        if (package is not { Signed: true, Sha256: { Length: 64 } expected })
            throw new InvalidOperationException(L.T("Dieses Update hat keine gültige Gimbo-Signatur und wird darum nicht installiert. Es wurde nichts geändert.", "This update has no valid Gimbo signature and is therefore not installed. Nothing was changed."));
        var file = Path.Combine(Path.GetDirectoryName(exePath)!, $".gimbo-update-{Guid.NewGuid().ToString("N")[..6]}{extension}");
        try
        {
            using (var resp = await http.GetAsync(package.Url, HttpCompletionOption.ResponseHeadersRead, ct))
            {
                resp.EnsureSuccessStatusCode();
                var total = resp.Content.Headers.ContentLength ?? -1;
                await using var src = await resp.Content.ReadAsStreamAsync(ct);
                await using var dst = File.Create(file);
                var buf = new byte[81920];
                long got = 0;
                int n;
                while ((n = await src.ReadAsync(buf, ct)) > 0)
                {
                    await dst.WriteAsync(buf.AsMemory(0, n), ct);
                    got += n;
                    if (total > 0) progress.Report((double)got / total);
                }
            }
            string actual;
            await using (var fs = File.OpenRead(file)) actual = Convert.ToHexString(await SHA256.HashDataAsync(fs, ct)).ToLowerInvariant();
            if (actual != expected)
                throw new InvalidOperationException(L.T("Das heruntergeladene Update ist beschädigt (Prüfsumme stimmt nicht). Es wurde nichts geändert.", "The downloaded update is damaged (checksum mismatch). Nothing was changed."));
            return file;
        }
        catch
        {
            try { DeleteFile(file); } catch { }
            throw;
        }
    }

    /// <summary>Swaps the running EXE for the new one (Windows allows renaming a running EXE).</summary>
    public static void Swap(string exePath, string newExe)
    {
        var old = exePath + ".old";
        DeleteFile(old);
        File.Move(exePath, old);
        try { File.Move(newExe, exePath); }
        catch { File.Move(old, exePath); throw; }
    }

    /// <summary>Starts the new EXE after <see cref="Swap"/>; if Windows refuses (e.g. a virus scanner), the old one comes back.</summary>
    public static void StartSwapped(string exePath)
    {
        try { Process.Start(new ProcessStartInfo(exePath, "--updated") { UseShellExecute = false })?.Dispose(); }
        catch
        {
            try
            {
                File.Move(exePath, exePath + ".new", true);
                File.Move(exePath + ".old", exePath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }   // the reason of the failed start counts
            throw;
        }
    }

    /// <summary>Leftovers of an update. A file still in use (the setup that just started this version) stays for the next time.</summary>
    public static void CleanupOld(string exePath)
    {
        try
        {
            foreach (var f in Directory.GetFiles(Path.GetDirectoryName(exePath)!, ".gimbo-update-*").Append(exePath + ".old").Append(exePath + ".new"))
                try { DeleteFile(f); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Run from the build folder or through dotnet.exe: replacing that file would break it.</summary>
    public static bool IsDevBuild(string exePath) =>
        Path.GetFileName(exePath).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase) ||
        exePath.Contains(@"\bin\Debug\", StringComparison.OrdinalIgnoreCase) || exePath.Contains(@"\bin\Release\", StringComparison.OrdinalIgnoreCase);

    static void DeleteFile(string file)
    {
        if (!File.Exists(file)) return;
        var a = File.GetAttributes(file);
        if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(file, a & ~FileAttributes.ReadOnly);
        File.Delete(file);
    }
}
