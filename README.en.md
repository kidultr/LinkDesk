<div align="center">
<img src="docs/icon.png" width="76" alt="LinkDesk">

# LinkDesk · Hard Link Manager for Windows

[简体中文](README.md) · **English**

Share one file across folders with NTFS hard links. Make an independent copy when you need to edit just one version.

[Download for Windows](https://github.com/kidultr/LinkDesk/releases/latest) · [MIT License](LICENSE) · [Report an issue](https://github.com/kidultr/LinkDesk/issues)

Windows 10 / 11 · NTFS · C# / WinForms · English / 简体中文

</div>

![LinkDesk main window with three file actions](docs/home.en.png)

## When to use LinkDesk

Suppose three projects use the same product manual. Create a hard link in each project folder and you can open the manual from any of them while storing its contents only once. To annotate the manual for one project, select it in that folder and choose **Make independent copy** before editing.

> [!IMPORTANT]
> Hard links are not backups. An in-place edit through any link changes the contents you see through every other link. Some applications replace the file when saving, which can break the link. Back up important files first. Use trusted folders with equivalent access permissions.

## Quick start

Choose **中文** or **EN** at the top right. LinkDesk starts in Simplified Chinese on Chinese-language systems and English elsewhere. It remembers your choice for your Windows account and updates the main window, tray, confirmations and installed File Explorer commands. System file pickers and some error messages use the Windows language.

1. Download `LinkDesk-v2.3.0-Windows.zip` from [Releases](https://github.com/kidultr/LinkDesk/releases/latest). The executable is unsigned. You can verify the ZIP against the published SHA-256 checksum. Extract it to a writable folder where you plan to keep it.
2. Open `LinkDesk.exe` and click the gear at the top right, then **Run self-test**. The test uses temporary files in the app folder.
3. In File Explorer, copy a test file. Open another folder on the same NTFS volume and press `Ctrl + Alt + V`.
4. Select the new link and press `Ctrl + Alt + I` to see both paths. Press `Ctrl + Alt + D` and confirm to make an independent copy. Check the paths again.

| Action in LinkDesk | File Explorer shortcut | What it does |
| --- | --- | --- |
| Paste as hard link | `Ctrl + Alt + V` | Links files from the clipboard and skips existing names. Standard paste still works. |
| Show hard links | `Ctrl + Alt + I` | Lists all paths to the selected file. |
| Make independent copy | `Ctrl + Alt + D` | Replaces only the selected link with a separate copy after confirmation. Close editors first and leave enough space for a full copy. |

Shortcuts work while LinkDesk is running in the system tray and File Explorer is in the foreground. Small batches can run immediately. LinkDesk asks for confirmation when you paste more than 10 items or it detects multiple tabs.

Only regular files on the same local, fixed NTFS volume are supported. Folders, network shares, links across volumes and paths through reparse points are excluded.

## Context menu and system tray

Click the gear and select **Install menu**. On Windows 11, look under **Show more options** in File Explorer. Close the main window to keep LinkDesk in the tray. Double-click the chain icon to reopen it.

**Start LinkDesk at sign-in** is off by default. The shortcut toggle applies only to the current session.

<details>
<summary>View settings</summary>

![LinkDesk settings for the context menu, shortcuts and startup](docs/prefs.en.png)

</details>

## Update or remove

- **Update** — Wait for active tasks to finish, exit LinkDesk from the tray and replace the executable at its original path. Moving it can break context menu and startup entries.
- **Remove** — Turn off startup, select **Remove menu**, exit LinkDesk and delete the app files. Existing hard links will keep working.

## Build from source

On 64-bit Windows, open PowerShell in a writable folder on a local NTFS volume. The script uses the C# compiler included with .NET Framework 4.x.

```powershell
git clone https://github.com/kidultr/LinkDesk.git
cd LinkDesk
.\build.ps1
```

The script builds `build-2.3\LinkDesk.exe` and runs UI, hard link and independent copy checks. Tests cover name collisions, locked files, edits after separation and deletion of a single link.

See [LinkDesk.cs](LinkDesk.cs) for file operations and [MainPanel.cs](MainPanel.cs) for the main window. The icon is included. Python and Pillow are needed only to regenerate it.

[Changelog in Chinese](CHANGELOG.md) · [Report an issue](https://github.com/kidultr/LinkDesk/issues) with your Windows version, the action you used and steps to reproduce. Redact private paths and project names from screenshots.

## License

[MIT License](LICENSE) · Copyright (c) 2026 kidultr
