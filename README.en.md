<div align="center">

# Pervaz

**Live animated wallpapers, a Dynamic Island, and a modern Glass Taskbar for Windows 10 & 11.**

[🇹🇷 Türkçe](README.md) · **🇬🇧 English**

[![Latest Release](https://img.shields.io/github/v/release/ismailefe1610-ctrl/Pervaz?label=Release&color=ffc46b)](https://github.com/ismailefe1610-ctrl/Pervaz/releases/latest)
[![Build](https://github.com/ismailefe1610-ctrl/Pervaz/actions/workflows/release.yml/badge.svg)](https://github.com/ismailefe1610-ctrl/Pervaz/actions/workflows/release.yml)
[![License](https://img.shields.io/github/license/ismailefe1610-ctrl/Pervaz)](LICENSE)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20x64-0078D6)

[**⬇ Download Pervaz-Kurulum.exe (Latest Release)**](https://github.com/ismailefe1610-ctrl/Pervaz/releases/latest/download/Pervaz-Kurulum.exe)

</div>

---

**Pervaz** is a lightweight, open-source Windows 10/11 desktop customization app combining WebGL2 live wallpapers (with snow & leaves settling on desktop icons and open window edges), a top-center **Dynamic Island**, a modern **Glass Taskbar** with live visual window previews, a built-in wallpaper **Workshop**, and **automatic in-app GitHub updates**.

## Key Features

- **13 Interactive Live Wallpaper Themes:** New Year's Eve, Silk, Northern Lights, Autumn Forest, Sakura Spring, Halloween, Rainy City, Sunset Beach, Deep Space, Deep Sea, Fireflies, Ramadan Nights, and Valentine's Day.
- **Modern Glass Taskbar & Live Window Previews:**
  - Hovering any open app icon displays **live GPU-accelerated window preview cards** (via Windows DWM thumbnails) side by side — click to focus, click `✕` or middle-click to close.
  - Hovering the system tray capsule displays an instant **CPU / RAM / Disk** summary with zero extra background timers.
  - 10 glass materials, dock magnification, drag-and-drop pinning, built-in Start Menu, Network/Wi-Fi, Per-App Volume Mixer, and Calendar panels.
- **Dynamic Island:** Top-center interactive island with overview, media controls, live audio visualizer, drag-and-drop file shelf, Focus timer (25+5), calendar, sticky notes, and quick wallpaper switcher.
- **20 Clock Styles & Wallpaper Workshop:** Thin, Bold, Glass Card, Stacked, Neon, Flip, Digital LED, Rings, Cockpit, Gradient, Word Clock, Pill Strip, Analog, Classic Roman, plus **Dot Matrix (Nothing style), Outline Poster, Split Glass Tiles, Liquid Glass Pill, Orbital, and Editorial**. Animate your own photos, videos, or slideshows with 22 stackable effects and export `.pervaz` packs.
- **Modern UI with 5 Accent Themes:** Night Amber, Ice Blue, Lavender, Emerald, and Pure Black (OLED).
- **Smart Power Guard:** Automatically pauses rendering during fullscreen games, when windows cover the desktop, on battery, or when the screen is locked.
- **Automatic In-App Updates:** Checks GitHub Releases and silently updates in place while preserving all user settings and custom wallpapers.

## Installation

1. Download **`Pervaz-Kurulum.exe`** from the [Releases](https://github.com/ismailefe1610-ctrl/Pervaz/releases/latest) page ([direct download](https://github.com/ismailefe1610-ctrl/Pervaz/releases/latest/download/Pervaz-Kurulum.exe)).
2. Double-click the installer and click **Kur** (Install) → **Bitir** (Finish).

No administrator privileges required. Until code signing is activated, Windows SmartScreen may show *"Windows protected your PC"* on the first install — click **More info → Run anyway**. Once installed, future updates install automatically from inside the app.

To uninstall: **Settings → Apps → Pervaz → Uninstall** (your custom wallpapers are preserved unless you opt to delete them).

## Keyboard Shortcuts

| Shortcut | Action |
| --- | --- |
| `Ctrl+Shift+D` | Snow / weather burst (20 seconds) |
| `Ctrl+Shift+K` | Theme surprise (snowplow, witch, whale, meteor shower…) |
| `Ctrl+Shift+P` | Pause / Resume live wallpaper |
| `Ctrl+Alt+Shift+R` | Instantly restore the native Windows taskbar |

## Privacy & Network Usage

Pervaz collects **zero telemetry or personal data**. It only connects to the internet when:
- You select a city for weather ([Open-Meteo](https://open-meteo.com/), refreshed every 30 minutes), or
- **Auto-update** is enabled in Settings (checks GitHub Releases).

## Building from Source

Requires Windows with Visual Studio Build Tools (Roslyn `csc.exe`) and .NET Framework 4.8:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\derle.ps1 -Kurulum
```

| Directory | Description |
| --- | --- |
| `src/host` | Windows desktop host (C#, .NET Framework 4.8, WPF + WebView2) |
| `src/installer` | Single-file installer & uninstaller (`Pervaz-Kurulum.exe`) |
| `web/engine` | WebGL2 wallpaper engine, scenes, effects, and 20 clock styles |
| `web/ui` | Settings UI and interactive wallpaper workshop |
| `lib` | Microsoft WebView2 SDK binaries and license |

## Credits & Inspiration

- **[FlorianButz/DynamicWin](https://github.com/FlorianButz/DynamicWin)** — Inspiration for the Dynamic Island concept and desktop interaction on Windows.
- **[halilozat/kar-masaustu](https://github.com/halilozat/kar-masaustu)** — Inspiration for snow settling on desktop icons, snowplow, and snowman village.
- **[Solryn](https://solryn.net/)** — Inspiration for the glass taskbar concept.

All code and artwork in Pervaz are written from scratch.

## License

Licensed under the [MIT License](LICENSE).

## Code Signing Policy

Free open-source code signing is prepared to be provided by [SignPath.io](https://signpath.io/), with certificates by the [SignPath Foundation](https://signpath.org/).
