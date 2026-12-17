'use strict';
const { app, BrowserWindow, Menu, Tray, nativeImage, screen, ipcMain, session, shell, powerMonitor } = require('electron');
const fs = require('node:fs');
const path = require('node:path');
const { parseTrack, Translator, displayRows } = require('./core');
const { SongHistory, lookupVideo, validVideo, searchUrl } = require('./history');
const FEED = 'https://tv3.lv/api/1/radio/starfm/songs/';
app.setName('StarFM Riga');
if (!app.requestSingleInstanceLock()) { app.quit(); }
else {
  let feedWindow, tray, toast, translator, timer, history, historyWindow, last = null;
  let linkSequence = 0;
  let radioWindow, radioReady = false, radioPending = null, radioState = { state: 'stopped', desired: false };
  let radioMetadata = { song: 'StarFM Riga', artist: 'Live radio · Latvia' };
  let paused = false, quitting = false, reading = false, loading = false, connected = false;
  let nextReload = 0, sequence = 0, toastTimer;
  let status = 'Connecting to StarFM…', rows = [];
  const store = () => path.join(app.getPath('userData'), 'last-track.json');
  function log(message) {
    try {
      const file = path.join(app.getPath('userData'), 'notifier.log');
      if (fs.existsSync(file) && fs.statSync(file).size > 131072) fs.writeFileSync(file, '');
      fs.appendFileSync(file, new Date().toISOString() + ' ' + message + '\n');
    } catch { /* optional diagnostics */ }
  }
  function menu() {
    if (!tray) return;
    tray.setContextMenu(Menu.buildFromTemplate([
      { label: last ? `${last.artist} — ${last.song}`.slice(0, 160) : 'Waiting for song data…', enabled: false },
      { label: status, enabled: false }, { type: 'separator' },
      { label: 'Radio: ' + radioState.state, enabled: false },
      { label: radioState.desired ? 'Pause radio' : radioState.state === 'paused' ? 'Resume live' : 'Play live', click: () => radioCommand(radioState.desired ? 'pause' : 'play') },
      { label: 'Reconnect live', click: () => radioCommand('live') },
      { label: 'Radio player', click: () => ensureRadio(true) }, { type: 'separator' },
      { label: 'Show latest song', enabled: !!last, click: () => showSong(last) },
      { label: 'Recently played (last 50)', click: () => showHistory() },
      { label: 'Pause notifications', type: 'checkbox', checked: paused, click: item => {
        paused = item.checked; sequence++;
        status = paused ? 'Song alerts paused' : 'Checking every 20 seconds';
        if (paused) dismissToast();
        menu();
      } },
      { label: 'Connection window', click: () => feedWindow.show() },
      { type: 'separator' }, { label: 'Quit StarFM Riga', click: () => app.quit() }
    ]));
  }
  function ensureRadio(show = true) {
    if (radioWindow && !radioWindow.isDestroyed()) { if (show) { radioWindow.show(); radioWindow.focus(); } return; }
    radioReady = false;
    radioWindow = new BrowserWindow({ title: 'StarFM Riga — live radio', icon: path.join(__dirname, 'icon.png'), width: 650, height: 640, minWidth: 570, minHeight: 590, show,
      webPreferences: { preload: path.join(__dirname, 'player-preload.js'), contextIsolation: true, sandbox: true, nodeIntegration: false, backgroundThrottling: false, autoplayPolicy: 'no-user-gesture-required' }
    });
    radioWindow.setMenu(null);
    radioWindow.webContents.setWindowOpenHandler(() => ({ action: 'deny' }));
    radioWindow.webContents.on('will-navigate', event => event.preventDefault());
    radioWindow.on('close', event => { if (!quitting) { event.preventDefault(); radioWindow.hide(); } });
    radioWindow.loadFile(path.join(__dirname, 'player', 'player.html')).catch(error => log(error.message));
  }
  function radioCommand(command, show = true) {
    ensureRadio(show);
    if (!radioReady) radioPending = command;
    else radioWindow.webContents.send('radio-command', command);
  }
  function setRadioMetadata(song, artist, latvianSong, latvianArtist) {
    radioMetadata = { song, artist, latvianSong: latvianSong || song, latvianArtist: latvianArtist || artist };
    if (radioReady && radioWindow && !radioWindow.isDestroyed()) radioWindow.webContents.send('radio-metadata', radioMetadata);
  }
  ipcMain.on('radio-state', (event, message) => {
    if (event.sender.id !== radioWindow?.webContents.id || !message || typeof message !== 'object') return;
    if (message.type === 'ready') {
      radioReady = true; radioWindow.webContents.send('radio-metadata', radioMetadata);
      if (radioPending) { radioWindow.webContents.send('radio-command', radioPending); radioPending = null; }
    } else if (message.type === 'state' && ['stopped', 'connecting', 'playing', 'paused', 'buffering', 'error'].includes(message.state)) {
      radioState = { state: message.state, desired: message.desired === true };
      if (message.state !== 'playing') { sequence++; dismissToast(); }
      log('Playback: ' + message.state); menu();
    }
  });
  function showHistory() {
    if (historyWindow && !historyWindow.isDestroyed()) { historyWindow.show(); historyWindow.focus(); return; }
    historyWindow = new BrowserWindow({ title: 'StarFM Riga — recently played', icon: path.join(__dirname, 'icon.png'), width: 880, height: 600, minWidth: 640, minHeight: 350,
      webPreferences: { preload: path.join(__dirname, 'history-preload.js'), contextIsolation: true, sandbox: true, nodeIntegration: false }
    });
    historyWindow.setMenu(null);
    historyWindow.webContents.setWindowOpenHandler(() => ({ action: 'deny' }));
    historyWindow.webContents.on('will-navigate', event => event.preventDefault());
    historyWindow.on('closed', () => { historyWindow = null; linkSequence++; });
    historyWindow.loadFile(path.join(__dirname, 'history.html')).catch(error => log(error.message));
  }
  ipcMain.handle('history-list', event => event.sender.id === historyWindow?.webContents.id ? history.items : []);
  ipcMain.on('history-menu', async (event, id) => {
    if (event.sender.id !== historyWindow?.webContents.id) return;
    const track = history.items.find(item => item.id === id); if (!track) return;
    const ownSequence = ++linkSequence;
    let result = validVideo(track.videoUrl) ? { url: track.videoUrl, title: track.videoTitle } : null;
    if (!result) {
      historyWindow.webContents.send('history-status', 'Looking for a matching YouTube video…');
      result = await lookupVideo(track);
      if (result) { track.videoUrl = result.url; track.videoTitle = result.title; history.save(); }
    }
    if (quitting || ownSequence !== linkSequence || !historyWindow || historyWindow.isDestroyed()) return;
    historyWindow.webContents.send('history-status', result ? 'Matching video found. Right-click any song for YouTube.' : 'No verified video match found. You can search YouTube instead.');
    if (!historyWindow.isFocused()) return;
    const choices = [result ? { label: ('Open YouTube: ' + result.title).slice(0, 160), click: () => { if (validVideo(result.url)) shell.openExternal(result.url).catch(error => log(error.message)); } }
      : { label: 'No matching video found', enabled: false }, { type: 'separator' },
      { label: 'Search YouTube for this song', click: () => shell.openExternal(searchUrl(track)).catch(error => log(error.message)) }];
    Menu.buildFromTemplate(choices).popup({ window: historyWindow });
  });
  function dismissToast() {
    clearTimeout(toastTimer);
    if (toast && !toast.isDestroyed()) toast.destroy();
    toast = null;
  }
  async function updateTooltip(track) {
    const pair = await Promise.all([translator.both(track.song), translator.both(track.artist)]);
    if (!quitting && last?.key === track.key) { tray.setToolTip(`${pair[0].en} - ${pair[1].en}`); setRadioMetadata(pair[0].en, pair[1].en, pair[0].lv, pair[1].lv); history.english(track, pair); }
  }
  async function showSong(track, automatic = false) {
    if (!track) return;
    const eligible = !automatic || (radioState.desired && radioState.state === 'playing');
    const ownSequence = ++sequence;
    const pair = await Promise.all([translator.both(track.song), translator.both(track.artist)]);
    if (quitting) return;
    history.english(track, pair);
    if (last?.key === track.key) { tray.setToolTip(`${pair[0].en} - ${pair[1].en}`); setRadioMetadata(pair[0].en, pair[1].en, pair[0].lv, pair[1].lv); }
    if (paused || ownSequence !== sequence || !eligible || (automatic && (!radioState.desired || radioState.state !== 'playing'))) return;
    rows = displayRows(pair[0], pair[1]);
    dismissToast();
    toast = new BrowserWindow({ width: 460, height: 220, frame: false, show: false,
      resizable: false, movable: false, minimizable: false, maximizable: false,
      focusable: false, skipTaskbar: true, alwaysOnTop: true, backgroundColor: '#1c1e26',
      webPreferences: { preload: path.join(__dirname, 'preload.js'), contextIsolation: true, sandbox: true, nodeIntegration: false }
    });
    toast.setVisibleOnAllWorkspaces(true, { visibleOnFullScreen: true });
    toast.webContents.setWindowOpenHandler(() => ({ action: 'deny' }));
    toast.webContents.on('will-navigate', event => event.preventDefault());
    await toast.loadFile(path.join(__dirname, 'toast.html')).catch(error => log(error.message));
    log('Displayed: ' + rows.join(' | '));
  }
  ipcMain.handle('toast-rows', event => event.sender.id === toast?.webContents.id ? rows : []);
  ipcMain.on('toast-ready', (event, height) => {
    if (event.sender.id !== toast?.webContents.id || !Number.isFinite(height)) return;
    const area = screen.getDisplayNearestPoint(screen.getCursorScreenPoint()).workArea;
    const width = Math.min(460, area.width - 32), h = Math.min(Math.max(160, Math.ceil(height)), area.height - 32);
    toast.setBounds({ x: area.x + area.width - width - 16, y: area.y + area.height - h - 16, width, height: h });
    toast.showInactive();
    toastTimer = setTimeout(dismissToast, 5000);
  });
  ipcMain.on('toast-dismiss', event => { if (event.sender.id === toast?.webContents.id) dismissToast(); });
  async function readFeed() {
    if (reading || loading || !feedWindow || feedWindow.isDestroyed()) return;
    reading = true;
    try {
      const body = await feedWindow.webContents.executeJavaScript('document.body ? document.body.innerText : ""');
      const track = parseTrack(body);
      if (!track) { status = 'Waiting for feed / browser verification'; menu(); return; }
      const initial = !connected;
      if (!connected) { connected = true; feedWindow.hide(); nextReload = Date.now() + 20000; }
      status = paused ? 'Song alerts paused' : 'Checking every 20 seconds';
      history.record(track);
      if (track.key !== last?.key) {
        last = track;
        try { fs.writeFileSync(store(), JSON.stringify(track)); } catch { /* keep in memory */ }
        tray.setToolTip('Updating song…');
        void showSong(track, true);
      } else if (initial) { void updateTooltip(track); }
      menu();
    } catch (error) { log(error.message); status = 'Feed unavailable — retrying'; menu(); }
    finally { reading = false; }
  }
  function reload() {
    if (loading || quitting) return;
    loading = true;
    // Leave enough time for a browser security check to complete.
    nextReload = Date.now() + (connected ? 20000 : 90000);
    feedWindow.loadURL(FEED).catch(error => { loading = false; log(error.message); });
  }
  app.on('second-instance', () => { if (last) void showSong(last); else feedWindow?.show(); });
  app.on('before-quit', () => { quitting = true; sequence++; clearInterval(timer); dismissToast(); radioWindow?.destroy(); tray?.destroy(); });
  app.on('window-all-closed', () => { /* stay in the menu bar */ });
  app.whenReady().then(() => {
    fs.mkdirSync(app.getPath('userData'), { recursive: true });
    translator = new Translator(path.join(app.getPath('userData'), 'translations.json'));
    try { const saved = JSON.parse(fs.readFileSync(store(), 'utf8')); last = parseTrack(JSON.stringify(saved)); } catch { /* first launch */ }
    history = new SongHistory(path.join(app.getPath('userData'), 'history.json'));
    for (const item of history.items) {
      const song = translator.cache[JSON.stringify(['en', item.song])], artist = translator.cache[JSON.stringify(['en', item.artist])];
      if (typeof song === 'string') item.englishSong = song || item.song;
      if (typeof artist === 'string') item.englishArtist = artist || item.artist;
    }
    history.onChange = () => { if (historyWindow && !historyWindow.isDestroyed()) historyWindow.webContents.send('history-changed'); };
    if (last) history.record(last);
    if (process.platform === 'darwin') app.dock.hide();
    const icon = nativeImage.createFromPath(path.join(__dirname, 'tray.png'));
    tray = new Tray(icon);
    tray.setToolTip('StarFM Riga'); menu();
    const feedSession = session.fromPartition('persist:starfm-feed');
    feedSession.setPermissionRequestHandler((_contents, _permission, callback) => callback(false));
    feedWindow = new BrowserWindow({ title: 'StarFM Riga — connection', icon: path.join(__dirname, 'icon.png'), width: 740, height: 520,
      webPreferences: { session: feedSession, contextIsolation: true, sandbox: true, nodeIntegration: false, backgroundThrottling: false }
    });
    feedWindow.setMenu(null);
    feedWindow.webContents.setWindowOpenHandler(() => ({ action: 'deny' }));
    feedWindow.on('close', event => { if (!quitting) { event.preventDefault(); feedWindow.hide(); } });
    feedWindow.webContents.on('did-finish-load', () => { loading = false; void readFeed(); });
    feedWindow.webContents.on('did-fail-load', (_event, code) => { if (code !== -3) loading = false; });
    powerMonitor.on('resume', () => { if (radioState.desired) radioCommand('live', false); });
    reload();
    timer = setInterval(() => {
      void readFeed(); if (Date.now() >= nextReload) reload();
    }, 1000);
  }).catch(error => { console.error(error); app.quit(); });
}
