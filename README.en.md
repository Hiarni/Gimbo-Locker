<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="README.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="112" alt="Gimbo Locker">

# Gimbo Locker

**Lock and unlock your BitLocker drives with one click.**

Add drives once · lock and unlock one or all · status at a glance · autostart with admin rights · notification area · signed updates · log

[Download](../../releases/latest) · [Build](#build) · [How it works](#how-it-works) · [FAQ](#faq) · [Changes](CHANGELOG.en.md)

<sub>Windows 10/11 (64-bit) · setup or portable ZIP · uses <code>manage-bde</code> and the Windows BitLocker interface · needs administrator rights · interface in German</sub>

</div>

![Gimbo Locker with three managed drives](docs/screenshots/main.png)

## How it works

1. From [Releases](../../releases/latest) download **`Gimbo-Locker-Setup-v….exe`** and install it (Start menu, optional desktop icon,
   uninstall under "Apps"), or unpack the **portable** `Gimbo-Locker-v…-Portable-win-x64.zip` and start `GimboLocker.exe` without installing.
   Gimbo Locker asks for administrator rights; without them no drive can be locked.
   If Windows warns (SmartScreen): *More info › Run anyway*.
   The SHA-256 checksums of both files are listed in the release notes, signed with the Gimbo key since 1.1.6.
2. Under **Laufwerk hinzufügen** (add drive) pick an unlocked BitLocker drive and press **Hinzufügen**. The list is remembered.
   **Aktualisieren** (refresh) reloads the drive choice and the status of all listed drives.
3. **Sperren** (lock) on a drive or **Alle sperren** (lock all) for every listed drive. Gimbo Locker asks first, locks with
   `manage-bde -lock … -ForceDismount` and then checks that the drive really is locked.
4. **Entsperren** (unlock) on a locked drive asks for its BitLocker password. **Alle entsperren** (unlock all) asks for each
   locked drive in turn; **Abbrechen** (cancel) ends the round. A wrong password is asked again.

More options:

- **Beim Programmstart automatisch sperren** (lock when the program starts): every start of Gimbo Locker locks all listed drives without asking.
- **Nach Abschluss automatisch schließen** (close when done): once everything is locked, the window closes after the chosen time (3 seconds to 5 minutes).
- **Mit Windows starten (mit Adminrechten)** (start with Windows): creates a Task Scheduler task that starts Gimbo Locker at your
  sign-in with admin rights, without a User Account Control prompt. Turning it off removes the task. Only with the
  installed version (setup). Applies to the account that confirms the admin rights; on a standard account that is the admin
  account whose password you enter in the prompt.
- **Minimiert starten** (start minimized): the window starts minimized, together with the option below hidden in the notification area.
- **Beim Schließen in den Infobereich** (close to the notification area): × and the automatic close only hide the window. A click on the
  icon in the notification area opens it again; its menu has lock all, unlock all, check for updates and exit.

**Updates:** at startup Gimbo Locker asks GitHub for a new version. If there is one, **Update X.Y.Z** shows at the top right
and the log says so. A click downloads the portable ZIP, checks checksum (SHA-256), Gimbo signature and version, swaps the
EXE and restarts; if anything doesn't match, everything stays as it was. By hand: notification area → *Nach Updates suchen* (check for updates).

## FAQ

**Why does Gimbo Locker need administrator rights?**
Windows only lets programs lock BitLocker drives and read their status with admin rights.

**Which drives can be locked?**
BitLocker-encrypted data and removable drives. The Windows drive (usually C:) cannot be locked while Windows is running; the lock
then fails and the log shows why.

**What does "ForceDismount" mean?**
The drive is locked even if programs are still using it. Save open files first, otherwise unsaved changes are lost.

**Why doesn't "Mit Windows starten" work with the portable version?**
The task starts the EXE with admin rights at every sign-in. In a folder like "Downloads" any program could swap it and get
admin rights unnoticed. So autostart only comes with the setup, which always installs Gimbo Locker under "Program Files".

**Where are the settings stored?**
In `%APPDATA%\GimboLocker`: `volumes.json` (listed drives) and `settings.json` (options); uninstalling keeps them but removes the autostart task. "Entfernen" (remove) only takes a drive off
the list; it is not unlocked.

## Build

1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
2. Run `BUILD-EXE.bat`. The result is `publish\GimboLocker.exe` (a single EXE with .NET built in).
3. The setup is built with [Inno Setup 6](https://jrsoftware.org/isinfo.php): `ISCC /DAppVersion=X.Y.Z GimboLocker.iss`. Releases are built by the GitHub workflow.

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Locker"></p>

## License and legal

- [MIT License](LICENSE) © 2026 Hiarni.
- Provided without warranty. Keep the BitLocker recovery key of every drive in a safe place.
- Microsoft, Windows and BitLocker are trademarks of the Microsoft group of companies. Gimbo Locker is not affiliated with Microsoft.
