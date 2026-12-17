v1.8 — Independent app icon (17 December 2026)
The app, tray/menu bar and player now use an original crimson-and-white radio/music symbol in place of the station star logo. This is an unofficial listener app, not endorsed by or affiliated with Star FM or TV3. No trademark clearance has been performed.

v1.7 — StarFM website update (17 December 2026)
Reads the redesigned official newest-first songs feed, using its first entry for the latest published song. Empty or invalid feeds are retried without replacing the saved track. Streaming, bilingual displays, playback-only alerts and saved history are preserved.

StarFM Riga bilingual song notifier

Running in the Windows notification area (crimson-and-white radio icon near the clock, possibly under the ^ overflow button).

The popup always has four data rows:
1. Latvian song title
2. Latvian artist name
3. English song title
4. English artist name

It translates in either direction as needed. Names the translation service leaves unchanged appear in both language positions. The five-second timer starts when the complete popup appears; it does not take keyboard focus. Click the popup to dismiss early.

Right-click the tray icon for Show latest song, Pause notifications, Open feed window / connection check, or Quit. Double-click the tray icon to show the latest song. Double-clicking StarFMNotifier.exe while it is running also shows the latest known song. Closing the connection window returns to the tray. Nothing was added to Windows startup.

Keep the three DLLs beside StarFMNotifier.exe. The installed Microsoft Edge WebView2 Runtime handles the station's browser verification. On startup the connection window appears and hides when valid metadata arrives. If verification requires your action, use that window.

Song data comes from the official JSON endpoint discovered in the station website:
https://tv3.lv/api/1/radio/starfm/songs/
The fields are artist and song. It checks every 20 seconds and only notifies when the artist/title pair changes. Missing or invalid metadata stays quiet. The endpoint supplies no timestamp or unique play identifier, so consecutive identical tracks cannot be distinguished. Feed timing may differ from Radio Garden audio. After sleep or an outage, it shows only the latest available track. It runs independently of whether Radio Garden is playing.

Translation uses MyMemory's public API, without an account or API key:
https://mymemory.translated.net/doc/spec.php
Only public song and artist text is sent. Translations are cached locally in Data/translations.json (to English) and Data/translations-lv.json (to Latvian). It tries Latvian-to-English first; when that leaves text unchanged it tries English-to-Latvian. Results for short, ambiguous phrases and artist names can be imperfect. Prāta Vētra / Brainstorm has a local glossary entry. Proper names and untranslated band names may be repeated unchanged. Uncached translations can take several seconds before the five-second popup starts. If translation fails or a provider quota is reached, available metadata still appears; unavailable Latvian text is marked rather than invented. Failed results are retried on a later display.

Other local state in Data: browser profile, last-track.txt, bounded notifier.log and translation-errors.log. No administrator rights or account credentials are required.

Source: StarFMNotifier.cs. Build with the Windows .NET Framework C# compiler; target winexe, platform x64; reference System.Windows.Forms.dll, System.Drawing.dll, System.Web.Extensions.dll, System.Net.Http.dll and the bundled Microsoft.Web.WebView2.Core.dll and Microsoft.Web.WebView2.WinForms.dll. SDK version 1.0.4314.35. Microsoft package terms are in THIRD-PARTY-NOTICES.txt.

Verification: --self-test passed for four-row order, both language directions, mixed languages, names and malformed metadata. --translation-test fetched real English-to-Latvian translations, rendered preview.png and measured 5028 ms before automatic dismissal. The notifier was updated and restarted successfully.

Translation quality fix: la-la vocalisations stay unchanged in both languages;
implausibly long responses are rejected, including the provider's contaminated
Lalala / BatchSupported entry. Invalid cached responses are discarded on load.
Regression checks passed and the corrected five-second popup was tested live.
These checks do not guarantee the semantic accuracy of every translation.

Tray hover now shows the current English title and artist as Song - Artist.
It refreshes on track changes and on the first feed response after relaunch.
Very long Windows tooltips are shortened to fit while retaining both fields.

Recently played history
Select Recently played (last 50) from the tray menu. The list is newest first
and is saved in Data/history.json across restarts. This upgrade imports actual
Song entries from the notifier's existing local log when no history exists.
It collects up to 50 observed plays, not a retrospective station archive.
Repeat plays after another song are retained; repeated feed polls and app
restarts do not add duplicates. Times are observation times, not broadcaster
play timestamps. Cached English titles/artists are used when available, with
original metadata available by hovering the cells.

