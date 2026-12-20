<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="Gimbo Locker">

# Changes

**Everything new in Gimbo Locker, newest version first.**

[README](README.en.md)

</div>

## 1.2.2

- Runs on .NET 10: the built-in .NET runtime gets security updates again (.NET 8 is no longer maintained since November 2026). The program file is also almost 20 MB smaller

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-en-3.svg" alt="3 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Updates-14B8A6?style=flat-square" alt="Updates"></picture> | With **Beim Programmstart automatisch sperren** and **Nach Abschluss automatisch schließen** (lock at start, close when done), an update now gets through: the check runs during the lock, and with an update the window stays open |
| <picture><img src="https://img.shields.io/badge/Updates-14B8A6?style=flat-square" alt="Updates"></picture> | **Nach Updates suchen** (check for updates) reports back after 30 seconds at most on a stalled connection instead of showing nothing for up to 15 minutes |
| <picture><img src="https://img.shields.io/badge/Security-EF4444?style=flat-square" alt="Security"></picture> | Every release tests itself before it is published (signature check, password handover, autostart account), and the build only uses pinned components |

</details>

## 1.2.1

- New app icon without the small G: just the padlock on the steel tile, in the setup too

## 1.2.0

- Updates right from the app: at startup Gimbo Locker checks GitHub for a new version, then **Update X.Y.Z** shows at the top right. Only a package with a valid Gimbo signature, matching checksum and version is installed; the app then restarts
- New in the notification area menu: **Nach Updates suchen** (check for updates)

## 1.1.6

- Releases are now signed: the SHA-256 checksums of setup and ZIP are listed in the release notes and signed with the Gimbo key. A hijacked GitHub account alone can no longer pass off a fake release as genuine

## 1.1.5

- "Start with Windows" now works per Windows account: two accounts on one PC no longer overwrite each other's autostart. The existing autostart is taken over on first start by the account it belongs to

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-en-3.svg" alt="3 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Drives-0EA5E9?style=flat-square" alt="Drives"></picture> | If the drive list can't be saved (e.g. the file is read-only), the log reports it instead of a crash window |
| <picture><img src="https://img.shields.io/badge/Drives-0EA5E9?style=flat-square" alt="Drives"></picture> | Adding or removing a drive while an action runs asks you to wait instead of leaving a card stuck at "Prüfe…" (checking) |
| <picture><img src="https://img.shields.io/badge/Minor-64748B?style=flat-square" alt="Minor"></picture> | Locking and unlocking finish a quarter of a second sooner |

</details>

## 1.1.4

- The program file is now called `GimboLocker.exe` instead of `GIMBO-LOCKER.exe` (like `GimboWall.exe`). The setup removes the old file, and an existing autostart is pointed to the new one on first start

## 1.1.3

- Safer with admin rights: Gimbo Locker now starts its helper programs only from the Windows folder, and autostart with admin rights is only available in the installed version
- Unlocking now also works with umlauts and special characters such as ä, ß or ’ in the password

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-en-8.svg" alt="8 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Security-EF4444?style=flat-square" alt="Security"></picture> | A same-named foreign EXE next to Gimbo Locker (e.g. in Downloads) is no longer started with admin rights instead of manage-bde, PowerShell or schtasks |
| <picture><img src="https://img.shields.io/badge/Security-EF4444?style=flat-square" alt="Security"></picture> | "Mit Windows starten" refuses the portable EXE: in a freely writable folder anyone could swap it and have it start as admin at every sign-in |
| <picture><img src="https://img.shields.io/badge/Unlock-F59E0B?style=flat-square" alt="Unlock"></picture> | Passwords with umlauts or ’ arrived garbled and were always rejected |
| <picture><img src="https://img.shields.io/badge/Setup-10B981?style=flat-square" alt="Setup"></picture> | Autostart also works when the path to the EXE contains umlauts (e.g. C:\Users\Jürgen) |
| <picture><img src="https://img.shields.io/badge/Status-3B82F6?style=flat-square" alt="Status"></picture> | Locked or unlocked is now detected on Windows in any language, not only German and English |
| <picture><img src="https://img.shields.io/badge/Window-8B5CF6?style=flat-square" alt="Window"></picture> | After "Minimiert starten" the window opens at the right height, no more cut-off drive card |
| <picture><img src="https://img.shields.io/badge/Unlock-F59E0B?style=flat-square" alt="Unlock"></picture> | Locking and unlocking no longer run at the same time (e.g. lock at start and "Alle entsperren" in the notification area) |
| <picture><img src="https://img.shields.io/badge/Setup-10B981?style=flat-square" alt="Setup"></picture> | The setup always installs under "Program Files" |

</details>

## 1.1.2

- The portable version now comes as a ZIP like Gimbo Wall: `Gimbo-Locker-v…-Portable-win-x64.zip` with `GIMBO-LOCKER.exe` and the license

## 1.1.1

- New setup: installs Gimbo Locker under Program Files with a Start menu entry, optional desktop shortcut, uninstall under "Apps" (also removes the autostart task)
- The EXE without installation is now called `Gimbo-Locker-v…-Portable-win-x64.exe`

## 1.1.0

- Drives can now be unlocked too: one at a time or all in turn, with a BitLocker password prompt in the style of the app
- Start with Windows: a Task Scheduler task starts Gimbo Locker at sign-in with admin rights, without a prompt
- Icon in the notification area with a menu (open, lock all, unlock all, exit), close to the notification area and start minimized
- "Lock on start" is now called "Lock when the program starts"
- A second start opens the window that is already running instead of starting Gimbo Locker twice

## 1.0.0

- Gimbo Locker is now part of the Gimbo family: first version with its own repo, README and changelog
- New app icon in the Gimbo style (padlock on steel blue, small G) for the EXE, window, taskbar and the app header; small sizes drawn pixel-exact
- Add BitLocker drives, lock one or all at once and verify the lock afterwards
- Optionally lock on start and close by itself when done (3 seconds to 5 minutes)
