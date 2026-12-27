using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace GimboLocker;

public enum LockState { Checking, Locked, Unlocked, Unknown }

public sealed record Volume(string Label, string Space);

/// <summary>What the interface needs from Windows; the demo and the self-test replace it.</summary>
public interface IDrives
{
    /// <summary>State of every BitLocker volume; Error is set when nothing could be read.</summary>
    Task<(Dictionary<string, LockState> States, string? Error)> ReadStates();
    Task<string> Lock(string drive);
    /// <summary>null = unlocked, otherwise the reason.</summary>
    Task<string?> Unlock(string drive, string password);
    /// <summary>All drives with a letter; null when the drive is not ready (locked, no medium).</summary>
    Task<Dictionary<string, Volume?>> ReadVolumes();
}

public sealed class BitLockerDrives : IDrives
{
    // language-independent: GetLockStatus gives 0 = unlocked, 1 = locked (the text of manage-bde -status is translated)
    public async Task<(Dictionary<string, LockState>, string?)> ReadStates()
    {
        var result = await Shell.PowerShell("Get-CimInstance -Namespace root/CIMV2/Security/MicrosoftVolumeEncryption -ClassName Win32_EncryptableVolume | " +
            "Where-Object DriveLetter | ForEach-Object { 'STATE:' + $_.DriveLetter + '=' + (Invoke-CimMethod -InputObject $_ -MethodName GetLockStatus).LockStatus }");
        var found = ParseStates(result.Output);
        return (found, found.Count == 0 ? Shell.Trim(result.Output) : null);
    }

    internal static Dictionary<string, LockState> ParseStates(string output) =>
        Regex.Matches(output, @"STATE:([A-Z]:)=(\d)").ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value == "1" ? LockState.Locked : LockState.Unlocked);

    public async Task<string> Lock(string drive) => Shell.Trim((await Shell.Run(Shell.System("manage-bde.exe"), $"-lock {drive} -ForceDismount")).Output);

    public async Task<string?> Unlock(string drive, string password)
    {
        // drive is validated by Store.NormalizeDrive; the password goes in as an environment variable (no quoting, no codepage)
        var result = await Shell.PowerShell(
            $"$v = Get-CimInstance -Namespace root/CIMV2/Security/MicrosoftVolumeEncryption -ClassName Win32_EncryptableVolume -Filter \"DriveLetter='{drive}'\"\n" +
            "if ($v) { 'RESULT:' + (Invoke-CimMethod -InputObject $v -MethodName UnlockWithPassphrase -Arguments @{ PassPhrase = $env:GL_PW }).ReturnValue } else { 'RESULT:no-volume' }",
            ("GL_PW", password));
        return UnlockError(result.Output);
    }

    internal static string? UnlockError(string output)
    {
        var m = Regex.Match(output, @"RESULT:(\S+)");
        if (!m.Success) return L.T("Entsperren fehlgeschlagen. ", "Unlocking failed. ") + Shell.Trim(output);
        return m.Groups[1].Value switch
        {
            "0" => null,
            "2150694951" => L.T("Kennwort falsch. Bitte erneut eingeben.", "Wrong password. Please try again."),   // 0x80310027 FVE_E_FAILED_AUTHENTICATION
            "2150694963" => L.T("Dieses Laufwerk hat keinen Kennwortschutz.", "This drive has no password protection."),        // 0x80310033 FVE_E_PROTECTOR_NOT_FOUND
            "no-volume" => L.T("Das Laufwerk ist nicht angeschlossen.", "The drive is not connected."),
            var code => L.T($"Entsperren fehlgeschlagen (Code {code}).", $"Unlocking failed (code {code})."),
        };
    }

    // off the UI thread: a sleeping disk answers only after seconds
    public Task<Dictionary<string, Volume?>> ReadVolumes() => Task.Run(() =>
    {
        var found = new Dictionary<string, Volume?>();
        foreach (var d in DriveInfo.GetDrives())
        {
            var key = Store.NormalizeDrive(d.Name.TrimEnd('\\'));
            if (key == "") continue;
            found[key] = null;
            try { if (d.IsReady) found[key] = new Volume(string.IsNullOrWhiteSpace(d.VolumeLabel) ? L.T("Lokales Laufwerk", "Local drive") : d.VolumeLabel, L.T($"{Size(d.AvailableFreeSpace)} frei von {Size(d.TotalSize)}", $"{Size(d.AvailableFreeSpace)} free of {Size(d.TotalSize)}")); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return found;
    });

    internal static string Size(long bytes)
    {
        double v = bytes / (1024.0 * 1024 * 1024);
        return v >= 1000 ? $"{v / 1024:0.#} TB" : v >= 10 ? $"{v:0} GB" : $"{v:0.#} GB";
    }
}

public static class Shell
{
    /// <summary>Full paths: a same-named EXE next to the app must never run as admin.</summary>
    public static string System(string file) => Path.Combine(Environment.SystemDirectory, file);

    /// <summary>A hanging program (WMI, a broken disk) must not block everything for ever.</summary>
    internal static int TimeoutMs = 120_000;

    // Windows programs write in the OEM code page; without a console .NET would guess another one
    static readonly Encoding Oem = OemEncoding();
    static Encoding OemEncoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding((int)GetOEMCP());
    }
    [DllImport("kernel32.dll")] static extern uint GetOEMCP();

    // only the modules of Windows: PowerShell looks into the user's folder first, and anyone can write there without administrator rights
    const string Modules = "$env:PSModulePath = \"$PSHOME\\Modules\"\n";

    // the script goes in through stdin and values as environment variables, so passwords never show up in a command line
    public static Task<(int ExitCode, string Output)> PowerShell(string script, params (string Name, string Value)[] env) =>
        Run(System(@"WindowsPowerShell\v1.0\powershell.exe"), "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command -", Modules + script + "\nexit\n", env);

    public static Task<(int ExitCode, string Output)> Run(string file, string args, string? input = null, params (string Name, string Value)[] env) => Task.Run(() =>
    {
        try
        {
            var psi = new ProcessStartInfo(file, args) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = input != null, StandardOutputEncoding = Oem, StandardErrorEncoding = Oem, CreateNoWindow = true };
            foreach (var (name, value) in env) psi.Environment[name] = value;
            using var p = Process.Start(psi)!;
            var (stdout, stderr) = (p.StandardOutput.ReadToEndAsync(), p.StandardError.ReadToEndAsync());   // both at once: a full pipe would block the program
            if (input != null) { p.StandardInput.Write(input); p.StandardInput.Close(); }
            if (!p.WaitForExit(TimeoutMs))
            {
                p.Kill(true);
                return (-1, L.T("Windows hat nicht rechtzeitig geantwortet.", "Windows did not answer in time."));
            }
            return (p.ExitCode, stdout.Result + Environment.NewLine + stderr.Result);
        }
        catch (Exception ex) { return (-1, ex.Message); }
    });

    public static string Trim(string s) => string.Join(" ", s.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Take(3)).Trim();
}
