<div align="center">

<img src="docs/banner.png" alt="Stage Sidebar Banner" width="100%" />

# Stage Sidebar

**A native Windows Stage Manager-style sidebar with live 3D perspective window previews, workspaces, per-app audio controls, and multi-monitor support.**

[![Build](https://github.com/asgm-glitch/StageSidebar/actions/workflows/build.yml/badge.svg)](https://github.com/asgm-glitch/StageSidebar/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/asgm-glitch/StageSidebar?include_prereleases&style=flat-square&color=2DD4BF)](https://github.com/asgm-glitch/StageSidebar/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg?style=flat-square)](LICENSE)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6?style=flat-square&logo=windows)](https://www.microsoft.com/windows)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Dependencies](https://img.shields.io/badge/NuGet%20Deps-Zero-success?style=flat-square)](#architecture)

**English** | [العربية](README.ar.md)

[Features](#-features) • [Installation](#-installation) • [Shortcuts](#-keyboard-shortcuts--mouse) • [Privacy](#-privacy--security) • [Roadmap](#-roadmap) • [Contributing](#-contributing)

</div>

---

## Why Stage Sidebar?

Inspired by macOS **Stage Manager**, **Stage Sidebar** brings smooth, tactile window switching and organization to Windows — built purely in C# / WPF / .NET 10 with **zero external NuGet dependencies**, **zero telemetry**, and **100% local execution**.

No heavy Electron runtime. No cloud accounts. No background tracking.

## ✨ Features

| Category | What it does |
| --- | --- |
| **3D Perspective Cards** | Smooth spring-animated window cards rendered in 3D perspective with rounded corners, soft shadows, glass edges, and stacked group layers. |
| **Live Window Previews** | Hover over any card for a large live preview powered by **Windows Graphics Capture (WGC)**, with quick minimize, close, and mute controls. |
| **Workspaces (Spaces)** | Save your open windows, exact positions, and linked files into named workspaces (e.g., Work / Study) and restore them in one click. |
| **Arrangement History** | Automatically snapshots screen layouts over time and shows miniature layout sketches in the tray menu so you can jump back to a previous setup. |
| **Smart Grouping & Rules** | Group windows by app, combine different apps manually into stage stacks, pin favorites to the top, exclude apps, or define custom grouping rules. |
| **Per-App Audio Badges** | Live sound/muted indicators directly on window cards with one-click per-app muting via Windows Core Audio. |
| **Smart Auto-Hide** | Auto-hide with configurable delay, proximity reveal as your cursor approaches the edge, smart hiding when covered, and automatic hiding during fullscreen games. |
| **Multi-Monitor Ready** | Display bars across all monitors or mirror all open windows on every screen. |
| **Drag & Drop** | Reorder cards by dragging, drop one card onto another to group them, or drag files onto a window card to bring it forward. |
| **Deep Customization** | Choose screen edge (Left/Right/Top/Bottom), card size, tilt angle, corner radius, spacing, opacity, hover zoom, colors, or auto-pick accent colors from your desktop wallpaper. |
| **Portable Settings** | All settings live locally in `%AppData%\StageSidebar\settings.json` with atomic backups plus one-click Export / Import. |

## 📦 Installation

### Option 1: Prebuilt Release (Recommended)
1. Head to the [Releases](https://github.com/asgm-glitch/StageSidebar/releases) page.
2. Download either:
   - **`StageSidebar-Setup-*.exe`** — Windows installer (per-user, no admin required), or
   - **`StageSidebar-*-win-x64.zip`** — Portable self-contained bundle (no .NET Runtime installation needed).
3. Launch `StageSidebar.exe` and configure it from the system tray icon or right-click menu.

### Option 2: Build from Source
**Requirements:** Windows 10/11 and [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/asgm-glitch/StageSidebar.git
cd StageSidebar
dotnet run --project .\StageSidebar.csproj -c Release
```

### Publish Self-Contained Build & Installer
Use the helper script (Inno Setup 6 is optional for building the installer):

```powershell
# Self-contained x64 publish -> artifacts/publish/
.\scripts\publish.ps1

# Also build Windows installer -> artifacts/installer/
.\scripts\publish.ps1 -CreateInstaller
```

## ⌨️ Keyboard Shortcuts & Mouse

| Input | Action |
| --- | --- |
| `Ctrl+Alt+S` | Pin / unpin the sidebar |
| `Ctrl+Alt+Space` | Quick fuzzy search across open windows |
| `Ctrl+Alt+1` … `Ctrl+Alt+9` | Switch to a window card by position |
| **Middle-click on card** | Close window |
| **Mouse wheel on sidebar** | Cycle through open windows |
| **Drag card onto card** | Stack windows into a group |
| **Right-click tray / card** | Workspaces, History, Pause, Diagnose, Settings & more |

## 🔒 Privacy & Security

- **100% local & offline** — zero network calls, zero analytics, zero telemetry.
- **Zero third-party packages** — built directly on the .NET 10 Windows SDK and native Win32/WGC/Core Audio APIs.
- Settings and crash logs (`crash.log`) are stored locally in `%AppData%\StageSidebar`.
- See [SECURITY.md](SECURITY.md) for reporting vulnerabilities.

## 🧱 Architecture

The codebase is intentionally compact and easy to hack on:

```text
StageSidebar/
├── Core/
│   ├── Settings.cs            # Atomic JSON persistence & startup registration
│   ├── ScreenLook.cs          # Per-monitor layout & visual settings
│   ├── Spring.cs              # Spring physics solver
│   └── AppLog.cs              # Local crash & error logger
├── Interop/
│   ├── Native.cs              # Win32 / DWM interop & PrintWindow fallback
│   ├── Wgc.cs                 # Windows Graphics Capture via raw COM/Direct3D11
│   └── Sound.cs               # Core Audio per-app session state & mute toggle
├── MultiMonitor/
│   └── BarManager.cs          # Multi-monitor bar synchronization & display mapping
├── Features/
│   ├── Capture.cs             # Background window snapshots & minimized peek
│   ├── Features.cs            # Drag feedback, sound badges, Workspaces menu, sketches
│   ├── More.cs                # Async live hover preview, desktop icon toggle, export/import
│   ├── Plus.cs                # Group rules, auto-coloring, Windows Snap integration
│   ├── Finish.cs              # Fly transition animation, layout history, themes
│   └── Extras.cs              # Tray actions, scroll wheel switching, diagnostics
├── UI/
│   ├── MainWindow.xaml(.cs)   # Core sidebar loop, cards, drag/drop, hotkeys, tray menu
│   ├── CardVisual.cs          # 3D perspective card mesh renderer
│   ├── StageRenderer.cs       # Card arrangement & animation loop
│   ├── SearchWindow.cs        # Ctrl+Alt+Space quick switcher
│   └── SettingsWindow.cs      # Customization UI
└── scripts/publish.ps1        # Self-contained publish & optional Inno Setup build
```

## 🗺️ Roadmap

- [ ] English UI localization (currently the app UI is in **Arabic**)
- [ ] Customizable global hotkeys
- [ ] Windows Virtual Desktop support
- [ ] Winget package manifest

## 🤝 Contributing

Contributions are warmly welcomed — check out [CONTRIBUTING.md](CONTRIBUTING.md) before opening a PR. Issues and pull requests in **English or Arabic** are both welcome.

If Stage Sidebar is useful to you, please consider giving it a ⭐ **star** — it really helps others discover the project!

## 📄 License

Released under the [MIT License](LICENSE). Copyright (c) 2026 Abdallah Sayed.
