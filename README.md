<p align="center"><img src="assets/app-icon.png" width="128" alt="App icon"></p>

# StarFM Riga Player

A small desktop player for **StarFM Riga** (Latvia) for Windows and macOS. It sits in the system tray or menu bar, streams the station live, and shows a quiet pop-up whenever a new song starts, with the title and artist in both **Latvian and English**.

> **Unofficial.** This is an independent listener app. It is not made, endorsed or supported by Star FM, TV3 or any broadcaster. The station's name, stream and song data belong to their owners; this project's licence covers only its own code.

## Features

- **Live streaming** of the public StarFM HLS stream. Every Play/Resume reconnects to the live edge instead of resuming an old buffer.
- **Bilingual song pop-ups**: four rows (Latvian title, Latvian artist, English title, English artist), shown for five seconds without stealing focus, and only while the radio is actually playing.
- **Tray / menu-bar hover** shows the current song in English.
- **Recently played**: the last 50 songs heard, with right-click lookup of a matching YouTube video (or a clearly labelled YouTube search).
- Media keys and headphone controls, volume, Pause, Stop, Reconnect live.

## Install

### Windows (x64)

Requirements: Windows 10/11 x64, .NET Framework 4.x (built in), Microsoft Edge WebView2 Runtime (built into current Windows), and Python 3 to build.

```
cd Windows
python build.py
```

`build.py` downloads the pinned Microsoft WebView2 SDK DLLs from NuGet (checked against SHA-256 hashes), compiles `StarFMNotifier.exe` with the .NET Framework C# compiler already on Windows, and runs the self-tests. Then run `StarFMNotifier.exe`, keeping the DLLs and `Player` folder beside it. See [Windows/README.txt](Windows/README.txt).

### macOS (13 Ventura or later, Apple Silicon or Intel)

Open the `Mac` folder and double-click **Set up StarFM.command**. It downloads the official Electron runtime from GitHub, verifies its SHA-256 checksum, and builds `~/Applications/StarFM Riga.app`. No admin rights, Xcode or Node.js needed. See [Mac/READ ME FIRST.txt](Mac/READ%20ME%20FIRST.txt).

The Mac app is ad-hoc signed on your machine, not notarized by Apple, so macOS may ask you to approve it the first time. The Windows build is unsigned and SmartScreen may warn you.

## External services

- **Stream:** `https://live.advailo.com/audio/live/playlist.m3u8`
- **Song data:** `https://tv3.lv/api/1/radio/starfm/songs/`, checked every 20 seconds.
- **Translation:** the public [MyMemory](https://mymemory.translated.net/doc/spec.php) API. Only public song titles and artist names are sent. Translations are cached locally, can be imperfect for short phrases and names, and may be unavailable when the free quota runs out.
- **YouTube:** only when you right-click a song in the history list.

Nothing is recorded, and no accounts or API keys are needed. Settings, caches and history stay on your computer (`Windows/Data/` or `~/Library/Application Support/StarFM Riga`).

## Tests

```
node Mac/app/core.test.js
node Mac/app/history.test.js
node Mac/app/player/player-core.test.js
bash Mac/update.test.sh
```

On Windows, `StarFMNotifier.exe --self-test` runs the C# checks (also run by `build.py`).

## Status

Built and used daily on Windows. The Mac app is in use but has had less testing; issues and pull requests are welcome.

## Licence

App code: [MIT](LICENSE). Bundled third-party components keep their own licences: hls.js (`*/vendor/HLS-LICENSE.txt`) and the Microsoft WebView2 SDK (`Windows/THIRD-PARTY-NOTICES.txt`).
