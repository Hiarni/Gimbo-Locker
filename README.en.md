<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="README.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="112" alt="Gimbo Locker">

# Gimbo Locker

**Lock and unlock your BitLocker drives with one click.**

Add drives once · lock and unlock one or all · autostart with admin rights · notification area · signed updates

[Download](../../releases/latest) · [Quick start](#quick-start) · [Features](#features) · [FAQ](#faq) · [Changes](CHANGELOG.en.md)

<sub>Windows 10/11 (64-bit) · setup or portable ZIP · uses <code>manage-bde</code> and the Windows BitLocker interface · needs administrator rights · interface in German</sub>

</div>

![Gimbo Locker with three managed drives](docs/screenshots/main.png)

## Quick start

1. **Setup** (recommended): run `Gimbo-Locker-Setup-v….exe` from [Releases](../../releases/latest) (Start menu, optional desktop icon,
   uninstall under "Apps"). **Portable**: unpack `Gimbo-Locker-v…-Portable-win-x64.zip` and start `GimboLocker.exe`.
2. Under **Laufwerk hinzufügen** (add drive) pick an unlocked BitLocker drive and press **Hinzufügen** (add).
3. **Sperren** (lock) on a drive or **Alle sperren** (lock all). To open it, **Entsperren** (unlock) and enter the BitLocker password.

> If Windows shows a SmartScreen warning: *More info* → *Run anyway*. The administrator prompt is needed because Windows only lets
> programs lock BitLocker drives that way.
> The SHA-256 checksums of both files are listed in the release notes. Since 1.1.6 they are also signed with the Gimbo key;
> Gimbo Locker installs only updates with a valid signature.

## Features

| Area | What it does |
|---|---|
| **Drives** | Add BitLocker drives once, the list is saved. At the top the number of managed and locked drives, per drive its state (Gesperrt = locked, Entsperrt = unlocked). **Aktualisieren** (refresh) reloads choice and state, **Entfernen** (remove) only takes a drive off the list (it stays as it is) |
| **Lock** | One drive or **Alle sperren** (lock all), after a confirmation. Locks with `manage-bde -lock … -ForceDismount` and then checks that the drive really is locked |
| **Unlock** | One drive or **Alle entsperren** (unlock all): asks for the password of each locked drive in turn, again after a wrong one; **Abbrechen** (cancel) ends the round |
| **Automatic** | **Beim Programmstart automatisch sperren** (lock all listed drives without asking when the program starts) and **Nach Abschluss automatisch schließen** (close when done, after 3 seconds to 5 minutes) |
| **Start with Windows** | **Mit Windows starten (mit Adminrechten)** creates a Task Scheduler task: Gimbo Locker starts at sign-in without a User Account Control prompt. Per Windows account, setup only. Plus **Minimiert starten** (start minimized) |
| **Notification area** | **Beim Schließen in den Infobereich** (close to the notification area): × only hides the window. A click on the icon opens it, its menu has lock all, unlock all, *Nach Updates suchen* (check for updates) and exit. A second start brings the running window to the front |
| **Updates** | Asks GitHub for a new version at startup; then **Update X.Y.Z** shows at the top right. A click downloads the portable ZIP, checks SHA-256 checksum, Gimbo signature and version, swaps the EXE and restarts. By hand from the notification area |
| **Log** | Every action with its time in the log at the bottom of the window, errors with the reason |

## You can rely on this

- **Passwords stay in the program:** they never go through a command line and are neither saved nor logged.
- **Locking is checked:** a drive shows as locked only once Windows reports it locked.
- **Signed updates only:** if checksum, signature or version don't match, everything stays as it was.
- **Helpers only from Windows:** `manage-bde`, PowerShell and the Task Scheduler always run from the Windows folder.
- **No account, no telemetry.** The only connection is to GitHub (update check).

## FAQ

**Which drives can be locked?**
BitLocker-encrypted data and removable drives. The Windows drive (usually C:) cannot be locked while Windows is running; the lock
then fails and the log shows why.

**What does "ForceDismount" mean?**
The drive is locked even if programs are still using it. Save open files first, otherwise unsaved changes are lost.

**Why doesn't "Mit Windows starten" work with the portable version?**
The task starts the EXE with admin rights at every sign-in. In a folder like "Downloads" any program could swap it and get
admin rights unnoticed. So autostart only comes with the setup, which always installs Gimbo Locker under "Program Files".

**Which account does autostart apply to?**
The account that confirms the admin rights. On a standard account that is the admin account whose password you enter in the prompt.

**Where are the settings stored?**
In `%APPDATA%\GimboLocker`: `volumes.json` (listed drives) and `settings.json` (options). Uninstalling keeps them but removes
the autostart task.

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Locker"></p>

## License and legal

- **License:** Gimbo Locker is under the [MIT License](LICENSE). Use, change and share it, as long as the copyright notice stays. The software is provided without warranty.
- **Recovery key:** keep the BitLocker recovery key of every drive in a safe place. Gimbo Locker cannot replace a forgotten password.
- **Privacy:** no telemetry, no account. The program connects only to GitHub (update check).
- **Trademarks:** Microsoft, Windows and BitLocker are trademarks of the Microsoft group of companies. Gimbo Locker is not affiliated with Microsoft.

## Building

```powershell
dotnet publish GimboLocker.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Needs the .NET 10 SDK (or run `BUILD-EXE.bat`). Result: `publish\GimboLocker.exe`, a single EXE with .NET built in.
The setup is built with [Inno Setup 6](https://jrsoftware.org/isinfo.php): `ISCC /DAppVersion=X.Y.Z GimboLocker.iss`. Releases are built by the GitHub workflow.

---

<div align="center"><sub>Made by <a href="https://github.com/Hiarni">Hiarni</a> · <a href="LICENSE">MIT License</a></sub></div>
