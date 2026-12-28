<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="Gimbo Locker">

# Changes

**Everything new in Gimbo Locker, newest version first.**

[README](README.en.md)

</div>

## 1.4.0

- **Choose the theme:** light, warm, dark or automatically light and dark like Windows; applies at once, also to card, menu and notifications
- **Warm** is a new light theme in linen and brown, matching Gimbo Backup
- Dark stays the default; change it under “Settings”, “General”

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Updates-3B82F6?style=flat-square" alt="Updates"></picture> | If an update fails, the message also names a drive that stayed open |

</details>

## 1.3.0

- New interface in the style of Gimbo Bench: overview with a ring, separate pages for **Log** and **Settings**
- Interface in **German and English**, switched without a restart
- Sidebar with labels, or narrow with icons only
- At the icon in the notification area: a card with all drives and a new menu
- Notifications while the window is closed (can be switched off)
- Automatic closing, locking several drives and updates can be cancelled
- Updates only by hand if you like; news and changelog are inside the program
- The window can be maximised and remembers its size and position

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-en-12.svg" alt="12 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Drives-0EA5E9?style=flat-square" alt="Drives"></picture> | The choice under “Add a drive” stays after a refresh |
| <picture><img src="https://img.shields.io/badge/Drives-0EA5E9?style=flat-square" alt="Drives"></picture> | A drive without password protection gets its own message when unlocking instead of just a number |
| <picture><img src="https://img.shields.io/badge/Drives-0EA5E9?style=flat-square" alt="Drives"></picture> | Right after the start, “Lock all” and “Unlock all” wait for the checked status |
| <picture><img src="https://img.shields.io/badge/Drives-0EA5E9?style=flat-square" alt="Drives"></picture> | “Lock all” checks the status first and also catches drives unlocked outside the program |
| <picture><img src="https://img.shields.io/badge/Drives-0EA5E9?style=flat-square" alt="Drives"></picture> | An unplugged drive no longer counts as a failure when locking |
| <picture><img src="https://img.shields.io/badge/Drives-0EA5E9?style=flat-square" alt="Drives"></picture> | If Windows does not answer, waiting ends after two minutes with a message |
| <picture><img src="https://img.shields.io/badge/Window-8B5CF6?style=flat-square" alt="Window"></picture> | Automatic closing also stops while only a question is open |
| <picture><img src="https://img.shields.io/badge/Autostart-F59E0B?style=flat-square" alt="Autostart"></picture> | If setting it up fails, the log has the reason instead of a success message |
| <picture><img src="https://img.shields.io/badge/Settings-10B981?style=flat-square" alt="Settings"></picture> | A damaged settings or drive file is kept as a copy |
| <picture><img src="https://img.shields.io/badge/Updates-3B82F6?style=flat-square" alt="Updates"></picture> | If the new portable version does not start, the old one comes back |
| <picture><img src="https://img.shields.io/badge/Security-EF4444?style=flat-square" alt="Security"></picture> | The installed version updates through the signed setup; all its program files are in the protected program folder |
| <picture><img src="https://img.shields.io/badge/Security-EF4444?style=flat-square" alt="Security"></picture> | PowerShell loads only the modules of Windows, so another program can no longer gain administrator rights that way |

</details>

## 1.2.3

- Locked BitLocker drives appear in the list and can be added and unlocked right away

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-en-2.svg" alt="2 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Window-8B5CF6?style=flat-square" alt="Window"></picture> | Automatic closing stops when a new action starts meanwhile, such as the password prompt |
| <picture><img src="https://img.shields.io/badge/Setup-10B981?style=flat-square" alt="Setup"></picture> | The setup is always built with the same Inno Setup version |

</details>

## 1.2.2

- Runs on .NET 10 and so gets security updates again; the program file is almost 20 MB smaller

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-en-3.svg" alt="3 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Updates-14B8A6?style=flat-square" alt="Updates"></picture> | With lock at start and automatic closing an update now gets through, the window then stays open |
| <picture><img src="https://img.shields.io/badge/Updates-14B8A6?style=flat-square" alt="Updates"></picture> | **Nach Updates suchen** (check for updates) reports back within 30 seconds |
| <picture><img src="https://img.shields.io/badge/Security-EF4444?style=flat-square" alt="Security"></picture> | Every release tests itself before it is published, the build uses only pinned components |

</details>

## 1.2.1

- App icon without the small G

## 1.2.0

- Updates right from the app, installed only with a valid Gimbo signature
- In the notification area menu: **Nach Updates suchen** (check for updates)

## 1.1.6

- Releases are signed: the checksums of setup and ZIP are signed with the Gimbo key

## 1.1.5

- "Start with Windows" works per Windows account, an existing autostart is taken over

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-en-3.svg" alt="3 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Drives-0EA5E9?style=flat-square" alt="Drives"></picture> | If the drive list can't be saved, the log reports it instead of crashing |
| <picture><img src="https://img.shields.io/badge/Drives-0EA5E9?style=flat-square" alt="Drives"></picture> | Adding or removing during an action no longer leaves a card stuck at "Prüfe…" (checking) |
| <picture><img src="https://img.shields.io/badge/Minor-64748B?style=flat-square" alt="Minor"></picture> | Locking and unlocking finish a bit sooner |

</details>

## 1.1.4

- The program file is now called `GimboLocker.exe`, setup and autostart switch over by themselves

## 1.1.3

- Helper programs only from the Windows folder, autostart with admin rights only with the setup
- Unlocking works with umlauts and ’ in the password too

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-en-8.svg" alt="8 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Security-EF4444?style=flat-square" alt="Security"></picture> | A same-named foreign EXE next to Gimbo Locker is no longer started with admin rights |
| <picture><img src="https://img.shields.io/badge/Security-EF4444?style=flat-square" alt="Security"></picture> | The portable EXE no longer sets up an autostart with admin rights |
| <picture><img src="https://img.shields.io/badge/Unlock-F59E0B?style=flat-square" alt="Unlock"></picture> | Passwords with umlauts or ’ are passed on correctly |
| <picture><img src="https://img.shields.io/badge/Setup-10B981?style=flat-square" alt="Setup"></picture> | Autostart works with umlauts in the path too |
| <picture><img src="https://img.shields.io/badge/Status-3B82F6?style=flat-square" alt="Status"></picture> | The state is detected in any Windows language |
| <picture><img src="https://img.shields.io/badge/Window-8B5CF6?style=flat-square" alt="Window"></picture> | After "Minimiert starten" (start minimized) the window opens at the right height |
| <picture><img src="https://img.shields.io/badge/Unlock-F59E0B?style=flat-square" alt="Unlock"></picture> | Locking and unlocking never run at the same time |
| <picture><img src="https://img.shields.io/badge/Setup-10B981?style=flat-square" alt="Setup"></picture> | The setup always installs under Program Files |

</details>

## 1.1.2

- The portable version comes as a ZIP

## 1.1.1

- New: setup with a Start menu entry, uninstall under "Apps"

## 1.1.0

- Unlock drives: one or all in turn
- Start with Windows, with admin rights and without a prompt
- Icon in the notification area, close to it, start minimized
- A second start opens the running window

## 1.0.0

- First version in the Gimbo family, with its own icon
- Add BitLocker drives, lock one or all, the lock is verified
- Optionally lock at start and then close by itself
