<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="Gimbo Locker">

# Changes

**Everything new in Gimbo Locker, newest version first.**

[README](README.en.md)

</div>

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