Right-click a song to look for a matching YouTube video. The app checks public
YouTube search results against the original title and main artist, then
confirms the candidate's metadata through YouTube oEmbed. A successful link
is cached with the entry. Select Open YouTube to open it in your default
browser. If no verified match is available, the menu says so and offers
Search YouTube for this song, explicitly labelled as a search. Lookup happens
only on demand and sends the public original song/artist to YouTube. No API
key is required. Search page changes, consent pages, network restrictions or
removed videos can prevent a match. Matching is conservative and cannot
guarantee every video is the intended recording or available in your region.

History retention/order/repeats/persistence and link matching/validation
checks passed. A live lookup confirmed Naughty Boy - La la la's official
video https://www.youtube.com/watch?v=3O1_3zBUKM8.




Live radio player (12 November 2026)
The app now streams StarFM directly. Right-click its tray logo and choose Play
live, or Radio player for the full controls. Stop/pause the Radio Garden tab
when switching so only one copy of the station is audible. Playback starts
only when you choose Play live; opening the app does not start audio.

The player window includes Play/Resume live, Pause radio, Reconnect live,
Stop and volume. Closing the window returns to the tray while the radio
continues. Quit stops playback. Pause notifications is separate from pausing
the radio. The volume setting is remembered.

Every Play, Resume and Reconnect destroys the previous HLS instance and
MediaSource, discards that playback buffer, and fetches a fresh live manifest.
It does not seek back to the paused time. Pausing stops stream downloads while
retaining a paused media session for headphone controls. Both Media Session
play/pause commands and a direct audio-element resume follow the live restart
path. The player also handles media commands forwarded to its native window.
After a sleep/wake gap or a stalled connection, wanted playback reconnects
live; an intentionally paused radio is not automatically started.

The public stream is https://live.advailo.com/audio/live/playlist.m3u8. Normal
broadcast/encoder and HLS latency still applies; live means the current live
edge of that stream, not zero delay from the studio. Audio is not recorded.

The player uses the installed WebView2 media engine within the desktop app,
without an external browser tab, plus the bundled official hls.js 1.7.4.
Its npm package SHA-512 was verified before extraction. Its original license
and package identity are in Player/vendor. Keep the Player folder beside the
executable and the existing three DLLs. PlayerBrowser in Data holds the
embedded player's own profile; volume is local to this app.

Validation: player-core.test.js passed a simulated three-minute pause/resume,
direct device resume, stale callback protection, cancelled retries, sleep
reconnection and stop. A muted real-stream WebView2 integration check passed
initial playback, pause, a second fresh live connection, and a third fresh
connection from resuming the audio element directly. The test result is in
player-check.json. Physical removal/replacement of Bluetooth headphones was
not tested: the headset and OS must deliver pause/play to this app. If another
media app takes those controls, use this player's Resume live or Reconnect
live. Try the headphone sensor once after switching away from Radio Garden.

v1.5: Alerts only while listening
Automatic song popups now appear only while this app's player is actually
playing. Paused, stopped, connecting, buffering and failed playback stay
quiet. Playback state is checked before and after translation, and leaving
playing dismisses an existing alert and cancels any pending automatic alert.
There is no backlog of missed popups when playback resumes.

Metadata polling, last-50 history, translations and the English tray/menu-bar
hover text keep updating regardless of playback. Pause notifications now
suppresses alerts only and also leaves cataloguing running. Explicit Show
latest song requests remain available while the stream is paused/stopped.


v1.6: Bilingual player display
The player window now uses the same translation results as the toaster:
Latvian song title, Latvian artist, English song title, English artist. The
Latvian pair is emphasized at the top; English is underneath in blue. Opening
the player after metadata has already arrived reuses those same translated
rows. English tray hover and OS media-control metadata stay in English.
The window height accommodates the four rows and playback controls.

A real WebView2 rendering check passed for Silta Sirds / Musiq / Warm Heart /
Musiq, and the controls fit without scrolling at the default size. The shared
Mac player files are identical; native Mac execution remains untested.
