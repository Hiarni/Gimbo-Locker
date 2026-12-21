using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace GimboLocker;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Contains("--selftest")) { Environment.ExitCode = SelfTest.Run(); return; }   // run by the build before every release
        // one instance only: a second start shows the running window
        using var mutex = new Mutex(true, "GimboLocker.Instance", out bool first);
        // after an update the old EXE may still be closing: wait for it
        if (!first && args.Contains("--updated")) { try { first = mutex.WaitOne(15000); } catch (AbandonedMutexException) { first = true; } }
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, "GimboLocker.Show");
        if (!first) { show.Set(); return; }
        ApplicationConfiguration.Initialize();
        var form = new MainForm();
        ThreadPool.RegisterWaitForSingleObject(show, (_, _) => { if (form.IsHandleCreated) form.BeginInvoke(form.ShowFromTray); }, null, -1, false);
        Application.Run(form);
    }
}

sealed class MainForm : Form
{
    readonly Color bg = Color.FromArgb(10, 17, 30);
    readonly Color panel = Color.FromArgb(18, 30, 48);
    readonly Color panel2 = Color.FromArgb(23, 39, 60);
    readonly Color cyan = Color.FromArgb(34, 211, 238);
    readonly Color green = Color.FromArgb(74, 222, 128);
    readonly Color muted = Color.FromArgb(145, 163, 184);
    readonly Color amber = Color.FromArgb(251, 191, 36);
    readonly Color unlockBack = Color.FromArgb(70, 54, 18);
    readonly string configDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GimboLocker");
    string ConfigPath => Path.Combine(configDir, "volumes.json");
    string SettingsPath => Path.Combine(configDir, "settings.json");
    bool autoClose = false;
    bool autoLockOnStart = false;
    int autoCloseSeconds = 5;
    bool closeToTray = false;
    bool startMinimized = false;
    bool exiting;           // only "Beenden" in the tray menu really ends the program
    bool syncingAutostart;  // suppresses the checkbox handler while the state is read from the task scheduler
    static readonly string TaskName = $"Gimbo Locker ({Environment.UserName})";   // one task per Windows account
    const string OldTaskName = "Gimbo Locker";   // former task shared by all accounts (they overwrote each other)
    bool oldTaskMine;   // only a shared task of this account is taken over or deleted
    AppRelease? update;
    Task updateCheck = Task.CompletedTask;
    Button updateButton = null!;
    static CheckBox Option(string text) => new() { Text = text, AutoSize = true, ForeColor = Color.FromArgb(190, 205, 220), BackColor = Color.Transparent, Font = new Font("Segoe UI", 8) };
    readonly CheckBox autoLockCheck = Option("Beim Programmstart automatisch sperren");
    readonly CheckBox autoCloseCheck = Option("Nach Abschluss automatisch schließen");
    readonly CheckBox autostartCheck = Option("Mit Windows starten (mit Adminrechten)");
    readonly CheckBox minimizedCheck = Option("Minimiert starten");
    readonly CheckBox trayCheck = Option("Beim Schließen in den Infobereich");
    readonly NotifyIcon tray = new() { Text = "Gimbo Locker" };
    readonly ComboBox closeDelay = new() { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, Font = new Font("Segoe UI", 9), DrawMode = DrawMode.OwnerDrawFixed };

