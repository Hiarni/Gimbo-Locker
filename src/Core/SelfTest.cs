using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace GimboLocker;

/// <summary>"GimboLocker.exe --selftest": checks what breaks silently (signature, password handover, autostart owner, old settings, lock and unlock flow); exit code 0 = all fine.</summary>
static class SelfTest
{
    public static int Run()
    {
        Console.OutputEncoding = Encoding.UTF8;
        var failed = new List<string>();
        int count = 0;
        void Check(bool ok, string what) { count++; if (!ok) failed.Add(what); }

        // values reach PowerShell unchanged (umlauts and ’ break when sent over stdin)
        const string probe = "Käse’1";
        var ps = Shell.PowerShell("'RESULT:' + (($env:GL_PW.ToCharArray() | % { [int]$_ }) -join ',')", ("GL_PW", probe)).GetAwaiter().GetResult();
        Check(ps.Output.Contains("RESULT:" + string.Join(",", probe.Select(c => (int)c))), "PowerShell-Übergabe verfälscht Zeichen: " + ps.Output.Trim());

        // the update takes only a package signed with the Gimbo key for exactly this version
        const string zip = "Gimbo-Locker-v9.9.9-Portable-win-x64.zip", sha = "301ccbf06636fbedc6fc471d684a54c0501c252c2ab2c17127b13a3fd33afe9d";
        const string good = "0JPjfQ8eQqg/Wuj9rcDgIkXnf6W0/9+Mpibd8b950PYdsHVDgBPS3Z62erVyAJEtSqlBlnwFw7g1cb3TlxmX9Q==";
        string Release(string tag, string hash, string sig) => JsonSerializer.Serialize(new { tag_name = tag, body = $"Text\n\n<!-- gimbo-signature\n{zip} {sig}\n-->", assets = new[] { new { name = zip, browser_download_url = "https://github.com/x/" + zip, digest = "sha256:" + hash } } });
        Check(AppUpdate.Parse(Release("v9.9.9", sha, good))?.Zip?.Signed == true, "Update: gültige Signatur nicht erkannt");
        Check(AppUpdate.Parse(Release("v9.9.9", sha.Replace('3', '4'), good))?.Zip?.Signed == false, "Update: falsche Prüfsumme gilt als signiert");
        Check(AppUpdate.Parse(Release("v9.9.9", sha, "AAAA" + good[4..]))?.Zip?.Signed == false, "Update: falsche Signatur gilt als gültig");
        Check(AppUpdate.Parse(Release("v10.0.0", sha, good))?.Zip?.Signed == false, "Update: altes Paket gilt als neues");
        Check(AppUpdate.Parse(Release("v9.9.9", sha, ""))?.Zip?.Signed == false, "Update: fehlende Signatur gilt als gültig");
        Check(AppUpdate.ParseVersion("1.2.2+0a1b2c") == new Version(1, 2, 2), "Update: Programmversion falsch gelesen");

        // an old autostart task is taken over or deleted only if it belongs to this account
        string TaskXml(string user) => $"<Principals><Principal id=\"Author\"><UserId>{user}</UserId></Principal></Principals>";
        string me = $"{Environment.UserDomainName}\\{Environment.UserName}";
        Check(Autostart.IsMine(TaskXml(me)), "Autostart: eigenes Konto (Name) nicht erkannt");
        Check(Autostart.IsMine(TaskXml(me.ToUpperInvariant())), "Autostart: Groß-/Kleinschreibung trennt das eigene Konto");
        Check(WindowsIdentity.GetCurrent().User?.Value is not { } sid || Autostart.IsMine(TaskXml(sid)), "Autostart: eigene SID nicht erkannt");
        Check(!Autostart.IsMine(TaskXml(me + "2")), "Autostart: fremdes Konto gilt als eigenes");
        Check(!Autostart.IsMine(TaskXml("S-1-5-18")), "Autostart: SYSTEM gilt als eigenes Konto");

        // the setup is judged by its own signature (a throwaway key stands in for the Gimbo key)
        using (var key = ECDsa.Create(ECCurve.NamedCurves.nistP256))
        {
            const string setup = "Gimbo-Locker-Setup-v9.9.9.exe";
            string sig = Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes($"{setup}\n{sha}"), HashAlgorithmName.SHA256));
            string Both(string name) => JsonSerializer.Serialize(new { tag_name = "v9.9.9", body = $"## Deutsch\n- Neu **eins**\n## English\n- New **one**\n\n{setup} {sig}", assets = new[] { name, zip }.Select(n => new { name = n, browser_download_url = "https://github.com/x/" + n, digest = "sha256:" + sha }) });
            var release = AppUpdate.Parse(Both(setup), Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()));
            Check(release is { Setup.Signed: true, Zip.Signed: false }, "Update: Setup und ZIP nicht getrennt geprüft");
            Check(AppUpdate.Parse(Both("Other-Setup-v9.9.9.exe"))?.Setup is null, "Update: fremde EXE gilt als Setup");
            Check(Changelog.ReleasePoints(release?.Notes, true) is ["Neu eins"] && Changelog.ReleasePoints(release?.Notes, false) is ["New one"], "Update: Neuerungen falsch gelesen");
        }

        // both changelogs are inside and start with this version
        foreach (var language in new[] { UiLanguage.German, UiLanguage.English })
        {
            L.Set(language);
            Check(Changelog.Embedded() is [{ Points.Length: > 0 } newest, ..] && newest.Version == Model.VersionText, $"Changelog ({language}): oberster Eintrag passt nicht zu {Model.VersionText}");
        }
        L.Set(UiLanguage.German);

        // files of older versions keep working, and no other text than a drive letter gets into a command
        var folder = Directory.CreateTempSubdirectory("gimbo-locker-test").FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "settings.json"), """{"AutoClose":true,"AutoLockOnStart":true,"AutoCloseSeconds":30,"CloseToTray":true,"StartMinimized":true}""");
            File.WriteAllText(Path.Combine(folder, "volumes.json"), """["D:","e","D:","F:; calc"]""");
            var store = new Store(folder);
            var old = store.LoadSettings();
            Check(old is { AutoClose: true, AutoLockOnStart: true, AutoCloseSeconds: 30, CloseToTray: true, StartMinimized: true, Notifications: true, CheckUpdates: true, IconsOnly: false }, "Einstellungen: Datei von 1.2.3 falsch gelesen");
            Check(store.LoadDrives() is ["D:", "E:"], "Laufwerksliste: Datei von 1.2.3 falsch gelesen");
            old.IconsOnly = true;
            store.SaveSettings(old);
            Check(store.LoadSettings() is { IconsOnly: true, AutoCloseSeconds: 30 }, "Einstellungen: Speichern verliert Werte");
        }
        finally { Directory.Delete(folder, true); }

        Flows(Check).GetAwaiter().GetResult();

        foreach (var f in failed) Console.Error.WriteLine("FEHLER: " + f);
        Console.WriteLine(failed.Count == 0 ? $"Selbsttest bestanden ({count} Prüfungen)." : $"Selbsttest: {failed.Count} von {count} Prüfungen fehlgeschlagen.");
        return failed.Count == 0 ? 0 : 1;
    }

    /// <summary>Lock, unlock and close with made-up drives and answers.</summary>
    static async Task Flows(Action<bool, string> check)
    {
        async Task<(Model, FakeDrives, FakeShell)> New(params string[] letters)
        {
            var (drives, shell) = (new FakeDrives(), new FakeShell());
            var model = new Model(drives, shell, new Store(null), "x.exe") { SecondMs = 20 };
            foreach (var l in letters) { drives.States[l] = LockState.Unlocked; model.Drives.Add(new DriveItem(l)); }
            await model.Refresh();
            return (model, drives, shell);
        }

        var (m, d, s) = await New("D:", "E:");
        s.Yes = false;
        await m.LockAll();
        check(m.LockedCount == 0, "Sperren: läuft trotz Abbrechen");
        s.Yes = true;
        await m.LockAll();
        check(m.AllLocked && m.LogLines.Count(l => l.Tone == Tone.Ok) == 2 && s.Closed == 0, "Sperren: nicht alle gesperrt oder Fenster ungefragt geschlossen");

        (m, d, s) = await New("D:", "E:");
        d.Refuse = "E:";
        m.Settings.AutoClose = true;
        await m.LockAll();
        check(m.LockedCount == 1 && s.Closed == 0 && m.LogLines.Any(l => l.Tone == Tone.Error), "Sperren: Fehlschlag nicht gemeldet oder trotzdem geschlossen");

        // one wrong password, then cancel at the second drive
        d.Refuse = "";
        d.States["D:"] = d.States["E:"] = LockState.Locked;
        await m.Refresh();
        s.Passwords = new(["falsch", "richtig", null]);
        await m.UnlockAll();
        check(m.Drives[0].State == LockState.Unlocked && m.Drives[1].Locked && s.Errors is [null, not null, null], "Entsperren: Ablauf mit falschem Kennwort und Abbrechen stimmt nicht");
        check(m.LogLines.All(l => !l.Text.Contains("richtig")), "Entsperren: Kennwort steht im Protokoll");

        // the countdown closes, and a new action or "Abbrechen" stops it
        m.Settings.AutoCloseSeconds = 3;
        await m.LockAll();
        check(s.Closed == 1 && !m.ShowBusy, "Automatisches Schließen: schließt nicht");
        d.States["D:"] = LockState.Unlocked;
        await m.Refresh();
        m.Settings.AutoCloseSeconds = 30;
        var round = m.LockAll();
        for (int i = 0; i < 200 && !m.CanCancel; i++) await Task.Delay(5);
        s.Passwords = new([null]);
        await m.Unlock(m.Drives[0]);
        await round;
        check(s.Closed == 1 && !m.ShowBusy && m.Ready, "Automatisches Schließen: läuft trotz neuer Aktion weiter");
        round = m.LockAll(false);
        for (int i = 0; i < 200 && !m.CanCancel; i++) await Task.Delay(5);
        m.CancelCommand.Execute(null);
        await round;
        check(s.Closed == 1 && !m.ShowBusy, "Automatisches Schließen: Abbrechen wirkt nicht");
    }

    sealed class FakeDrives : IDrives
    {
        public Dictionary<string, LockState> States = [];
        public string Refuse = "";
        public Task<(Dictionary<string, LockState>, string?)> ReadStates() => Task.FromResult((new Dictionary<string, LockState>(States), (string?)null));
        public Task<string> Lock(string drive) { if (drive != Refuse) States[drive] = LockState.Locked; return Task.FromResult(""); }
        public Task<string?> Unlock(string drive, string password)
        {
            if (password != "richtig") return Task.FromResult<string?>("Kennwort falsch.");
            States[drive] = LockState.Unlocked;
            return Task.FromResult<string?>(null);
        }
        public Task<Dictionary<string, Volume?>> ReadVolumes() => Task.FromResult(States.ToDictionary(x => x.Key, x => x.Value == LockState.Unlocked ? new Volume("Test", "1 GB") : null));
    }

    sealed class FakeShell : IShell
    {
        public bool Yes = true;
        public int Closed;
        public Queue<string?> Passwords = new();
        public List<string?> Errors = [];
        public bool WindowShown => true;
        public bool Confirm(string title, string text, string yes, Tone tone) => Yes;
        public void Info(string title, string text) { }
        public string? AskPassword(string drive, int number, int count, string? error) { Errors.Add(error); return Passwords.Dequeue(); }
        public void Toast(string title, string text, Tone tone, string? action, Action? click) { }
        public void Open(string page, string? tab) { }
        public void CloseWindow() => Closed++;
        public void Quit(Action next) { }
    }
}
