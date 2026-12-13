using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;

namespace GimboLocker;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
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
    readonly string configDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GimboLocker");
    string ConfigPath => Path.Combine(configDir, "volumes.json");
    string SettingsPath => Path.Combine(configDir, "settings.json");
    bool autoClose = false;
    bool autoLockOnStart = false;
    int autoCloseSeconds = 5;
    readonly CheckBox autoLockCheck = new() { Text = "Beim Start automatisch sperren", AutoSize = true, ForeColor = Color.FromArgb(190, 205, 220), BackColor = Color.Transparent, Font = new Font("Segoe UI", 8) };
    readonly CheckBox autoCloseCheck = new() { Text = "Nach Abschluss automatisch schließen", AutoSize = true, ForeColor = Color.FromArgb(190, 205, 220), BackColor = Color.Transparent, Font = new Font("Segoe UI", 8) };
    readonly ComboBox closeDelay = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 92, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(23, 39, 60), ForeColor = Color.White, Font = new Font("Segoe UI", 9), DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 24 };

    readonly FlowLayoutPanel volumeList = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 0, 8, 0) };
    readonly ComboBox drivePicker = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180, Font = new Font("Segoe UI", 10), FlatStyle = FlatStyle.Flat, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 24 };
    Label countLabel = new();
    Label securedLabel = new();
    readonly Label statusLabel = new();
    readonly TextBox logBox = new();
    readonly List<string> managed = new();
    readonly Dictionary<string, string> states = new();
    bool busy;
    const int BaseWindowHeight = 610; // Volume-Management-Bereich mit rund einem Drittel weniger Grund-Leerraum
    const int PerVolumeGrowth = 78;
    bool adjustingWindowSize;

    public MainForm()
    {
        Text = "GIMBO LOCKER";
        FormBorderStyle = FormBorderStyle.None;
        MinimumSize = new Size(850, 650);
        Padding = new Padding(1);
        SetStyle(ControlStyles.ResizeRedraw, true);
        Size = new Size(1000, 720);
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
        Resize += (_, _) => ApplyRoundedWindow();
        ApplyRoundedWindow();
        LoadConfig();
        LoadSettings();
        autoLockCheck.Checked = autoLockOnStart;
        autoCloseCheck.Checked = autoClose;
        if (!closeDelay.Items.Contains(autoCloseSeconds)) closeDelay.Items.Add(autoCloseSeconds);
        closeDelay.SelectedItem = autoCloseSeconds;
        RefreshDrives();
        Shown += async (_, _) => await StartupSequence();
        Log("GIMBO LOCKER gestartet. Administratorrechte aktiv.");
    }

    void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(26, 22, 26, 20) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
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
        header.Controls.AddRange(new Control[] { close, minimize });
        header.Resize += (_, _) => { close.Location = new Point(header.Width - close.Width, 4); minimize.Location = new Point(header.Width - 82, 4); };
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
        drivePicker.FlatStyle = FlatStyle.Flat;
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
        autoLockCheck.Location = new Point(0, 73);
        autoLockCheck.Checked = autoLockOnStart;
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
        autoCloseCheck.Checked = autoClose;
        autoCloseCheck.CheckedChanged += (_, _) => { autoClose = autoCloseCheck.Checked; SaveSettings(); };
        var delayCaption = new Label { Text = "SCHLIESSEN NACH", ForeColor = muted, AutoSize = true, Font = new Font("Segoe UI", 7, FontStyle.Bold), Location = new Point(390, 73) };
        // Plain, flat seconds selector: no rounded backdrop or extra host panel.
        closeDelay.Location = new Point(390, 91);
        closeDelay.Size = new Size(116, 34);
        closeDelay.Height = 34;
        closeDelay.BackColor = bg;
        closeDelay.ItemHeight = 28;
        foreach (var seconds in new[] { 3, 5, 10, 15, 30, 60, 120, 300 }) closeDelay.Items.Add(seconds);
        if (!closeDelay.Items.Contains(autoCloseSeconds)) closeDelay.Items.Add(autoCloseSeconds);
        closeDelay.SelectedItem = autoCloseSeconds;
        closeDelay.DrawItem += (_, e) =>
        {
            if (e.Index < 0) return;
            using var back = new SolidBrush(e.State.HasFlag(DrawItemState.Selected) ? Color.FromArgb(34, 57, 82) : bg);
            e.Graphics.FillRectangle(back, e.Bounds);
            TextRenderer.DrawText(e.Graphics, closeDelay.Items[e.Index]?.ToString() + " Sek.", closeDelay.Font,
                Rectangle.Inflate(e.Bounds, -10, 0), Color.FromArgb(235, 243, 250), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        closeDelay.SelectedIndexChanged += (_, _) => { if (closeDelay.SelectedItem is int n) { autoCloseSeconds = n; SaveSettings(); } };
        actions.Resize += (_, _) => lockAll.Location = new Point(actions.Width - lockAll.Width, 25);
        actions.Controls.AddRange(new Control[] { addLabel, drivePicker, add, refresh, lockAll, autoLockCheck, autoCloseCheck, delayCaption, closeDelay });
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
        await RefreshStatusesAsync();
        if (autoLockOnStart && managed.Count > 0)
        {
            Log("Automatische Startsperre aktiviert.");
            await LockAll(false);
        }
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
        Directory.CreateDirectory(configDir);
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(managed, new JsonSerializerOptions { WriteIndented = true }));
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
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new AppSettings { AutoClose = autoClose, AutoLockOnStart = autoLockOnStart, AutoCloseSeconds = autoCloseSeconds }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) { Log("Einstellungen konnten nicht gespeichert werden: " + ex.Message); }
    }

    sealed class AppSettings
    {
        public bool AutoClose { get; set; }
        public bool AutoLockOnStart { get; set; }
        public int AutoCloseSeconds { get; set; } = 5;
    }

    async Task AutoCloseIfEnabled()
    {
        if (!autoClose) return;
        int seconds = autoCloseSeconds;
        Log($"Automatisches Schließen in {seconds} Sekunde(n) …");
        SetStatus($"SCHLIESST IN {seconds}S", green);
        for (int remaining = seconds; remaining > 0; remaining--)
        {
            SetStatus($"SCHLIESST IN {remaining}S", green);
            await Task.Delay(1000);
        }
        Close();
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
        foreach (var d in DriveInfo.GetDrives().Where(d => d.IsReady))
        {
            string key = d.Name.TrimEnd('\\').ToUpperInvariant();
            if (!managed.Contains(key))
                drivePicker.Items.Add($"{key}  —  {SafeDriveLabel(d)}");
        }
        if (drivePicker.Items.Count > 0) drivePicker.SelectedIndex = 0;
        else drivePicker.Text = "Keine weiteren Laufwerke";
    }

    string SafeDriveLabel(DriveInfo d)
    {
        try { return string.IsNullOrWhiteSpace(d.VolumeLabel) ? "Lokales Volume" : d.VolumeLabel; }
        catch { return "Volume"; }
    }

    void AddDrive()
    {
        if (drivePicker.SelectedItem == null) { MessageBox.Show("Es ist kein weiteres bereitgestelltes Laufwerk verfügbar.", "GIMBO LOCKER"); return; }
        string drive = NormalizeDrive(drivePicker.SelectedItem.ToString()!.Split(' ')[0]);
        if (drive == "" || managed.Contains(drive)) return;
        managed.Add(drive);
        SaveConfig(); Log($"{drive} zur Verwaltung hinzugefügt.");
        RefreshDrives(); RefreshStatuses();
    }

    void RemoveDrive(string drive)
    {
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
            states.Clear();
            foreach (var d in managed)
            {
                var result = await RunManageBde("-status " + d);
                states[d] = ParseLockState(result.Output);
                if (result.ExitCode != 0 && states[d] == "Unbekannt") states[d] = "Fehler";
            }
            RenderVolumes();
        }
        finally { busy = false; }
    }

    string ParseLockState(string output)
    {
        if (Regex.IsMatch(output, @"(Lock Status:\s*Locked|Sperrungsstatus:\s*Gesperrt)", RegexOptions.IgnoreCase)) return "Gesperrt";
        if (Regex.IsMatch(output, @"(Lock Status:\s*Unlocked|Sperrungsstatus:\s*Entsperrt)", RegexOptions.IgnoreCase)) return "Entsperrt";
        return "Unbekannt";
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
            var stateLabel = new Label { Text = "●  " + state.ToUpperInvariant(), Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = state == "Gesperrt" ? green : state == "Entsperrt" ? Color.FromArgb(251, 191, 36) : Color.OrangeRed, AutoSize = true, Location = new Point(145, 23) };
            var remove = MakeButton("Entfernen", Color.FromArgb(63, 40, 48), Color.FromArgb(252, 165, 165), 94);
            remove.Location = new Point(card.Width - 108, 18); remove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            remove.Click += (_, _) => RemoveDrive(d);
            var lockBtn = MakeButton("Sperren", Color.FromArgb(20, 91, 83), green, 90);
            lockBtn.Location = new Point(card.Width - 210, 18); lockBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lockBtn.Enabled = state != "Gesperrt" && state != "Prüfe…";
            lockBtn.Click += async (_, _) => await LockOne(d);
            card.Controls.AddRange(new Control[] { drive, desc, stateLabel, lockBtn, remove });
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
                card.Width = width;
                foreach (Control child in card.Controls)
                {
                    if (child is Button button && (button.Text == "Sperren" || button.Text == "Entfernen"))
                    {
                        button.Left = button.Text == "Entfernen" ? card.Width - 108 : card.Width - 210;
                    }
                }
            }
        }
    }

    async Task LockOne(string drive)
    {
        if (MessageBox.Show($"Soll {drive} jetzt mit BitLocker gesperrt werden?\n\nAchtung: Offene Dateien und Zugriffe können durch ForceDismount unterbrochen werden.", "BitLocker-Laufwerk sperren", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        await LockDrive(drive);
        await RefreshAfterLock();
        if (states.GetValueOrDefault(drive) == "Gesperrt") await AutoCloseIfEnabled();
    }

    async Task LockAll(bool askConfirmation = true)
    {
        if (managed.Count == 0) { MessageBox.Show("Bitte zuerst Laufwerke hinzufügen."); return; }
        var targets = managed.Where(d => states.GetValueOrDefault(d) != "Gesperrt").ToList();
        if (targets.Count == 0)
        {
            if (askConfirmation) MessageBox.Show("Alle verwalteten Laufwerke sind bereits gesperrt.");
            else if (autoClose) await AutoCloseIfEnabled();
            return;
        }
        if (askConfirmation && MessageBox.Show($"Folgende Laufwerke werden gesperrt:\n\n{string.Join(", ", targets)}\n\nOffene Zugriffe können unterbrochen werden. Fortfahren?", "Alle Laufwerke sperren", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        foreach (var d in targets) await LockDrive(d);
        await RefreshAfterLock();
        if (targets.All(d => states.GetValueOrDefault(d) == "Gesperrt")) await AutoCloseIfEnabled();
    }

    async Task LockDrive(string drive)
    {
        SetStatus("SPERRE LÄUFT…", cyan);
        Log($"Sperre {drive} …");
        var result = await RunManageBde("-lock " + drive + " -ForceDismount");
        var verify = await RunManageBde("-status " + drive);
        string state = ParseLockState(verify.Output);
        states[drive] = state;
        if (state == "Gesperrt") Log($"ERFOLG: {drive} wurde gesperrt und der Status bestätigt.");
        else Log($"FEHLER: Sperrung von {drive} nicht bestätigt. {TrimOutput(result.Output)}");
    }

    async Task RefreshAfterLock()
    {
        RenderVolumes();
        SetStatus("STATUS AKTUALISIERT", green);
        RefreshDrives();
        await Task.Delay(250);
    }

    async Task<(int ExitCode, string Output)> RunManageBde(string args)
    {
        return await Task.Run(() =>
        {
            try
            {
                var psi = new ProcessStartInfo("manage-bde.exe", args) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
                using var p = Process.Start(psi)!;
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
        if (Width < 2 || Height < 2) return;
        // Use Windows' native anti-aliased rounded window corners where supported.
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
                // Header is a native caption area, so dragging works even on labels and empty header space.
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
    public int CornerRadius { get; set; } = 12;
    protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Outside the rounded shape, show the actual parent surface (not a same-color
        // rectangular backdrop). Then paint only the rounded card itself.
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
    public int CornerRadius { get; set; } = 9;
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

sealed class BrandMark : Control
{
    // app logo (small family icon without G, 128 px), scaled down smoothly to any size
    static readonly Image Logo = Image.FromStream(typeof(BrandMark).Assembly.GetManifestResourceStream("logo.png")!);
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        e.Graphics.DrawImage(Logo, ClientRectangle);
    }
}