    readonly FlowLayoutPanel volumeList = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 0, 8, 0) };
    readonly ComboBox drivePicker = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180, Font = new Font("Segoe UI", 10), FlatStyle = FlatStyle.Flat, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 24 };
    Label countLabel = new();
    Label securedLabel = new();
    readonly Label statusLabel = new();
    readonly TextBox logBox = new();
    readonly List<string> managed = new();
    readonly Dictionary<string, string> states = new();
    HashSet<string> lockedLetters = new();   // locked BitLocker drives: Windows reports them as not ready
    bool busy;
    const int BaseWindowHeight = 634; // window height without drives; grows per drive up to three
    const int PerVolumeGrowth = 78;
    bool adjustingWindowSize;
    FormWindowState lastState;   // to fit the height once when the window comes back from minimized
    static readonly string Sys = Environment.SystemDirectory;   // full paths: a same-named EXE next to the app must never run as admin

    public MainForm()
    {
        Text = "GIMBO LOCKER";
        FormBorderStyle = FormBorderStyle.None;
        MinimumSize = new Size(870, 674);
        Padding = new Padding(1);
        SetStyle(ControlStyles.ResizeRedraw, true);
        Size = new Size(1000, 744);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = bg;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        // all sizes from the .ico (16 to 32 px are drawn pixel-exact), not just the 32 px one of the EXE
        Icon = new Icon(typeof(MainForm).Assembly.GetManifestResourceStream("app.ico")!);
        BuildUi();
        drivePicker.DrawItem += (_, e) =>
        {
            if (e.Index < 0) return;
            e.Graphics.SmoothingMode = SmoothingMode.None;
            using var back = new SolidBrush(e.State.HasFlag(DrawItemState.Selected) ? Color.FromArgb(34, 57, 82) : panel2);
            e.Graphics.FillRectangle(back, e.Bounds);
            using var brush = new SolidBrush(Color.FromArgb(235, 243, 250));
            TextRenderer.DrawText(e.Graphics, drivePicker.Items[e.Index]?.ToString() ?? "", drivePicker.Font,
                Rectangle.Inflate(e.Bounds, -9, 0), brush.Color, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        };
        Resize += (_, _) =>
        {
            if (WindowState == FormWindowState.Normal && lastState == FormWindowState.Minimized) AdjustWindowForVolumeCount();
            lastState = WindowState;
        };
        ApplyRoundedWindow();
        LoadConfig();
        LoadSettings();
        autoLockCheck.Checked = autoLockOnStart;
        autoCloseCheck.Checked = autoClose;
        minimizedCheck.Checked = startMinimized;
        trayCheck.Checked = closeToTray;
        if (!closeDelay.Items.Contains(autoCloseSeconds)) closeDelay.Items.Add(autoCloseSeconds);
        closeDelay.SelectedItem = autoCloseSeconds;
        tray.Icon = Icon;
        tray.ContextMenuStrip = TrayMenu();
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowFromTray(); };
        tray.Visible = true;
        if (startMinimized) WindowState = lastState = FormWindowState.Minimized;
        Shown += (_, _) => { if (startMinimized && closeToTray) Hide(); };
        RefreshDrives();
        Shown += async (_, _) => await StartupSequence();
        Log("GIMBO LOCKER gestartet. Administratorrechte aktiv.");
    }

    void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(26, 22, 26, 20) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 156));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill };
        var logo = new BrandMark { Location = new Point(5, 28), Size = new Size(46, 46), BackColor = bg };
        var title = new Label { Text = "GIMBO LOCKER", Font = new Font("Segoe UI", 23, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(66, 22) };
        var sub = new Label { Text = "SMART DRIVE PROTECTION  /  BITLOCKER CONTROL", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = muted, AutoSize = true, Location = new Point(68, 61) };
        var close = MakeButton("×", Color.FromArgb(42, 54, 72), Color.White, 38);
        close.Height = 34; close.Font = new Font("Segoe UI", 17, FontStyle.Regular);
        close.Anchor = AnchorStyles.Top | AnchorStyles.Right; close.Location = new Point(header.Width - 38, 4);
        close.Click += (_, _) => Close();
        var minimize = MakeButton("—", panel2, muted, 38);
        minimize.Height = 34; minimize.Anchor = AnchorStyles.Top | AnchorStyles.Right; minimize.Location = new Point(header.Width - 82, 4);
        minimize.Click += (_, _) => WindowState = FormWindowState.Minimized;
        updateButton = MakeButton("⬆  Update", unlockBack, amber, 150);
        updateButton.Height = 34; updateButton.Anchor = AnchorStyles.Top | AnchorStyles.Right; updateButton.Visible = false;
        updateButton.Location = new Point(header.Width - 240, 4);
        updateButton.Click += async (_, _) => await InstallUpdate();
        header.Controls.AddRange(new Control[] { close, minimize, updateButton });
        header.Resize += (_, _) => { close.Location = new Point(header.Width - close.Width, 4); minimize.Location = new Point(header.Width - 82, 4); updateButton.Location = new Point(header.Width - 240, 4); };
        var ready = new Label { Text = "●  ADMINISTRATOR", ForeColor = green, Font = new Font("Segoe UI", 9, FontStyle.Bold), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        header.Controls.AddRange(new Control[] { logo, title, sub, ready });
        header.MouseDown += DragWindow;
        foreach (Control c in new Control[] { logo, title, sub, ready }) c.MouseDown += DragWindow;
        header.Resize += (_, _) => ready.Location = new Point(header.Width - ready.Width - 8, 53);
        ready.Location = new Point(header.Width - ready.Width - 8, 53);
        root.Controls.Add(header, 0, 0);

        var stats = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 5, 0, 12) };
        stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        stats.Controls.Add(StatCard("VERWALTETE LAUFWERKE", out countLabel, cyan), 0, 0);
        stats.Controls.Add(StatCard("AKTUELL GESPERRT", out securedLabel, green), 1, 0);
        root.Controls.Add(stats, 0, 1);

        var actions = new Panel { Dock = DockStyle.Fill };
        var addLabel = new Label { Text = "LAUFWERK HINZUFÜGEN", ForeColor = muted, Font = new Font("Segoe UI", 8, FontStyle.Bold), AutoSize = true, Location = new Point(0, 4) };
        drivePicker.Location = new Point(0, 27); drivePicker.Height = 32;
        drivePicker.BackColor = panel2; drivePicker.ForeColor = Color.White;
        var add = MakeButton("+  Hinzufügen", cyan, bg, 130);
        add.Location = new Point(205, 25);
        add.Click += (_, _) => AddDrive();
        var refresh = MakeButton("↻  Aktualisieren", panel2, Color.White, 145);
        refresh.Location = new Point(350, 25);
        refresh.Click += (_, _) => { RefreshDrives(); RefreshStatuses(); };
        var lockAll = MakeButton("🔒  Alle sperren", Color.FromArgb(20, 91, 83), green, 145);
        lockAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lockAll.Location = new Point(actions.Width - 145, 25);
        lockAll.Click += async (_, _) => await LockAll();
        var unlockAll = MakeButton("🔓  Alle entsperren", unlockBack, amber, 150);
        unlockAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        unlockAll.Click += async (_, _) => await UnlockAll();
        autoLockCheck.Location = new Point(0, 73);
        autoLockCheck.CheckedChanged += (_, _) =>
        {
            if (autoLockCheck.Checked && !autoLockOnStart)
            {
                var answer = MessageBox.Show("GIMBO LOCKER sperrt beim nächsten Programmstart automatisch alle verwalteten Laufwerke. Dabei können offene Zugriffe unterbrochen werden. Aktivieren?", "Automatische Startsperre", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes) { autoLockCheck.Checked = false; return; }
            }
            autoLockOnStart = autoLockCheck.Checked; SaveSettings();
        };
        autoCloseCheck.Location = new Point(0, 101);
        autoCloseCheck.CheckedChanged += (_, _) => { autoClose = autoCloseCheck.Checked; SaveSettings(); };
        var delayCaption = new Label { Text = "SCHLIESSEN NACH", ForeColor = muted, AutoSize = true, Font = new Font("Segoe UI", 7, FontStyle.Bold), Location = new Point(390, 73) };
        closeDelay.Location = new Point(390, 91);
        closeDelay.Size = new Size(116, 34);
        closeDelay.BackColor = bg;
        closeDelay.ItemHeight = 28;
        foreach (var seconds in new[] { 3, 5, 10, 15, 30, 60, 120, 300 }) closeDelay.Items.Add(seconds);
        closeDelay.DrawItem += (_, e) =>
        {
            if (e.Index < 0) return;
            using var back = new SolidBrush(e.State.HasFlag(DrawItemState.Selected) ? Color.FromArgb(34, 57, 82) : bg);
            e.Graphics.FillRectangle(back, e.Bounds);
            TextRenderer.DrawText(e.Graphics, closeDelay.Items[e.Index]?.ToString() + " Sek.", closeDelay.Font,
                Rectangle.Inflate(e.Bounds, -10, 0), Color.FromArgb(235, 243, 250), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        closeDelay.SelectedIndexChanged += (_, _) => { if (closeDelay.SelectedItem is int n) { autoCloseSeconds = n; SaveSettings(); } };
        autostartCheck.Location = new Point(560, 73);
        autostartCheck.CheckedChanged += async (_, _) => { if (!syncingAutostart) await SetAutostart(autostartCheck.Checked); };
        minimizedCheck.Location = new Point(560, 101);
        minimizedCheck.CheckedChanged += (_, _) => { startMinimized = minimizedCheck.Checked; SaveSettings(); };
        trayCheck.Location = new Point(560, 129);
        trayCheck.CheckedChanged += (_, _) => { closeToTray = trayCheck.Checked; SaveSettings(); };
        void PlaceRight() { lockAll.Location = new Point(actions.Width - lockAll.Width, 25); unlockAll.Location = new Point(lockAll.Left - unlockAll.Width - 10, 25); }
        actions.Resize += (_, _) => PlaceRight();
        PlaceRight();
        actions.Controls.AddRange(new Control[] { addLabel, drivePicker, add, refresh, unlockAll, lockAll, autoLockCheck, autoCloseCheck, delayCaption, closeDelay, autostartCheck, minimizedCheck, trayCheck });
        root.Controls.Add(actions, 0, 2);

        var listPanel = new RoundedPanel { Dock = DockStyle.Fill, BackColor = panel, Padding = new Padding(12), CornerRadius = 14 };
        var listTitle = new Label { Text = "VOLUME MANAGEMENT", ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Dock = DockStyle.Top, Height = 26 };
        volumeList.BackColor = panel;
        listPanel.Controls.Add(volumeList);
        listPanel.Controls.Add(listTitle);
        volumeList.SizeChanged += (_, _) => ResizeVolumeCards();
        root.Controls.Add(listPanel, 0, 3);

        var logPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 12, 0, 0) };
        var logTitle = new Label { Text = "SYSTEMPROTOKOLL", ForeColor = muted, Font = new Font("Segoe UI", 8, FontStyle.Bold), Dock = DockStyle.Top, Height = 22 };
        logBox.Dock = DockStyle.Fill; logBox.Multiline = true; logBox.ReadOnly = true; logBox.ScrollBars = ScrollBars.Vertical;
        logBox.BackColor = Color.FromArgb(7, 12, 22); logBox.ForeColor = Color.FromArgb(158, 180, 202);
        logBox.BorderStyle = BorderStyle.None; logBox.Font = new Font("Consolas", 9);
        logPanel.Controls.Add(logBox); logPanel.Controls.Add(logTitle);
        root.Controls.Add(logPanel, 0, 4);

        statusLabel.Text = "BEREIT";
        statusLabel.ForeColor = green;
        statusLabel.Font = new Font("Segoe UI", 8, FontStyle.Bold);
        statusLabel.AutoSize = true;
        statusLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        header.Controls.Add(statusLabel);
        header.Resize += (_, _) => statusLabel.Location = new Point(header.Width - statusLabel.Width - 8, 76);
        statusLabel.Location = new Point(header.Width - statusLabel.Width - 8, 76);
    }

    Control StatCard(string caption, out Label value, Color accent)
    {
        var card = new RoundedPanel { Dock = DockStyle.Fill, BackColor = panel, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(16), CornerRadius = 12 };
        var c = new Label { Text = caption, ForeColor = muted, Font = new Font("Segoe UI", 8, FontStyle.Bold), AutoSize = true, Location = new Point(16, 13) };
        value = new Label { Text = "0", ForeColor = accent, Font = new Font("Segoe UI", 25, FontStyle.Bold), AutoSize = true, Location = new Point(16, 35) };
        card.Controls.Add(c); card.Controls.Add(value);
        return card;
    }

    Button MakeButton(string text, Color back, Color fore, int width)
    {
        var b = new RoundedButton { Text = text, Width = width, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = back, ForeColor = fore, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand, CornerRadius = 9 };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    async Task StartupSequence()
    {
        // the task scheduler is the truth for autostart (it can be changed outside the program)
        AppUpdate.CleanupOld(Exe);
        string schtasks = Path.Combine(Sys, "schtasks.exe");
        syncingAutostart = true;
        var task = await RunProcess(schtasks, $"/Query /TN \"{TaskName}\" /XML");
        if (task.ExitCode != 0)
        {
            var old = await RunProcess(schtasks, $"/Query /TN \"{OldTaskName}\" /XML");
            oldTaskMine = old.ExitCode == 0 && IsMine(old.Output);
            if (oldTaskMine) task = old;
        }
        autostartCheck.Checked = task.ExitCode == 0;
        syncingAutostart = false;
        // take over this account's shared task (it may still point to the old GIMBO-LOCKER.exe)
        if (oldTaskMine && IsInstalled(Exe))
        {
            await SetAutostart(true);
            if (autostartCheck.Checked) { await RunProcess(schtasks, $"/Delete /TN \"{OldTaskName}\" /F"); oldTaskMine = false; }
        }
        // check before the start lock: with "automatisch schließen" the window would be gone before the check
        updateCheck = CheckForUpdate(false);
        await RefreshStatusesAsync();
        if (autoLockOnStart && managed.Count > 0)
        {
            Log("Automatische Startsperre aktiviert.");
            await LockAll(false);
        }
        await updateCheck;
    }

    async Task CheckForUpdate(bool manual)
    {
        var current = AppUpdate.ParseVersion(Application.ProductVersion) ?? new Version(0, 0, 0);
        try
        {
            using var http = AppUpdate.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(30);   // only the check; the download keeps the long limit
            var release = await AppUpdate.CheckAsync(http);
            if (release is null || release.Version <= current)
            {
                if (manual) Log($"Gimbo Locker {current.ToString(3)} ist aktuell.");
                return;
            }
            update = release;
            updateButton.Text = $"⬆  Update {release.VersionText}";
            updateButton.Visible = true;
            Log($"Update verfügbar: Gimbo Locker {release.VersionText} (installiert: {current.ToString(3)}).");
            if (manual) await InstallUpdate();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or JsonException)
        {
            if (manual) Log("Update-Prüfung fehlgeschlagen: " + ex.Message);
        }
    }

    async Task InstallUpdate()
    {
        if (update is null || Busy()) return;
        if (MessageBox.Show($"Gimbo Locker {update.VersionText} herunterladen und installieren?\n\nDas Programm startet danach neu.", "Update", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        busy = true;
        updateButton.Enabled = false;
        try
        {
            Log($"Lade Update {update.VersionText} …");
            using var http = AppUpdate.CreateClient();
            var newExe = await AppUpdate.PrepareAsync(http, update, Exe, new Progress<double>(p => SetStatus($"UPDATE {p:P0}", cyan)));
            AppUpdate.Swap(Exe, newExe);
            if (IsInstalled(Exe)) AppUpdate.SetInstalledVersion(update.VersionText);
            Log("Update installiert, Gimbo Locker startet neu …");
            Process.Start(new ProcessStartInfo(Exe, "--updated") { UseShellExecute = false });
            exiting = true;
            Close();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or IOException or UnauthorizedAccessException or InvalidDataException or System.ComponentModel.Win32Exception)
        {
            Log("FEHLER beim Update: " + ex.Message);
            SetStatus("UPDATE FEHLGESCHLAGEN", amber);
            updateButton.Enabled = true;
        }
        finally { busy = false; }
    }

    void LoadConfig()
    {
        try
        {
            Directory.CreateDirectory(configDir);
            if (File.Exists(ConfigPath))
                managed.AddRange(JsonSerializer.Deserialize<List<string>>(File.ReadAllText(ConfigPath)) ?? new());
            var cleaned = managed.Select(NormalizeDrive).Where(x => x != "").Distinct().ToList();
            managed.Clear();
            managed.AddRange(cleaned);
        }
        catch (Exception ex) { Log("Konfiguration konnte nicht gelesen werden: " + ex.Message); }
    }

    void SaveConfig()
    {
        try
        {
            Directory.CreateDirectory(configDir);
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(managed, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) { Log("FEHLER: Laufwerksliste konnte nicht gespeichert werden: " + ex.Message); }
    }

    void LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath));
                if (settings != null)
                {
                    autoClose = settings.AutoClose;
                    autoLockOnStart = settings.AutoLockOnStart;
                    autoCloseSeconds = Math.Clamp(settings.AutoCloseSeconds, 1, 300);
                    closeToTray = settings.CloseToTray;
                    startMinimized = settings.StartMinimized;
                }
            }
        }
        catch (Exception ex) { Log("Einstellungen konnten nicht gelesen werden: " + ex.Message); }
    }

    void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(configDir);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new AppSettings { AutoClose = autoClose, AutoLockOnStart = autoLockOnStart, AutoCloseSeconds = autoCloseSeconds, CloseToTray = closeToTray, StartMinimized = startMinimized }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) { Log("Einstellungen konnten nicht gespeichert werden: " + ex.Message); }
    }

    sealed class AppSettings
    {
        public bool AutoClose { get; set; }
        public bool AutoLockOnStart { get; set; }
        public int AutoCloseSeconds { get; set; } = 5;
        public bool CloseToTray { get; set; }
        public bool StartMinimized { get; set; }
    }

    async Task AutoCloseIfEnabled()
    {
        if (!autoClose) return;
        await updateCheck;
        if (update is not null) { Log("Automatisches Schließen ausgesetzt: Update bereit (oben rechts)."); return; }
        int seconds = autoCloseSeconds;
        Log($"Automatisches Schließen in {seconds} Sekunde(n) …");
        for (int remaining = seconds; remaining > 0; remaining--)
        {
            string countdown = $"SCHLIESST IN {remaining}S";
            SetStatus(countdown, green);
            await Task.Delay(1000);
            // a new action (e.g. a password prompt) must not be closed away
            if (busy)
            {
                if (statusLabel.Text.EndsWith(countdown)) SetStatus("BEREIT", green);
                Log("Automatisches Schließen abgebrochen: eine neue Aktion läuft.");
                return;
            }
        }
        Close();
        if (!IsDisposed) SetStatus("BEREIT", green);   // with "in den Infobereich" the window only hides
    }

    string NormalizeDrive(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var m = Regex.Match(value.Trim(), @"^([A-Za-z]):?$");
        return m.Success ? m.Groups[1].Value.ToUpperInvariant() + ":" : "";
    }

    void RefreshDrives()
    {
        var selected = drivePicker.SelectedItem?.ToString();
        drivePicker.Items.Clear();
        foreach (var d in DriveInfo.GetDrives())
        {
            string key = d.Name.TrimEnd('\\').ToUpperInvariant();
            bool locked = lockedLetters.Contains(key);
            if (!managed.Contains(key) && (locked || d.IsReady))
                drivePicker.Items.Add($"{key}  —  {(locked ? "Gesperrt" : SafeDriveLabel(d))}");
        }
        if (drivePicker.Items.Count > 0) drivePicker.SelectedIndex = 0;
    }

    string SafeDriveLabel(DriveInfo d)
    {
        try { return string.IsNullOrWhiteSpace(d.VolumeLabel) ? "Lokales Volume" : d.VolumeLabel; }
        catch { return "Volume"; }
    }

    void AddDrive()
    {
        if (Busy()) return;   // a running action would skip the status read and leave the new card at "Prüfe…"
        if (drivePicker.SelectedItem == null) { MessageBox.Show("Es ist kein weiteres bereitgestelltes Laufwerk verfügbar.", "GIMBO LOCKER"); return; }
        string drive = NormalizeDrive(drivePicker.SelectedItem.ToString()!.Split(' ')[0]);
        if (drive == "" || managed.Contains(drive)) return;
        managed.Add(drive);
        SaveConfig(); Log($"{drive} zur Verwaltung hinzugefügt.");
        RefreshDrives(); RefreshStatuses();
    }

    void RemoveDrive(string drive)
    {
        if (Busy()) return;
        if (MessageBox.Show($"{drive} aus der Verwaltung entfernen?\nDas Laufwerk wird dabei NICHT entsperrt.", "Laufwerk entfernen", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        managed.Remove(drive); SaveConfig(); Log($"{drive} aus der Verwaltung entfernt.");
        RefreshDrives(); RefreshStatuses();
    }

    async void RefreshStatuses() => await RefreshStatusesAsync();

    async Task RefreshStatusesAsync()
    {
        if (busy) return;
        busy = true;
        try
        {
            var found = await ReadLockStates();
            states.Clear();
            foreach (var d in managed) states[d] = found.GetValueOrDefault(d, "Unbekannt");
            RenderVolumes();
            RefreshDrives();
        }
        finally { busy = false; }
    }

    // language-independent: GetLockStatus gives 0 = unlocked, 1 = locked (the text of manage-bde -status is translated)
    async Task<Dictionary<string, string>> ReadLockStates()
    {
        var result = await RunPowerShell("Get-CimInstance -Namespace root/CIMV2/Security/MicrosoftVolumeEncryption -ClassName Win32_EncryptableVolume | " +
            "Where-Object DriveLetter | ForEach-Object { 'STATE:' + $_.DriveLetter + '=' + (Invoke-CimMethod -InputObject $_ -MethodName GetLockStatus).LockStatus }");
        var found = Regex.Matches(result.Output, @"STATE:([A-Z]:)=(\d)").ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value == "1" ? "Gesperrt" : "Entsperrt");
        if (found.Count == 0 && managed.Count > 0) Log("FEHLER: BitLocker-Status nicht lesbar. " + TrimOutput(result.Output));
        lockedLetters = found.Where(x => x.Value == "Gesperrt").Select(x => x.Key).ToHashSet();
        return found;
    }

    void RenderVolumes()
    {
        AdjustWindowForVolumeCount();
        volumeList.AutoScroll = managed.Count >= 4;
        volumeList.SuspendLayout(); volumeList.Controls.Clear();
        foreach (var d in managed)
        {
            string state = states.GetValueOrDefault(d, "Prüfe…");
            var card = new Panel { Width = Math.Max(500, volumeList.ClientSize.Width - (managed.Count >= 4 ? 34 : 18)), Height = 72, BackColor = panel2, Margin = new Padding(0, 0, 0, 6), Padding = new Padding(12) };
            var drive = new Label { Text = d, Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(12, 5) };
            var desc = new Label { Text = "BITLOCKER-VOLUME", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = muted, AutoSize = true, Location = new Point(14, 38) };
            var stateLabel = new Label { Text = "●  " + state.ToUpperInvariant(), Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = state == "Gesperrt" ? green : state == "Entsperrt" ? amber : Color.OrangeRed, AutoSize = true, Location = new Point(145, 23) };
            var remove = MakeButton("Entfernen", Color.FromArgb(63, 40, 48), Color.FromArgb(252, 165, 165), 94);
            remove.Location = new Point(card.Width - 108, 18); remove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            remove.Click += (_, _) => RemoveDrive(d);
            bool locked = state == "Gesperrt";
            var actionBtn = locked ? MakeButton("Entsperren", unlockBack, amber, 100) : MakeButton("Sperren", Color.FromArgb(20, 91, 83), green, 100);
            actionBtn.Location = new Point(card.Width - 218, 18); actionBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            actionBtn.Enabled = state != "Prüfe…";
            actionBtn.Click += async (_, _) => { if (locked) await UnlockOne(d); else await LockOne(d); };
            card.Controls.AddRange(new Control[] { drive, desc, stateLabel, actionBtn, remove });
            volumeList.Controls.Add(card);
        }
        countLabel.Text = managed.Count.ToString();
        securedLabel.Text = states.Values.Count(x => x == "Gesperrt").ToString();
        if (managed.Count == 0)
        {
            volumeList.Controls.Add(new Label { Text = "Noch keine Laufwerke hinzugefügt.\nOben ein verfügbares Laufwerk auswählen und hinzufügen.", ForeColor = muted, AutoSize = true, Padding = new Padding(12) });
        }
        volumeList.ResumeLayout();
        ResizeVolumeCards();
    }

    void AdjustWindowForVolumeCount()
    {
        if (WindowState != FormWindowState.Normal || adjustingWindowSize) return;
        int visibleRows = Math.Min(managed.Count, 3);
        int desired = BaseWindowHeight + visibleRows * PerVolumeGrowth;
        int maxHeight = Screen.FromControl(this).WorkingArea.Height - 36;
        desired = Math.Min(desired, maxHeight);
        if (Height == desired) return;
        adjustingWindowSize = true;
        try
        {
            int centerX = Left + Width / 2;
            int centerY = Top + Height / 2;
            Height = desired;
            Top = Math.Max(Screen.FromControl(this).WorkingArea.Top,
                Math.Min(centerY - Height / 2, Screen.FromControl(this).WorkingArea.Bottom - Height));
            Left = Math.Max(Screen.FromControl(this).WorkingArea.Left,
                Math.Min(centerX - Width / 2, Screen.FromControl(this).WorkingArea.Right - Width));
        }
        finally { adjustingWindowSize = false; }
    }

    void ResizeVolumeCards()
    {
        int width = Math.Max(500, volumeList.ClientSize.Width - (managed.Count >= 4 ? 34 : 18));
        foreach (Control control in volumeList.Controls)
        {
            if (control is Panel card)
            {
                card.Width = width;   // the buttons are anchored right and move along
            }
        }
    }

    // one lock/unlock round at a time (start lock and tray actions must not interleave)
    bool Busy()
    {
        if (busy) Log("Es läuft noch eine Aktion, bitte kurz warten.");
        return busy;
    }

    async Task<bool> Exclusive(Func<Task> action)
    {
        if (Busy()) return false;
        busy = true;
        try { await action(); return true; }
        finally { busy = false; }
    }

    async Task LockOne(string drive)
    {
        if (MessageBox.Show($"Soll {drive} jetzt mit BitLocker gesperrt werden?\n\nAchtung: Offene Dateien und Zugriffe können durch ForceDismount unterbrochen werden.", "BitLocker-Laufwerk sperren", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        if (await Exclusive(() => LockDrives(new() { drive })) && states.GetValueOrDefault(drive) == "Gesperrt") await AutoCloseIfEnabled();
    }

    async Task LockAll(bool askConfirmation = true)
    {
        if (managed.Count == 0) { MessageBox.Show("Bitte zuerst Laufwerke hinzufügen."); return; }
        var targets = managed.Where(d => states.GetValueOrDefault(d) != "Gesperrt").ToList();
        if (targets.Count == 0)
        {
            if (askConfirmation) MessageBox.Show("Alle verwalteten Laufwerke sind bereits gesperrt.");
            else await AutoCloseIfEnabled();
            return;
        }
        if (askConfirmation && MessageBox.Show($"Folgende Laufwerke werden gesperrt:\n\n{string.Join(", ", targets)}\n\nOffene Zugriffe können unterbrochen werden. Fortfahren?", "Alle Laufwerke sperren", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        if (await Exclusive(() => LockDrives(targets)) && targets.All(d => states.GetValueOrDefault(d) == "Gesperrt")) await AutoCloseIfEnabled();
    }

    async Task LockDrives(List<string> drives)
    {
        SetStatus("SPERRE LÄUFT…", cyan);
        var outputs = new Dictionary<string, string>();
        foreach (var d in drives) { Log($"Sperre {d} …"); outputs[d] = (await RunManageBde("-lock " + d + " -ForceDismount")).Output; }
        var found = await ReadLockStates();   // one status check for all drives
        foreach (var d in drives)
        {
            states[d] = found.GetValueOrDefault(d, "Unbekannt");
            if (states[d] == "Gesperrt") Log($"ERFOLG: {d} wurde gesperrt und der Status bestätigt.");
            else Log($"FEHLER: Sperrung von {d} nicht bestätigt. {TrimOutput(outputs[d])}");
        }
        RefreshAfterLock();
    }

    Task UnlockOne(string drive) => Exclusive(async () => { await UnlockDrive(drive); RefreshAfterLock(); });

    async Task UnlockAll()
    {
        var targets = managed.Where(d => states.GetValueOrDefault(d) == "Gesperrt").ToList();
        if (targets.Count == 0) { MessageBox.Show("Kein verwaltetes Laufwerk ist gesperrt.", "GIMBO LOCKER"); return; }
        // one password prompt per drive, in order; "Abbrechen" ends the round
        await Exclusive(async () => { foreach (var d in targets) if (!await UnlockDrive(d)) break; RefreshAfterLock(); });
    }

    // false when the user cancelled the password prompt
    async Task<bool> UnlockDrive(string drive)
    {
        string? error = null;
        while (true)
        {
            var password = AskPassword(drive, error);
            if (password == null) { Log($"Entsperren von {drive} abgebrochen."); return false; }
            SetStatus("ENTSPERREN LÄUFT…", cyan);
            Log($"Entsperre {drive} …");
            // drive is validated by NormalizeDrive; the password goes in as an environment variable (no quoting, no codepage)
            var result = await RunPowerShell(
                $"$v = Get-CimInstance -Namespace root/CIMV2/Security/MicrosoftVolumeEncryption -ClassName Win32_EncryptableVolume -Filter \"DriveLetter='{drive}'\"\n" +
                "if ($v) { 'RESULT:' + (Invoke-CimMethod -InputObject $v -MethodName UnlockWithPassphrase -Arguments @{ PassPhrase = $env:GL_PW }).ReturnValue } else { 'RESULT:kein-BitLocker-Volume' }",
                ("GL_PW", password));
            var m = Regex.Match(result.Output, @"RESULT:(\S+)");
            string code = m.Success ? m.Groups[1].Value : "unbekannt";
            if (code == "0")
            {
                states[drive] = "Entsperrt";   // ReturnValue 0 means the volume is unlocked
                Log($"ERFOLG: {drive} wurde entsperrt.");
                return true;
            }
            // 2150694951 = 0x80310027 FVE_E_FAILED_AUTHENTICATION
            error = code == "2150694951" ? "Kennwort falsch. Bitte erneut eingeben." : $"Entsperren fehlgeschlagen (Code {code}).";
            Log($"FEHLER: {drive} nicht entsperrt. {error}");
        }
    }

    string? AskPassword(string drive, string? error)
    {
        using var dlg = new Form
        {
            Text = $"{drive} entsperren", FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(420, error == null ? 168 : 192), MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
            BackColor = bg, ForeColor = Color.White, Font = new Font("Segoe UI", 10), Icon = Icon
        };
        try { int dark = 1; DwmSetWindowAttribute(dlg.Handle, 20, ref dark, sizeof(int)); } catch { }   // dark title bar
        var caption = new Label { Text = $"BITLOCKER-KENNWORT FÜR {drive}", ForeColor = muted, Font = new Font("Segoe UI", 8, FontStyle.Bold), AutoSize = true, Location = new Point(20, 18) };
        var host = new Panel { BackColor = panel2, Location = new Point(20, 42), Size = new Size(380, 36), Padding = new Padding(10, 8, 10, 0) };
        var box = new TextBox { UseSystemPasswordChar = true, BorderStyle = BorderStyle.None, BackColor = panel2, ForeColor = Color.White, Dock = DockStyle.Fill };
        host.Controls.Add(box);
        var errorLabel = new Label { Text = error ?? "", ForeColor = Color.FromArgb(252, 165, 165), Font = new Font("Segoe UI", 9), AutoSize = true, Location = new Point(20, 88), Visible = error != null };
        int y = dlg.ClientSize.Height - 56;
        var ok = MakeButton("Entsperren", cyan, bg, 120); ok.Location = new Point(280, y); ok.DialogResult = DialogResult.OK;
        var cancel = MakeButton("Abbrechen", panel2, Color.White, 110); cancel.Location = new Point(160, y); cancel.DialogResult = DialogResult.Cancel;
        dlg.Controls.AddRange(new Control[] { caption, host, errorLabel, ok, cancel });
        dlg.AcceptButton = ok; dlg.CancelButton = cancel;
        dlg.Shown += (_, _) => box.Focus();
        return dlg.ShowDialog(Visible ? this : null) == DialogResult.OK && box.Text.Length > 0 ? box.Text : null;
    }

    async Task SetAutostart(bool on)
    {
        // a logon task with highest privileges starts the admin program without a UAC prompt;
        // shortcut: the task stores the EXE path, after moving the EXE switch autostart off and on again
        if (on && !IsInstalled(Exe))
        {
            MessageBox.Show("Autostart mit Adminrechten geht nur mit der installierten Version (Setup).\n\nDie portable EXE liegt in einem Ordner, in den auch Programme ohne Adminrechte schreiben dürfen.", "Mit Windows starten", MessageBoxButtons.OK, MessageBoxIcon.Information);
            syncingAutostart = true; autostartCheck.Checked = false; syncingAutostart = false;
            return;
        }
        var result = await RunPowerShell(on
            ? $"$u = \"$env:USERDOMAIN\\$env:USERNAME\"\n" +
              "$a = New-ScheduledTaskAction -Execute $env:GL_EXE\n" +
              "$t = New-ScheduledTaskTrigger -AtLogOn -User $u\n" +
              "$p = New-ScheduledTaskPrincipal -UserId $u -LogonType Interactive -RunLevel Highest\n" +
              "$s = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit 0\n" +
              "Register-ScheduledTask -TaskName $env:GL_TASK -Action $a -Trigger $t -Principal $p -Settings $s -Force | Out-Null; 'RESULT:ok'"
            : $"Get-ScheduledTask -TaskName $env:GL_TASK{(oldTaskMine ? $", '{OldTaskName}'" : "")} -ErrorAction SilentlyContinue | Unregister-ScheduledTask -Confirm:$false; 'RESULT:ok'",
            ("GL_EXE", Exe), ("GL_TASK", TaskName));
        if (result.Output.Contains("RESULT:ok")) { Log(on ? "Autostart eingerichtet (Aufgabenplanung, mit Adminrechten)." : "Autostart entfernt."); return; }
        Log("FEHLER: Autostart konnte nicht geändert werden. " + TrimOutput(result.Output));
        syncingAutostart = true; autostartCheck.Checked = !on; syncingAutostart = false;
    }

    // the task XML names its account in <UserId> as "DOMAIN\name" or as the account's SID, depending on how it was created
    internal static bool IsMine(string taskXml) =>
        taskXml.Contains($"<UserId>{Environment.UserDomainName}\\{Environment.UserName}</UserId>", StringComparison.OrdinalIgnoreCase) ||
        taskXml.Contains($"<UserId>{WindowsIdentity.GetCurrent().User?.Value}</UserId>", StringComparison.OrdinalIgnoreCase);

    static string Exe => Environment.ProcessPath ?? Application.ExecutablePath;
    // a folder like Downloads is writable without admin rights: whoever swaps the EXE there would start as admin at every sign-in
    static bool IsInstalled(string exe) => exe.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + "\\", StringComparison.OrdinalIgnoreCase);

    ContextMenuStrip TrayMenu()
    {
        var menu = new ContextMenuStrip { ShowImageMargin = false, BackColor = panel, ForeColor = Color.White, Font = new Font("Segoe UI", 9), Renderer = new DarkMenuRenderer(panel2) };
        menu.Items.Add("Öffnen", null, (_, _) => ShowFromTray());
        menu.Items.Add("Alle sperren", null, async (_, _) => { ShowFromTray(); await LockAll(); });
        menu.Items.Add("Alle entsperren", null, async (_, _) => { ShowFromTray(); await UnlockAll(); });
        menu.Items.Add("Nach Updates suchen", null, async (_, _) => { ShowFromTray(); if (update is null) await CheckForUpdate(true); else await InstallUpdate(); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Beenden", null, (_, _) => { exiting = true; Close(); });
        return menu;
    }

    public void ShowFromTray()
    {
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (closeToTray && !exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        tray.Dispose();   // otherwise the icon stays in the notification area until the mouse passes over it
        base.OnFormClosed(e);
    }

    void RefreshAfterLock()
    {
        RenderVolumes();
        SetStatus("STATUS AKTUALISIERT", green);
        RefreshDrives();
    }

    static Task<(int ExitCode, string Output)> RunManageBde(string args) => RunProcess(Path.Combine(Sys, "manage-bde.exe"), args);

    // the script goes in through stdin and values as environment variables, so passwords never show up in a command line
    internal static Task<(int ExitCode, string Output)> RunPowerShell(string script, params (string Name, string Value)[] env) =>
        RunProcess(Path.Combine(Sys, @"WindowsPowerShell\v1.0\powershell.exe"), "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command -", script + "\nexit\n", env);

    static async Task<(int ExitCode, string Output)> RunProcess(string file, string args, string? input = null, params (string Name, string Value)[] env)
    {
        return await Task.Run(() =>
        {
            try
            {
                var psi = new ProcessStartInfo(file, args) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = input != null, CreateNoWindow = true };
                foreach (var (name, value) in env) psi.Environment[name] = value;
                using var p = Process.Start(psi)!;
                if (input != null) { p.StandardInput.Write(input); p.StandardInput.Close(); }
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                return (p.ExitCode, stdout + Environment.NewLine + stderr);
            }
            catch (Exception ex) { return (-1, ex.Message); }
        });
    }

    string TrimOutput(string s) => string.Join(" ", s.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Take(3));

    void Log(string message)
    {
        if (logBox.IsDisposed) return;
        logBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    void SetStatus(string text, Color color) { statusLabel.Text = "●  " + text; statusLabel.ForeColor = color; }

    void ApplyRoundedWindow()
    {
        // Windows 11 rounded window corners; Windows keeps them for the life of the window handle, so once is enough
        try { int preference = 2; DwmSetWindowAttribute(Handle, 33, ref preference, sizeof(int)); } catch { }
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    void DragWindow(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        ReleaseCapture();
        SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x84;
        const int HTCAPTION = 2;
        const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;
        if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
        {
            base.WndProc(ref m);
            if ((int)m.Result == 0)
            {
                var p = PointToClient(new Point((int)m.LParam & 0xFFFF, (int)m.LParam.ToInt64() >> 16));
                int grip = 9;
                // the header is a native caption area, so it drags the window
                if (p.Y >= 0 && p.Y <= 102 && p.X >= grip && p.X < Width - 92) { m.Result = (IntPtr)HTCAPTION; return; }
                if (p.X <= grip && p.Y <= grip) m.Result = (IntPtr)HTTOPLEFT;
                else if (p.X >= Width - grip && p.Y <= grip) m.Result = (IntPtr)HTTOPRIGHT;
                else if (p.X <= grip && p.Y >= Height - grip) m.Result = (IntPtr)HTBOTTOMLEFT;
                else if (p.X >= Width - grip && p.Y >= Height - grip) m.Result = (IntPtr)HTBOTTOMRIGHT;
                else if (p.X <= grip) m.Result = (IntPtr)HTLEFT;
                else if (p.X >= Width - grip) m.Result = (IntPtr)HTRIGHT;
                else if (p.Y <= grip) m.Result = (IntPtr)HTTOP;
                else if (p.Y >= Height - grip) m.Result = (IntPtr)HTBOTTOM;
            }
            return;
        }
        base.WndProc(ref m);
    }
}

sealed class RoundedPanel : Panel
{
    [System.ComponentModel.DefaultValue(12)] public int CornerRadius { get; set; } = 12;
    protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // outside the rounded shape show the parent's color, then paint the card
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        Color parentColor = Parent?.BackColor ?? Color.FromArgb(10, 17, 30);
        e.Graphics.Clear(parentColor);
        using var path = MakePath(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), CornerRadius);
        using var brush = new SolidBrush(BackColor);
        e.Graphics.FillPath(brush, path);
        using var pen = new Pen(Color.FromArgb(38, 57, 79), 1f);
        e.Graphics.DrawPath(pen, path);
    }
    public static GraphicsPath MakePath(Rectangle r, int radius)
    {
        var path = new GraphicsPath(); int d = Math.Max(2, radius * 2);
        path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right-d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right-d, r.Bottom-d, d, d, 0, 90); path.AddArc(r.X, r.Bottom-d, d, d, 90, 90); path.CloseFigure(); return path;
    }
}

sealed class RoundedButton : Button
{
    [System.ComponentModel.DefaultValue(9)] public int CornerRadius { get; set; } = 9;
    public RoundedButton() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var parentBrush = new SolidBrush(Parent?.BackColor ?? SystemColors.Control))
            e.Graphics.FillRectangle(parentBrush, ClientRectangle);
        using var path = RoundedPanel.MakePath(new Rectangle(0, 0, Width - 1, Height - 1), CornerRadius);
        using var brush = new SolidBrush(BackColor);
        e.Graphics.FillPath(brush, path);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

sealed class DarkMenuRenderer(Color hover) : ToolStripProfessionalRenderer
{
    static readonly Color Line = Color.FromArgb(38, 57, 79);
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        using var b = new SolidBrush(e.Item.Selected ? hover : e.ToolStrip?.BackColor ?? hover);
        e.Graphics.FillRectangle(b, new Rectangle(Point.Empty, e.Item.Size));
    }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var p = new Pen(Line);
        e.Graphics.DrawRectangle(p, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
    }
    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var p = new Pen(Line);
        e.Graphics.DrawLine(p, 6, e.Item.Height / 2, e.Item.Width - 6, e.Item.Height / 2);
    }
}

sealed class BrandMark : Control
{
    // 128 px logo, scaled down smoothly
    static readonly Image Logo = Image.FromStream(typeof(BrandMark).Assembly.GetManifestResourceStream("logo.png")!);
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        e.Graphics.DrawImage(Logo, ClientRectangle);
    }
}

/// <summary>"GimboLocker.exe --selftest": checks what breaks silently (signature check, password handover, autostart owner); exit code 0 = all fine.</summary>
static class SelfTest
{
    public static int Run()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var failed = new List<string>();
        int count = 0;
        void Check(bool ok, string what) { count++; if (!ok) failed.Add(what); }

        // values reach PowerShell unchanged (umlauts and ’ break when sent over stdin)
        const string probe = "Käse’1";
        var ps = MainForm.RunPowerShell("'RESULT:' + (($env:GL_PW.ToCharArray() | % { [int]$_ }) -join ',')", ("GL_PW", probe)).GetAwaiter().GetResult();
        Check(ps.Output.Contains("RESULT:" + string.Join(",", probe.Select(c => (int)c))), "PowerShell-Übergabe verfälscht Zeichen: " + ps.Output.Trim());

        // the update takes only a package signed with the Gimbo key for exactly this version
        const string zip = "Gimbo-Locker-v9.9.9-Portable-win-x64.zip", sha = "301ccbf06636fbedc6fc471d684a54c0501c252c2ab2c17127b13a3fd33afe9d";
        const string good = "0JPjfQ8eQqg/Wuj9rcDgIkXnf6W0/9+Mpibd8b950PYdsHVDgBPS3Z62erVyAJEtSqlBlnwFw7g1cb3TlxmX9Q==";
        string Release(string tag, string hash, string sig) => JsonSerializer.Serialize(new { tag_name = tag, body = $"Text\n\n<!-- gimbo-signature\n{zip} {sig}\n-->", assets = new[] { new { name = zip, browser_download_url = "https://github.com/x/" + zip, digest = "sha256:" + hash } } });
        Check(AppUpdate.Parse(Release("v9.9.9", sha, good))?.Signed == true, "Update: gültige Signatur nicht erkannt");
        Check(AppUpdate.Parse(Release("v9.9.9", sha.Replace('3', '4'), good))?.Signed == false, "Update: falsche Prüfsumme gilt als signiert");
        Check(AppUpdate.Parse(Release("v9.9.9", sha, "AAAA" + good[4..]))?.Signed == false, "Update: falsche Signatur gilt als gültig");
        Check(AppUpdate.Parse(Release("v10.0.0", sha, good))?.Signed == false, "Update: altes Paket gilt als neues");
        Check(AppUpdate.Parse(Release("v9.9.9", sha, ""))?.Signed == false, "Update: fehlende Signatur gilt als gültig");
        Check(AppUpdate.ParseVersion("1.2.2+0a1b2c") == new Version(1, 2, 2), "Update: Programmversion falsch gelesen");

        // an old autostart task is taken over or deleted only if it belongs to this account
        string TaskXml(string user) => $"<Principals><Principal id=\"Author\"><UserId>{user}</UserId></Principal></Principals>";
        string me = $"{Environment.UserDomainName}\\{Environment.UserName}";
        Check(MainForm.IsMine(TaskXml(me)), "Autostart: eigenes Konto (Name) nicht erkannt");
        Check(MainForm.IsMine(TaskXml(me.ToUpperInvariant())), "Autostart: Groß-/Kleinschreibung trennt das eigene Konto");
        Check(WindowsIdentity.GetCurrent().User?.Value is not { } sid || MainForm.IsMine(TaskXml(sid)), "Autostart: eigene SID nicht erkannt");
        Check(!MainForm.IsMine(TaskXml(me + "2")), "Autostart: fremdes Konto gilt als eigenes");
        Check(!MainForm.IsMine(TaskXml("S-1-5-18")), "Autostart: SYSTEM gilt als eigenes Konto");

        foreach (var f in failed) Console.Error.WriteLine("FEHLER: " + f);
        Console.WriteLine(failed.Count == 0 ? $"Selbsttest bestanden ({count} Prüfungen)." : $"Selbsttest: {failed.Count} von {count} Prüfungen fehlgeschlagen.");
        return failed.Count == 0 ? 0 : 1;
    }
}

