<p align="center"><img src="assets/app-icon.png" width="128" alt="App icon"></p>

# StarFM Riga Player

A small desktop player for **StarFM Riga** (Latvia) for Windows and macOS. It sits in the system tray or menu bar, streams the station live, and shows a quiet pop-up whenever a new song starts, with the title and artist in both **Latvian and English**.

> **Unofficial.** This is an independent listener app. It is not made, endorsed or supported by Star FM, TV3 or any broadcaster. The station's name, stream and song data belong to their owners; this project's licence covers only its own code.

## Features

- **Live radio in one click.** Play, pause, stop, reconnect and volume from the tray/menu bar or a small player window. Resuming always jumps back to the live broadcast instead of an old buffer. Media keys and headphone buttons work.
- **"What's this song?" pop-ups.** The app checks the station's song list every 20 seconds. When the song changes while you're listening, a quiet five-second pop-up shows four lines: Latvian title, Latvian artist, English title, English artist. It translates in whichever direction is needed.
- **Hover for the current song.** Hover over the tray/menu-bar icon to see *Song - Artist* in English, even when the radio is off.
- **Recently played.** The last 50 songs the app has seen are saved, newest first. Right-click a song to find it on YouTube. Matching videos are checked and remembered, with a YouTube search as a fallback.
- **Quiet by default.** No autoplay, no pop-ups unless you're listening, no recording, no accounts, and nothing added to startup unless you choose it.

## Download

Get the latest version from **[Releases](https://github.com/andrewxeg/starfm-riga-player/releases/latest)**:

| System | File |
|---|---|
| Windows 10/11 (64-bit) | `StarFM-Riga-Setup-<version>.exe` (or the portable `.zip`) |
| Mac with Apple Silicon (M1 and later) | `StarFM-Riga-<version>-mac-arm64.dmg` |
| Mac with Intel | `StarFM-Riga-<version>-mac-x64.dmg` |

The downloads aren't signed with a paid certificate, so Windows and macOS will warn you the first time. The **[user guide](docs/USER-GUIDE.md)** explains how to install, use and uninstall the app.

## External services

- **Stream:** `https://live.advailo.com/audio/live/playlist.m3u8`
- **Song data:** `https://tv3.lv/api/1/radio/starfm/songs/`, checked every 20 seconds.
- **Translation:** the public [MyMemory](https://mymemory.translated.net/doc/spec.php) API. Only public song titles and artist names are sent. Translations are cached locally, can be imperfect for short phrases and names, and may be unavailable when the free daily quota runs out.
- **YouTube:** only when you right-click a song in the history list.

Nothing is recorded, and no accounts or API keys are needed. Settings, caches and history stay on your computer.

## Build from source

### Windows (x64)

Requirements: Windows 10/11 x64, .NET Framework 4.x (built in), Microsoft Edge WebView2 Runtime, and Python 3.

```
python Windows/build.py
```

`build.py` downloads the pinned Microsoft WebView2 SDK DLLs from NuGet (checked against SHA-256 hashes), compiles `StarFMNotifier.exe` with the .NET Framework C# compiler that comes with Windows, and runs the self-tests. See [Windows/README.txt](Windows/README.txt). The installer is built from [`installer/StarFM-Riga.iss`](installer/StarFM-Riga.iss) with [Inno Setup](https://jrsoftware.org/isinfo.php).

### macOS (13 Ventura or later)

Double-click `Mac/Set up StarFM.command` to build and install `~/Applications/StarFM Riga.app` directly, or run `Mac/build-dmg.sh arm64` (or `x64`) to make a `.dmg`. Both download the official Electron runtime and verify its SHA-256 checksum. See [Mac/READ ME FIRST.txt](Mac/READ%20ME%20FIRST.txt).

### Tests

```
node Mac/app/core.test.js
node Mac/app/history.test.js
node Mac/app/player/player-core.test.js
bash Mac/update.test.sh
```

On Windows, `StarFMNotifier.exe --self-test` runs the C# checks (also run by `build.py`).

### Releasing

Pushing a tag such as `v1.8.0` runs [the release workflow](.github/workflows/release.yml). It builds the Windows installer, a portable Windows zip and both Mac `.dmg` files on GitHub's servers and attaches them to a GitHub Release.

## Status

Built and used daily on Windows. The Mac app is in use but has had less testing. Issues and pull requests are welcome.

## Licence

App code: [MIT](LICENSE). Bundled third-party components keep their own licences: hls.js (`*/vendor/HLS-LICENSE.txt`) and the Microsoft WebView2 SDK (`Windows/THIRD-PARTY-NOTICES.txt`).
