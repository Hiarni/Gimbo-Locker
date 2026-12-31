<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="README.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="112" alt="Gimbo Locker">

# Gimbo Locker

**Lock and unlock your BitLocker drives with one click.**

Add drives once · lock and unlock one or all · autostart with admin rights · notification area · signed updates

![Version](https://img.shields.io/github/v/release/Hiarni/Gimbo-Locker?label=Version&color=5b6cff)
![Windows](https://img.shields.io/badge/Windows-10%2F11-0078d4?logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHZpZXdCb3g9JzAgMCAyNCAyNCcgZmlsbD0nd2hpdGUnPjxwYXRoIGQ9J00zIDNoMThhMSAxIDAgMCAxIDEgMXYxMmExIDEgMCAwIDEtMSAxaC03djJoM3YySDd2LTJoM3YtMkgzYTEgMSAwIDAgMS0xLTFWNGExIDEgMCAwIDEgMS0xem0xIDJ2MTBoMTZWNXonLz48L3N2Zz4%3D&logoColor=white)
![.NET](https://img.shields.io/badge/.NET_10-WPF-512bd4?logo=dotnet&logoColor=white)
![License](https://img.shields.io/badge/License-MIT-f5a623)

[**Download**](../../releases/latest) · [**All versions**](../../releases) · [**Changelog**](CHANGELOG.en.md)

<sub>Windows 10/11 (64-bit) · setup or portable ZIP · uses <code>manage-bde</code> and the Windows BitLocker interface · needs administrator rights · German and English · light, warm and dark</sub>

</div>

![Gimbo Locker with three managed drives](docs/screenshots/en/laufwerke.png)

<table>
<tr>
<td><img src="docs/screenshots/en/einstellungen.png" alt="Settings"></td>
<td><img src="docs/screenshots/en/karte.png" alt="Card in the notification area"></td>
</tr>
<tr>
<td><img src="docs/screenshots/en/laufwerke-warm.png" alt="Warm theme"></td>
<td><img src="docs/screenshots/en/laufwerke-hell.png" alt="Light theme"></td>
</tr>
</table>

<details>
<summary><b>More views</b></summary>

<table>
<tr>
<td><img src="docs/screenshots/en/protokoll.png" alt="Log"></td>
<td><img src="docs/screenshots/en/update.png" alt="Update page with what is new and the changelog"></td>
<td><img src="docs/screenshots/en/seitenleiste-schmal.png" alt="Sidebar with icons only"></td>
</tr>
<tr>
<td><img src="docs/screenshots/en/kennwort.png" alt="Password prompt when unlocking"></td>
<td><img src="docs/screenshots/en/menue.png" alt="Menu in the notification area"></td>
<td><img src="docs/screenshots/en/meldung.png" alt="Notification after locking"></td>
</tr>
</table>

</details>

## Quick start

1. Run the **setup** (recommended) from [Releases](../../releases/latest), or unzip the **portable ZIP** and start `GimboLocker.exe`.
   The setup adds a Start menu entry and, if you like, an icon on the desktop; uninstall it under “Apps”.
2. Under **Add a drive** pick a BitLocker drive and press **Add**.
3. **Lock** or **Lock all**. To open, press **Unlock** and enter the BitLocker password.

> On a SmartScreen warning: *More info* → *Run anyway*. Admin rights are needed because Windows only lets BitLocker drives be locked that way.

## Features

| Area | What it does |
|---|---|
| **Overview** | Ring and list show what is locked and what is open; **Refresh** reads the status again |
| **Add** | BitLocker drives that are already locked can be chosen too and unlocked right after |
| **Lock** | One or all, several can be cancelled; afterwards it checks that the drive is really locked. Drives that are not connected are skipped |
| **Unlock** | One or all, asking for each drive's password in turn; if it was wrong, it asks again |
| **Automatic** | Lock when the program starts, close by itself after locking (3 seconds to 5 minutes, can be cancelled). If an update is ready, the program stays open |
| **Autostart** | Start with Windows, with admin rights and without a UAC prompt, minimized if you like |
| **Notification area** | A click shows a card where all drives can be locked and unlocked, a double click the window, a right click the menu, also with **Check for updates**. If you like, closing moves the program to the notification area |
| **Notifications** | Report the result while the window is closed; can be switched off |
| **Updates** | Checks at startup or only at the push of a button, shows what is new and installs only after your OK, signed packages only. The changelog is in the program too |
| **Log** | Every action with its time, errors with the reason, ready to copy |
| **Theme** | Light, warm, dark or automatically light and dark like Windows; applies at once, also to card, menu and notifications. **Warm** is a light theme in linen and brown. Dark is the default, change it under **Settings**, **General** |
| **Language** | German, English or same as Windows, switched without a restart |
| **Sidebar** | With labels or narrow with icons only, switched with the small button at the bottom of the bar |
| **Window** | Can be maximised and remembers its size and position; a second start brings the running window to the front |

## What works and what doesn't

- **Works:** BitLocker-encrypted data and removable drives, unlocking with a password.
- **Doesn't work:** the Windows drive (usually C:) while Windows runs, unlocking with a recovery key or smart card.
- **ForceDismount:** Drives are locked even with open files. Save first, or changes are lost.
- **Autostart only with the setup:** someone could swap a portable EXE in a freely writable folder and so gain admin rights.
  Autostart applies to the account that confirms the admin rights.
- **Drive list and settings** are in `%APPDATA%\GimboLocker`. Uninstalling keeps them and removes the autostart task.
  If one of the files cannot be read, it is kept as `.bad` before the next save.

## You can rely on this

Gimbo Locker runs with admin rights, so it handles passwords and updates with care.

- **Passwords** never go through a command line and are neither stored nor logged.
- **Locking is verified:** a drive counts as locked only once Windows reports it.
- **Only signed updates:** if the checksum, Gimbo signature or version don't match, nothing changes.
- **Helper programs** (`manage-bde`, PowerShell, Task Scheduler) run only from the Windows folder, PowerShell only with the modules of Windows.
- **Servers:** Gimbo Locker talks only to GitHub (`api.github.com` for the update check, `github.com` and `*.githubusercontent.com` for the download). No account, no telemetry.

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Locker"></p>

## License and legal

- **License:** [MIT](LICENSE), without warranty.
- **Third-party parts:** the EXE contains the .NET runtime, WPF-UI and Fluent icons (all MIT, see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)), the setup is built with [Inno Setup](https://jrsoftware.org/isinfo.php); their terms apply as well. Nothing is downloaded except its own updates.
- **Only with permission:** only lock and unlock drives you own or have permission for.
- **Recovery key:** keep it safe. Gimbo Locker can't replace a forgotten password.
- **Trademarks:** Microsoft, Windows and BitLocker are trademarks of Microsoft. Gimbo Locker is not affiliated with Microsoft.

## Building

```powershell
dotnet publish GimboLocker.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Needs the .NET 10 SDK (or `BUILD-EXE.bat`). The setup needs a second publish without `IncludeNativeLibrariesForSelfExtract` to `publish-setup`; then it is built with `ISCC /DAppVersion=<version> GimboLocker.iss`, releases by the workflow.

---

<div align="center"><sub>Made by <a href="https://github.com/Hiarni">Hiarni</a> · <a href="LICENSE">MIT License</a></sub></div>