/// <param name="Signed">the checksum is signed with the Gimbo key; only then the update is installed</param>
sealed record AppRelease(Version Version, Uri ZipUrl, string? Sha256, bool Signed)
{
    public string VersionText => Version.ToString(3);
}

/// <summary>Update from the GitHub releases: load the ZIP, check checksum, signature and version, swap the EXE.</summary>
static partial class AppUpdate
{
    const string Repo = "Hiarni/Gimbo-Locker";
    const string ExeName = "GimboLocker.exe";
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
        foreach (var a in assets.EnumerateArray())
        {
            var name = a.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
            var url = a.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) continue;
            var digest = a.TryGetProperty("digest", out var g) ? g.GetString() : null;
            var sha = digest is not null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..].ToLowerInvariant() : null;
            // the signature counts only for a package of exactly this version (an old signed package is no new one)
            bool signed = sha is not null && name.Contains("-" + tag, StringComparison.OrdinalIgnoreCase) && IsSigned(notes, name, sha, publicKey);
            return new AppRelease(version, uri, sha, signed);
        }
        return null;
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

    /// <summary>Loads the update and puts the new EXE as "…exe.new" next to the running one. Nothing is replaced if anything is wrong.</summary>
    public static async Task<string> PrepareAsync(HttpClient http, AppRelease release, string exePath, IProgress<double> progress)
    {
        // without the Gimbo signature nothing is loaded: a hijacked GitHub account alone must not ship an update
        if (!release.Signed || release.Sha256 is not { Length: 64 } expected)
            throw new InvalidOperationException("Dieses Update hat keine gültige Gimbo-Signatur und wird darum nicht installiert. Es wurde nichts geändert.");
        var dir = Path.GetDirectoryName(exePath)!;
        var newExe = exePath + ".new";
        var download = Path.Combine(dir, $".gimbo-update-{Guid.NewGuid().ToString("N")[..6]}.zip");
        try
        {
            using (var resp = await http.GetAsync(release.ZipUrl, HttpCompletionOption.ResponseHeadersRead))
            {
                resp.EnsureSuccessStatusCode();
                var total = resp.Content.Headers.ContentLength ?? -1;
                await using var src = await resp.Content.ReadAsStreamAsync();
                await using var dst = File.Create(download);
                var buf = new byte[81920];
                long got = 0;
                int n;
                while ((n = await src.ReadAsync(buf)) > 0)
                {
                    await dst.WriteAsync(buf.AsMemory(0, n));
                    got += n;
                    if (total > 0) progress.Report(0.9 * got / total);
                }
            }
            string actual;
            await using (var fs = File.OpenRead(download)) actual = Convert.ToHexString(await SHA256.HashDataAsync(fs)).ToLowerInvariant();
            if (actual != expected)
                throw new InvalidOperationException("Das heruntergeladene Update ist beschädigt (Prüfsumme stimmt nicht). Es wurde nichts geändert.");
            DeleteFile(newExe);
            using (var zip = ZipFile.OpenRead(download))
            {
                var entry = zip.Entries.FirstOrDefault(e => e.Name.Equals(ExeName, StringComparison.OrdinalIgnoreCase))
                            ?? throw new InvalidOperationException("Im Update fehlt das Programm.");
                entry.ExtractToFile(newExe);
            }
            var info = FileVersionInfo.GetVersionInfo(newExe);
            if (new FileInfo(newExe).Length < 1_000_000 || (ParseVersion(info.ProductVersion) ?? ParseVersion(info.FileVersion)) is not { } v || v < release.Version)
                throw new InvalidOperationException($"Das Update hat nicht die erwartete Version {release.VersionText}. Es wurde nichts geändert.");
            progress.Report(1);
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

    /// <summary>Swaps the running EXE for the new one (Windows allows renaming a running EXE).</summary>
    public static void Swap(string exePath, string newExe)
    {
        var old = exePath + ".old";
        DeleteFile(old);
        File.Move(exePath, old);
        try { File.Move(newExe, exePath); }
        catch { File.Move(old, exePath); throw; }
    }

    /// <summary>The swap bypasses the setup: keep the version under "Apps" right (Inno Setup's uninstall entry).</summary>
    public static void SetInstalledVersion(string version)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{B5CD794F-32BE-450D-A795-47A73BE1A9D8}_is1", true);
            key?.SetValue("DisplayVersion", version);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException) { }
    }

    public static void CleanupOld(string exePath)
    {
        try
        {
            foreach (var f in new[] { exePath + ".old", exePath + ".new" }) DeleteFile(f);
            if (Path.GetDirectoryName(exePath) is { Length: > 0 } dir)
                foreach (var f in Directory.GetFiles(dir, ".gimbo-update-*")) DeleteFile(f);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    static void DeleteFile(string file)
    {
        if (!File.Exists(file)) return;
        var a = File.GetAttributes(file);
        if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(file, a & ~FileAttributes.ReadOnly);
        File.Delete(file);
    }
}
