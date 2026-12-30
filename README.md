# Startup Manager

A lightweight, clean Windows 10 / 11 startup manager — **more capable than Windows Task Manager's Startup tab, without the overwhelming complexity of Microsoft Sysinternals Autoruns**.

![Startup Manager Screenshot](StartupManager-ScreenShot.jpg)

## Why Startup Manager?

- **Windows Task Manager** is simple, but limited — it hides where items actually live, offers no editing, no tagging/notes, no quick search, and misses RunOnce and Task Scheduler logon entries.
- **Sysinternals Autoruns** shows *everything* in Windows (drivers, codecs, shell extensions, Winlogon, services, etc.), which is great for deep forensics, but often far too noisy for everyday startup management.

**Startup Manager** sits right in the sweet spot: a fast, focused tool for viewing, organizing, adding, editing, enabling/disabling, and investigating the programs that actually start when you sign in to Windows.

Keeping your Windows startup list clean and under control helps maintain a faster, more responsive, and more stable system without unnecessary software silently eating up CPU and memory in the background. At the same time, always be careful not to disable essential system, security, or hardware/driver components that your PC relies on — use the built-in **Google search**, **VirusTotal**, **Publisher**, and **Digital Signature** checks whenever you are unsure about an entry.

> **Tip — Great together with StartupMonitor64:** Startup Manager pairs great with my companion tool [**StartupMonitor64**](https://github.com/Nicce70/StartupMonitor64), which monitors Windows live in the background and notifies you immediately whenever a program adds itself as a startup item. Use StartupMonitor64 for real-time alerts and Startup Manager for full overview and management.

## Features

- **Covers all common startup locations**
  - Registry `Run` and `RunOnce` (Current User & All Users, both 32-bit and 64-bit)
  - Registry `Policies\Explorer\Run` (Current User & All Users — view, enable/disable, or delete)
  - Startup Folders (Current User & All Users)
  - Microsoft Store (UWP / MSIX) startup apps
  - Optional: **Task Scheduler** logon/boot tasks (*Show scheduled tasks*)
- **Safe Enable / Disable**
  - Uses Windows' native `StartupApproved` mechanism so changes stay in sync with Task Manager, while still reading legacy disabled entries.
- **Add, Edit & Delete + Drag & Drop**
  - Easily add, edit, or delete Registry and Startup Folder items.
  - Drag & drop any `.exe` or `.lnk` file directly onto the window to add it — works both as a standard user and when running as Administrator.
- **Personal Tags, Notes & "New" detection**
  - Tag rows (`OK`, `Required`, `System`, `Mine`, `Keep Disabled`, `Bloat`, `Look Up`, `For Now`, `Fishy`) and attach custom notes (saved in `%AppData%\StartupManager`).
  - Newly discovered startup items are automatically highlighted as `New` until tagged or next restart.
- **Filtering, Colors & Optional Columns**
  - Live **Quick filter**, **Show All / Enabled / Disabled**, **Hide Microsoft entries**, and pastel **Color by location**.
  - Broken entries (missing target files) are highlighted in red; disabled items appear in gray.
  - Right-click any column header to show/hide extra columns (**Publisher**, **Description**, **File Version**, **Modified**, **Digital Signature**, **Notes**) or reset column layout.
- **Built-in Investigation & Quick Tools**
  - Right-click any item to **Run now**, open its folder in **Explorer**, open **Windows File Properties**, jump to **Registry Editor**, search on **Google**, or check its SHA-256 hash on **VirusTotal**.
  - Quick toolbar buttons for **Export** (CSV / Text), **Services**, and **Processes**.
- **On-Demand Administrator Elevation & Single Instance**
  - Runs as a standard user by default and offers a one-click restart as Administrator when needed (e.g., for *All Users* entries or from the status bar).
  - Enforces a single running instance — attempting to launch a second instance displays a warning and brings the existing window to the front.

## Keyboard Shortcuts

| Shortcut | Action |
| --- | --- |
| `F1` | Help & About |
| `F5` | Refresh list |
| `Insert` | Add new startup item |
| `Enter` / `F2` | Edit selected item |
| `Space` | Enable / Disable selected item |
| `Delete` | Delete selected item |
| `Ctrl+R` | Run selected item now |
| `Ctrl+F` | Focus Quick filter (`Esc` to clear) |
| `Ctrl+C` | Copy selected item as text |
| `Ctrl+O` | Open file folder in Explorer |
| `Ctrl+I` | Open Windows File properties |
| `Alt+1`..`9` / `Alt+0` | Set tag on selected row (`Alt+1` = OK, `Alt+0` = clear) |

## Requirements

- Windows 10 or Windows 11
- .NET Framework 4.8 (included in Windows 10/11)

## Building from Source

1. Open `StartupManager.sln` in Visual Studio (with the **.NET desktop development** workload).
2. Select the `Release` configuration (`Any CPU`).
3. Build the solution (`Ctrl+Shift+B`) — the compiled executable will be placed in `StartupManager\bin\Release\StartupManager.exe`.

> **Note for developers:** All source code comments in the project are written in **Swedish**, while the application UI is in English.

## License

Freeware by Nicce Inc. 2026–2027.
