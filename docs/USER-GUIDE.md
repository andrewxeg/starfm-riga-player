# StarFM Riga Player: user guide

StarFM Riga Player lives in your Windows notification area (next to the clock) or your Mac menu bar. It plays StarFM Riga live and tells you what is playing, in Latvian and English.

> This is an unofficial, independent app. It is not made or endorsed by Star FM or TV3.

## Installing

### Windows 10 / 11 (64-bit)

1. Download `StarFM-Riga-Setup-<version>.exe` from the [Releases page](https://github.com/andrewxeg/starfm-riga-player/releases/latest).
2. Run it. Windows SmartScreen may say *"Windows protected your PC"* because the installer isn't signed by a paid certificate. Click **More info → Run anyway** if you trust it.
3. The installer is per-user, so no administrator password is needed. You can choose a desktop shortcut and to start the app when you sign in.

The app needs the Microsoft Edge WebView2 Runtime. It is already on Windows 11 and on up-to-date Windows 10. If the app won't open, install it from [Microsoft](https://developer.microsoft.com/microsoft-edge/webview2/).

Prefer not to install? Download the `windows-portable.zip`, unzip it anywhere you can write to, and run `StarFMNotifier.exe`. Keep all its files together.

### Mac (macOS 13 Ventura or later)

1. Download the `.dmg` for your Mac from the [Releases page](https://github.com/andrewxeg/starfm-riga-player/releases/latest):
   - `mac-arm64` for Apple Silicon (M1, M2, M3, M4…)
   - `mac-x64` for older Intel Macs
   
   Not sure? Apple menu → **About This Mac**. "Chip: Apple M…" means arm64.
2. Open the `.dmg` and drag **StarFM Riga** into **Applications**.
3. The app is not notarized by Apple, so the first time macOS will refuse to open it. Open it once, click **Done**, then go to **System Settings → Privacy & Security**, scroll down and click **Open Anyway** next to StarFM Riga. You only need to do this once. ([Apple's guide](https://support.apple.com/en-au/102445))

You can also build it yourself from the source with `Mac/Set up StarFM.command` (see the Mac folder's READ ME FIRST).

## First start

When the app starts, a small **connection window** opens while it fetches the song list from the station's website. It hides by itself once song data arrives, usually within a few seconds. If the website asks for a browser check, complete it in that window.

Look for the crimson-and-white radio icon in the notification area (Windows: it may be under the **^** arrow) or the menu bar (Mac). The app doesn't play anything until you ask it to.

## Listening

Right-click the icon (or click it on a Mac) and choose **Play live**.

| Menu item | What it does |
|---|---|
| **Play live / Pause radio / Resume live** | Starts or pauses the stream. Resuming always jumps to the live broadcast, never to where you paused. |
| **Reconnect live** | Drops the connection and joins the live stream again. Useful if audio stutters or falls behind. |
| **Radio player** | Opens the player window with Play, Pause, Stop, Reconnect, volume, and the current song in four rows. |
| **Show latest song** | Shows the song pop-up for the current track on demand. |
| **Recently played (last 50)** | Opens the history list (see below). |
| **Pause notifications** | Turns the automatic pop-ups off without stopping the radio. |
| **Connection window** (Mac) / **Open feed window / connection check** (Windows) | Shows the station feed window, for troubleshooting. |
| **Quit** | Stops the radio and closes the app. |

Closing the player window does **not** stop the music. The radio keeps playing in the background until you pause, stop or quit.

Keyboard media keys and headphone play/pause buttons work too. After the computer wakes from sleep, the radio reconnects to the live stream if it was playing before.

On Windows, double-clicking the tray icon shows the latest song.

## Song pop-ups

The app checks the station's song list **every 20 seconds**. When a new song starts **and the radio is playing in this app**, a small pop-up appears in the bottom-right corner of your screen for **five seconds**. It doesn't steal focus from what you're typing. Click it to close it early.

The pop-up always has four lines:

1. Song title in Latvian
2. Artist in Latvian
3. Song title in English
4. Artist in English

If the song is in English, the app translates it into Latvian. If it's in Latvian, it translates it into English. Names that don't translate (most band names) appear the same in both languages.

Pop-ups only appear while you're listening through the app. When the radio is paused or stopped they stay quiet, but the app still keeps track of songs in the background.

**Hover over the icon** to see the current song in English as *Song - Artist*. This works even when the radio is off.

## Recently played and YouTube

**Recently played (last 50)** lists the last 50 songs the app has seen, newest first, with the time it saw each one. The list is saved, so it's still there after you restart.

**Right-click a song** in the list to look for it on YouTube:

- If the app finds a matching video, choose **Open YouTube** to watch it in your browser. The link is remembered for next time.
- If no match is found, choose **Search YouTube for this song** to open a YouTube search instead.

The app only records songs it saw while it was running. It can't fetch songs from before you opened it. A song that plays twice in a row shows once, but a song that comes back later after another song is listed again.

## Translation

Translations come from the free [MyMemory](https://mymemory.translated.net/) service and are remembered on your computer, so each title is translated only once. Good to know:

- Translations of short titles and names can be odd or literal. Band names often stay as they are.
- The free service has a daily limit. If it runs out, you'll see the original text and *"Latvian translation unavailable"* until it resets.
- New songs can take a few seconds to translate, so the pop-up may appear a moment after the song changes.
- The station's song list can be a little ahead of or behind what you hear.

## Privacy

- No account, sign-in or API key is needed.
- Only the public song title and artist name are sent to the translation service. YouTube is only contacted when you right-click a song.
- Nothing is recorded.
- Your history, settings and translation cache stay on your computer:
  - Windows: the `Data` folder inside the install folder (`%LOCALAPPDATA%\Programs\StarFM Riga\Data`)
  - Mac: `~/Library/Application Support/StarFM Riga`

## Troubleshooting

| Problem | Try this |
|---|---|
| No icon after starting | Windows: check under the **^** arrow by the clock. Mac: your menu bar may be full; quit some menu-bar apps. |
| "Waiting for song data" never changes | Open the connection window from the menu and see whether the station's site wants a browser check. Check your internet connection. |
| No sound | Make sure you chose **Play live**, and check the volume in the player window. Try **Reconnect live**. |
| No pop-ups | Pop-ups appear only while the radio is playing in this app and **Pause notifications** is off. |
| Hearing the station twice | Close any other StarFM tab or app (for example the station website or Radio Garden). |
| Mac says the app "can't be opened" or is "damaged" | Use **System Settings → Privacy & Security → Open Anyway** as described above. Don't turn off Gatekeeper. |

A log file `notifier.log` in the data folder (see Privacy) can help when reporting a problem.

## Uninstalling

- **Windows:** Settings → Apps → *StarFM Riga Player* → Uninstall. This also removes your history and settings.
- **Mac:** Quit the app and drag **StarFM Riga** from Applications to the Trash. To remove your history and settings too, delete `~/Library/Application Support/StarFM Riga`.

## Getting help

Report problems or ideas on the project's [Issues page](https://github.com/andrewxeg/starfm-riga-player/issues).
