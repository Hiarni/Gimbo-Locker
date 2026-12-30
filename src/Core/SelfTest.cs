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

        ps = Shell.PowerShell("'RESULT:' + [char]228").GetAwaiter().GetResult();
        Check(ps.Output.Contains("RESULT:ä"), "PowerShell-Ausgabe verfälscht Umlaute: " + ps.Output.Trim());
        // an error must not count as done, and a hanging program ends
        ps = Shell.PowerShell(Autostart.OkOnlyIfDone("Get-Item 'C:\\gibt es nicht'")).GetAwaiter().GetResult();
        Check(!ps.Output.Contains("RESULT:ok") && Shell.PowerShell(Autostart.OkOnlyIfDone("$x = 1")).GetAwaiter().GetResult().Output.Contains("RESULT:ok"), "Autostart: Fehler gilt als Erfolg: " + ps.Output.Trim());
        (int limit, Shell.TimeoutMs) = (Shell.TimeoutMs, 1000);
        Check(Shell.PowerShell("Start-Sleep 20").GetAwaiter().GetResult().ExitCode == -1, "Hängendes Programm wird nicht beendet");
        Shell.TimeoutMs = limit;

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
        Check(Autostart.IsEnabled("<Settings><Enabled>true</Enabled></Settings>") && !Autostart.IsEnabled("<Settings><Enabled>false</Enabled></Settings>"), "Autostart: ausgeschaltete Aufgabe gilt als an");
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

        // what Windows answers about the drives
        Check(BitLockerDrives.ParseStates("STATE:C:=0\r\nSTATE:D:=1\r\nSTATE:E:=\r\n") is { Count: 2 } states && states["C:"] == LockState.Unlocked && states["D:"] == LockState.Locked, "BitLocker: Status falsch gelesen");
        Check(BitLockerDrives.UnlockError("RESULT:0") is null && new[] { "RESULT:2150694951", "RESULT:2150694963", "RESULT:no-volume", "RESULT:", "" }.All(o => BitLockerDrives.UnlockError(o) is not null), "BitLocker: gescheitertes Entsperren gilt als Erfolg");

        // administrator autostart only from Program Files, and both scripts report errors
        string programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        Check(new Autostart(programs + @"\Gimbo Locker\GimboLocker.exe").Allowed && !new Autostart(programs + @"Fake\GimboLocker.exe").Allowed && !new Autostart(@"C:\Users\x\Downloads\GimboLocker.exe").Allowed, "Autostart: Ordner falsch beurteilt");
        Check(new[] { Autostart.Script(true, false), Autostart.Script(false, true) }.All(s => s.StartsWith("try { $ErrorActionPreference = 'Stop'; ") && s.Contains("; 'RESULT:ok' } catch {")), "Autostart: Skript meldet Fehler nicht");

        // the shared task goes only after the new one is there, and only if it is ours; "off" then removes what is left of it
        string installed = programs + @"\Gimbo Locker\GimboLocker.exe", ours = TaskXml(me), off = "<Enabled>false</Enabled>";
        Check(TakeOver(installed, null, ours) == "an, Set, Delete | aus", "Autostart: alte Aufgabe wird nicht übernommen");
        Check(TakeOver(installed, ours, ours) == "an, Delete | aus", "Autostart: alte Aufgabe bleibt neben der neuen stehen");
        Check(TakeOver(installed, ours + off, ours) == "aus, Delete | aus", "Autostart: ausgeschaltete neue Aufgabe zählt nicht");
        Check(TakeOver(installed, ours, ours, deleted: false) == "an, Delete | aus samt alter", "Autostart: nicht gelöschte alte Aufgabe wird vergessen");
        Check(TakeOver(installed, null, ours, created: false) == "an, Set | aus samt alter", "Autostart: alte Aufgabe wird ohne Ersatz gelöscht");
        Check(TakeOver(installed, null, ours + off) == "aus | aus samt alter", "Autostart: ausgeschaltete alte Aufgabe wird übernommen");
        Check(TakeOver(installed, null, TaskXml("S-1-5-18")) == "aus | aus", "Autostart: fremde alte Aufgabe wird angefasst");
        Check(TakeOver(@"C:\Users\x\Downloads\GimboLocker.exe", null, ours) == "an | aus samt alter", "Autostart: portable EXE ändert Aufgaben");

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
            Check(old is { AutoClose: true, AutoLockOnStart: true, AutoCloseSeconds: 30, CloseToTray: true, StartMinimized: true, Notifications: true, CheckUpdates: true, IconsOnly: false, Theme: ThemeChoice.Dark }, "Einstellungen: Datei von 1.2.3 falsch gelesen");
            Check(store.LoadDrives() is ["D:", "E:"], "Laufwerksliste: Datei von 1.2.3 falsch gelesen");
            (old.IconsOnly, old.Theme) = (true, ThemeChoice.Warm);
            store.SaveSettings(old);
            Check(store.LoadSettings() is { IconsOnly: true, Theme: ThemeChoice.Warm, AutoCloseSeconds: 30 }, "Einstellungen: Speichern verliert Werte");
            // a damaged file is kept before the next save replaces it
            var list = Path.Combine(folder, "volumes.json");
            File.WriteAllText(list, "[\"D:\",");
            store = new Store(folder);
            try { store.LoadDrives(); } catch (JsonException) { }
            store.SaveDrives(["E:"]);
            Check(store.LoadDrives() is ["E:"] && File.Exists(list + ".bad") && File.ReadAllText(list + ".bad") == "[\"D:\",", "Laufwerksliste: beschädigte Datei wird ohne Kopie überschrieben");
            // the settings folder led elsewhere (a junction): saved only where the account may write by itself; proven where this runs with administrator rights, as in the workflow
            string mine = Directory.CreateDirectory(Path.Combine(folder, "mine")).FullName, away = Path.Combine(folder, "away"), moved = Path.Combine(folder, "moved");
            ps = Shell.PowerShell("foreach ($l in @(@($env:GL_A, $env:GL_B), @($env:GL_C, $env:GL_D))) { New-Item -ItemType Junction -Path $l[0] -Target $l[1] }", ("GL_A", away), ("GL_B", programs), ("GL_C", moved), ("GL_D", mine)).GetAwaiter().GetResult();
            string planted = $"gimbo-locker-test-{Guid.NewGuid():N}";
            bool admin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator), blocked = false;
            if (admin) { File.WriteAllText(Path.Combine(away, planted), ""); File.Delete(Path.Combine(programs, planted)); }   // it would work
            try { new Store(Path.Combine(away, planted)).SaveDrives(["D:"]); } catch (UnauthorizedAccessException) { blocked = true; }
            Check(Directory.Exists(away) && blocked && !Directory.Exists(Path.Combine(programs, planted)), "Einstellungen: umgelenkter Ordner wird mit Adminrechten beschrieben " + ps.Output.Trim());
            if (Directory.Exists(Path.Combine(programs, planted))) Directory.Delete(Path.Combine(programs, planted), true);
            store = new Store(moved);
            store.SaveDrives(["D:"]);
            store.SaveDrives(["E:"]);
            Check(store.LoadDrives() is ["E:"] && File.Exists(Path.Combine(mine, "volumes.json")), "Einstellungen: selbst verlegter Ordner geht nicht mehr");
            Check(!UserRights.Run(folder, () => new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)) && new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator) == admin, "Einstellungen: Adminrechte werden nicht abgegeben oder kommen nicht zurück");
            // the shares of this PC let an administrator in by the sign-in alone
            string share = $@"\\localhost\{Environment.SystemDirectory[0]}$\Windows";
            if (Directory.Exists(share)) Check(!UserRights.Run(folder, () => Directory.Exists(share)) && UserRights.IsOnOwnShare(share), "Einstellungen: Freigabe dieses PCs bleibt erreichbar");
            Check(!UserRights.IsOnOwnShare(Path.Combine(folder, "not", "there")) && UserRights.IsOnNetwork(@"\\server\users$\me") && UserRights.IsOnNetwork(@"\\?\UNC\server\me") && !new[] { folder, @"\\?\C:\Users", @"\\.\C:\Users", "x" }.Any(UserRights.IsOnNetwork), "Einstellungen: Netzlaufwerk falsch beurteilt");
            // modules from the user's folders must not get into a PowerShell with administrator rights
            Directory.CreateDirectory(Path.Combine(folder, "Fake"));
            File.WriteAllText(Path.Combine(folder, "Fake", "Fake.psm1"), "function Get-CimInstance { 'FAKE' }");
            ps = Shell.PowerShell("'RESULT:' + (Get-Command Get-CimInstance).Source", ("PSModulePath", folder)).GetAwaiter().GetResult();
            // unsigned is not even loaded, damaged is thrown away
            var target = Directory.CreateDirectory(Path.Combine(folder, "update")).FullName;
            foreach (bool signed in new[] { false, true })
            {
                var server = new FakeServer();
                string? reason = null;
                try { AppUpdate.PrepareAsync(new HttpClient(server), new(new(9, 9, 9), new(new("https://github.com/x.zip"), sha, signed), null, null), Path.Combine(target, "app.exe"), new Progress<double>(), default).GetAwaiter().GetResult(); }
                catch (Exception ex) { reason = ex.Message; }
                Check(reason?.Contains(signed ? "Prüfsumme" : "Signatur") == true && server.Asked == (signed ? 1 : 0) && Directory.GetFiles(target).Length == 0, $"Update: {(signed ? "beschädigtes" : "unsigniertes")} Paket wird angenommen");
            }
            // a new EXE that does not start: the old one comes back
            var exe = Path.Combine(folder, "app.exe");
            File.WriteAllText(exe, "alt");
            File.WriteAllText(exe + ".new", "neu");
            AppUpdate.Swap(exe, exe + ".new");
            bool refused = false;
            try { AppUpdate.StartSwapped(exe); } catch (System.ComponentModel.Win32Exception) { refused = true; }
            Check(refused && File.ReadAllText(exe) == "alt", "Update: alte EXE kommt nach gescheitertem Start nicht zurück");
            Check(ps.Output.Contains("RESULT:CimCmdlets"), "PowerShell lädt Module aus fremden Ordnern: " + ps.Output.Trim());
        }
        finally
        {
            foreach (var link in new[] { "away", "moved" }.Select(l => Path.Combine(folder, l)).Where(Directory.Exists)) Directory.Delete(link);   // the link alone; deleting everything below stops at it
            Directory.Delete(folder, true);
        }

        Flows(Check).GetAwaiter().GetResult();

        foreach (var f in failed) Console.Error.WriteLine("FEHLER: " + f);
        Console.WriteLine(failed.Count == 0 ? $"Selbsttest bestanden ({count} Prüfungen)." : $"Selbsttest: {failed.Count} von {count} Prüfungen fehlgeschlagen.");
        return failed.Count == 0 ? 0 : 1;
    }

    /// <summary>What Autostart.Read reports and does with made-up tasks (null = missing), then what switching off removes.</summary>
    static string TakeOver(string exe, string? task, string? old, bool created = true, bool deleted = true)
    {
        var steps = new List<string>();
        var autostart = new Autostart(exe)
        {
            Schtasks = args =>
            {
                bool delete = args.StartsWith("/Delete");
                if (delete) steps.Add(args == "/Delete /TN \"Gimbo Locker\" /F" ? "Delete" : args);
                var xml = args.Contains("\"Gimbo Locker\"") ? old : task;
                return Task.FromResult((delete ? (deleted ? 0 : 1) : xml is null ? 1 : 0, xml ?? ""));
            },
            PowerShell = (script, _) =>
            {
                bool on = script.Contains("Register-ScheduledTask -TaskName");
                steps.Add(on ? "Set" : script.Contains("'Gimbo Locker'") ? "aus samt alter" : "aus");
                return Task.FromResult((0, created || !on ? "RESULT:ok" : "Zugriff verweigert"));
            }
        };
        string read = autostart.Read().GetAwaiter().GetResult() ? "an" : "aus";
        string done = string.Join(", ", steps.Prepend(read));
        steps.Clear();
        autostart.Set(false).GetAwaiter().GetResult();
        return $"{done} | {steps.Single()}";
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
        d.States["D:"] = LockState.Unlocked;
        round = m.LockAll();
        for (int i = 0; i < 200 && !m.CanCancel; i++) await Task.Delay(5);
        m.Settings.AutoClose = false;
        await round;
        check(s.Closed == 1 && !m.ShowBusy, "Automatisches Schließen: läuft trotz Ausschalten weiter");
        m.Settings.AutoClose = true;
        round = m.LockAll(false);
        for (int i = 0; i < 200 && !m.CanCancel; i++) await Task.Delay(5);
        m.LockOnStart = true;
        await round;
        check(s.Closed == 1 && !m.ShowBusy, "Automatisches Schließen: läuft trotz offener Rückfrage weiter");

        // a drive opened outside the program is locked too, whatever the last check said
        (m, d, s) = await New("D:");
        d.States["D:"] = LockState.Locked;
        await m.Refresh();
        d.States["D:"] = LockState.Unlocked;
        await m.LockAll();
        check(d.States["D:"] == LockState.Locked, "Sperren: außerhalb entsperrtes Laufwerk bleibt offen");

        d.States["D:"] = LockState.Unlocked;
        await m.Refresh();
        d.States["D:"] = LockState.Locked;
        s.Passwords = new(["richtig"]);
        await m.UnlockAll();
        check(d.States["D:"] == LockState.Unlocked, "Entsperren: außerhalb gesperrtes Laufwerk wird übersehen");

        // an unplugged drive is skipped and does not keep the program open
        (m, d, s) = await New("D:", "E:");
        d.States.Remove("E:");   // LockAll reads the status again
        m.Settings.AutoClose = true;
        m.Settings.AutoCloseSeconds = 1;
        await m.LockAll();
        check(s.Closed == 1 && m.Drives[0].Locked && m.LogLines.All(l => l.Tone != Tone.Error), "Sperren: abgezogenes Laufwerk gilt als Fehlschlag");
        d.States["E:"] = LockState.Locked;
        await m.Refresh();
        d.States.Remove("E:");
        s.Passwords = new(["falsch", null]);
        await m.Unlock(m.Drives[1]);
        check(m.Drives[1].State == LockState.Unknown, "Entsperren: abgezogenes Laufwerk steht weiter als gesperrt da");

        // a question that comes up before the countdown, while the update check is still running
        (m, d, s) = await New("D:");
        m.Settings.AutoClose = true;
        m.Settings.AutoCloseSeconds = 1;
        var search = new TaskCompletionSource();
        m.updateCheck = search.Task;
        round = m.LockAll();
        m.LockOnStart = true;
        search.SetResult();
        await round;
        check(m.AllLocked && s.Closed == 0, "Automatisches Schließen: beginnt hinter einer Rückfrage");

        // the failed setup is reported after the lock and keeps the program open
        (m, d, s) = await New("D:");
        m.Settings.AutoClose = m.Settings.AutoLockOnStart = true;
        m.Settings.CheckUpdates = false;
        await m.Start(setupFailed: true);
        check(m.AllLocked && s.Closed == 0 && m.Notice.StartsWith("Update fehlgeschlagen"), "Update: gescheitertes Setup wird nicht gemeldet");
        (m, d, s) = await New("D:");
        d.Refuse = "D:";
        m.Settings.AutoLockOnStart = true;
        m.Settings.CheckUpdates = false;
        await m.Start(setupFailed: true);
        check(m.Notice.StartsWith("D: nicht gesperrt. Update fehlgeschlagen"), "Update: Meldung verdeckt ein offenes Laufwerk");

        // a click during the first check must not cancel the lock at program start
        (m, d, s) = await New("D:");
        m.Settings.AutoLockOnStart = true;
        m.Settings.CheckUpdates = false;
        d.Delay = 60;
        s.Yes = false;
        var start = m.Start();
        await m.Remove(m.Drives[0]);
        await start;
        check(m.AllLocked, "Sperren beim Start: entfällt nach einem Klick während der ersten Prüfung");
    }

    sealed class FakeServer : HttpMessageHandler
    {
        public int Asked;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) { Asked++; return Task.FromResult(new HttpResponseMessage { Content = new StringContent("kein Paket") }); }
    }

    sealed class FakeDrives : IDrives
    {
        public Dictionary<string, LockState> States = [];
        public string Refuse = "";
        public int Delay;
        public async Task<(Dictionary<string, LockState>, string?)> ReadStates() { if (Delay > 0) await Task.Delay(Delay); return (new(States), null); }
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
