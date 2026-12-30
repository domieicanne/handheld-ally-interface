# Handheld Ally Interface

A light Windows 11 interface in one setup: GameHub as the desktop and launcher, a slim Rust taskbar, and a light build of rustyfiles as the file explorer. Windows' own Explorer and Search stay off, and nothing here ever starts `explorer.exe`.

![GameHub with the slim taskbar](docs/screenshot.png)

This is the only page the setup shows before it installs:

![This setup replaces your Windows Explorer and taskbar](docs/setup-page.png)

> **Official release 2.0.1, 30 December 2026.** It takes the place of the older "My Taskbar Setup". Installed for real on my own PC (a ROG Ally with Windows 11) on 30 December 2026: the taskbar, GameHub and the file explorer work, folders open in it from other programs too, and everything starts by itself after a restart. The uninstaller's folder step is tested, but this version has not been uninstalled for real yet. Create a restore point before you try it.
>
> **Measured, idle, with no folder open:** the interface uses 63 MB of memory (4 programs), against 592 MB (16 programs) for Windows' own taskbar, Explorer and Search. An open file explorer window adds about 57 MB. Processor use is about the same, under 0.1 %.
>
> **Avast** may hold or block new builds (`IDP.HELU.PSD11`). Its Gaming Mode also takes the full-screen GameHub for a game and pauses the sign-in tasks until the PC starts again.

## The new interface

- **GameHub** fills the screen as the desktop: games, apps and folders in groups, with search and a "Recently opened" list.
- **The taskbar** is our own light build of WinRust's topbar, in one fixed look. It draws the GameHub logo in the corner and opens GameHub itself.
- **The ^ menu** holds only the notification icons.
- **One fixed look:** the settings window, the themes, the Dynamic Island and the mod store are not in the program any more.
- **No Start menu:** the corner logo and the Windows key open GameHub. A right-click on the logo has Task Manager, Run, Restart and Shut down.
- **Folders** open in the light file explorer, one file beside the taskbar. It runs only while a folder window is open. Its settings page, dock, quick search, Space key preview, converter, downloads, cloud drives, add-ons and updater are left out.
- **Windows Explorer and Search** are turned off. Uninstalling is the only way to turn them back on.

## Features

- **A perfect match for any ASUS handheld.** Made on a ROG Ally, for ASUS handhelds: a full-screen launcher, a slim taskbar, and G-Helper with everything it needs, in its newest official version. Tested on the ROG Ally (RC71L); other models have not been tried yet
- **Very light: 63 MB of memory at rest, against 592 MB for normal Windows.** That is 89 % less for the taskbar, launcher and file explorer together, with 4 programs running instead of 16 (measured on the ROG Ally)
- **Starts by itself** with Windows. It passed a real installation and a restart
- One setup for everyone. It asks nothing: one page says that it replaces the Windows Explorer and taskbar, and that uninstalling is the only way back
- One entry in the list of installed apps, **Handheld Ally Interface**, for the taskbar, the file explorer, GameHub and G-Helper together
- Keeps an existing GameHub list, G-Helper settings and rustyfiles settings
- Nothing personal is inside. `save-own-settings.ps1` keeps your own list, pins and settings in one private file; put it next to the setup and they come back
- Works for another Windows user name: saved folder paths are changed to the new user's
- An icon whose app is missing offers the app's official download page, and works normally again once the app is installed
- G-Helper, Microsoft .NET and the ASUS driver come from their official pages, and their signatures are checked before use
- G-Helper is skipped on PCs that are not ASUS
- Explorer is turned off last, and only if the taskbar is running and the file explorer is in place
- Copying, moving and restoring from the Recycle Bin work without Windows' Explorer
- **Uninstalling** brings back the Windows taskbar, Explorer and Search, and removes what the setup added. Apps that were there before, the GameHub list and all settings stay

## What is in here

| | |
|---|---|
| `Handheld Ally Interface Setup.exe` | The setup. This one file is all you need |
| `build.ps1` | Builds the setup again, with the finished programs out of it |
| `save-own-settings.ps1` | Saves one person's own list and settings to the folder `own`. That file is private, never upload it |
| `src` | Source of the setup, the uninstaller and the helpers |
| `source` | Our changes to WinRust 0.9.0 and rustyfiles 1.3.5 |
| `licenses` | Licenses of the projects this is built on |

## Build the setup on another PC

Needs 64-bit Windows 11. No other tools are needed.

1. Download this repository and unpack it.
2. Run this in PowerShell, in that folder:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

The setup appears in the `dist` folder.

## Allow it in your antivirus

The programs are not code-signed, so an antivirus may stop the file explorer from changing your files. Example: Avast's Ransomware Shield blocked renaming a folder on the Desktop. The file explorer got "Access is denied", and Avast showed no message.

So that renaming, deleting and moving through your folders works, add the files inside `C:\Program Files\topbar` to your antivirus's list of allowed apps after installing:

| File | What it is |
|---|---|
| `C:\Program Files\topbar\rustyfiles.exe` | The file explorer. This is the one that renames, moves and deletes your files |
| `C:\Program Files\topbar\topbar.exe` | The taskbar |
| `C:\Program Files\topbar\reshell.exe` | Starts the taskbar again if it stops |

In Avast: **Menu > Settings > General > Blocked & Allowed apps**, then add the file and allow it for the Ransomware Shield. Other antivirus programs have a similar list.

Allow only these files, and leave the antivirus itself on. An allowed program can change and delete protected files without the antivirus asking you first.

## Good to know

- The taskbar and the file explorer do not update themselves: they stay at WinRust 0.9.0 and rustyfiles 1.3.5 until this setup is built again. WinRust's own updater also emptied the disk cleaner's 30-day quarantine, which now has to be emptied by hand.
- The Windows Settings app does not open while the interface is installed, because it needs Windows Explorer. Sound, Wi-Fi, Bluetooth and power are in the taskbar.
- On an ASUS PC, Microsoft .NET keeps its own entry in the list of apps: other programs may use it too.
- The programs are not code-signed, so Windows or an antivirus may warn about them. See [Allow it in your antivirus](#allow-it-in-your-antivirus).

## Credits

This setup is built on the work of these projects. Thank you to their teams.

- **[WinRust](https://github.com/HuhDept/WinRust)** by Lemxy and the HuhDept team: the taskbar (topbar), its watchdog (reshell) and the disk cleaner (rs-du). MIT or Apache 2.0. The taskbar here is a changed, smaller build of their source.
- **[rustyfiles](https://github.com/gelenmedya/rustyfiles)** by Özer Güzel (gelenmedya): the file manager. MIT. The file explorer here is a changed, smaller build of its source.
- **[G-Helper](https://github.com/seerge/g-helper)** by seerge: fan and power control for ASUS PCs. GPL-3.0. Not included here, the setup downloads it from its official page.

GameHub, the look, the helpers, the setup and Back to Normal Windows are by domieicanne, made with help from Claude.

This is not an official release of any of these projects. App names and logos in the screenshot belong to their owners.
