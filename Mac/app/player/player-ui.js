'use strict';
const audio = document.getElementById('audio');
const session = navigator.mediaSession;
function post(message) {
  if (window.chrome?.webview) window.chrome.webview.postMessage(message);
  else window.starfmPlayer?.state(message);
}
const player = window.liveRadioPlayer = new LiveRadio.Player(audio, window.Hls, { emit(state) {
  document.getElementById('status').textContent = state.message;
  document.getElementById('toggle').textContent = state.desired ? 'Pause radio' : state.state === 'paused' ? 'Resume live' : 'Play live';
  const badge = document.getElementById('badge'); badge.textContent = state.state === 'playing' ? 'LIVE' : state.state.toUpperCase(); badge.className = state.state;
  if (session) session.playbackState = state.desired ? 'playing' : state.state === 'paused' ? 'paused' : 'none';
  post({ type: 'state', ...state });
} });
try { const saved = Number(localStorage.getItem('volume')); audio.volume = localStorage.getItem('volume') !== null && Number.isFinite(saved) ? Math.max(0, Math.min(1, saved)) : 0.7; } catch { audio.volume = 0.7; }
document.getElementById('volume').value = audio.volume;
document.getElementById('level').textContent = Math.round(audio.volume * 100) + '%';
document.getElementById('volume').addEventListener('input', event => {
  audio.volume = Number(event.target.value); document.getElementById('level').textContent = Math.round(audio.volume * 100) + '%';
  try { localStorage.setItem('volume', audio.volume); } catch {}
});
document.getElementById('toggle').onclick = () => player.toggle();
document.getElementById('live').onclick = () => player.playLive('manual-live');
document.getElementById('stop').onclick = () => player.stop();
window.radioCommand = function (command) {
  if (command === 'play' || command === 'live') player.playLive(command);
  else if (command === 'pause') player.pause();
  else if (command === 'stop') player.stop();
  else if (command === 'toggle') player.toggle();
};
window.radioMetadata = function (song, artist, latvianSong, latvianArtist) {
  document.getElementById('song').textContent = latvianSong || song || 'StarFM Riga';
  document.getElementById('artist').textContent = latvianArtist || artist || 'Live radio · Latvia';
  document.getElementById('song').lang = 'lv'; document.getElementById('artist').lang = 'lv';
  document.getElementById('song-english').textContent = song || 'StarFM Riga';
  document.getElementById('artist-english').textContent = artist || 'Live radio · Latvia';
  if (session && window.MediaMetadata) session.metadata = new MediaMetadata({ title: song || 'StarFM Riga', artist: artist || 'StarFM Riga', album: 'Live radio', artwork: [{ src: new URL('logo.png', location.href).href, sizes: '447x447', type: 'image/png' }] });
};
window.radioMetadata('StarFM Riga', 'Live radio · Latvia');
if (session) {
  for (const [action, handler] of Object.entries({ play: () => player.playLive('headphone-resume'), pause: () => player.pause(), stop: () => player.stop() })) {
    try { session.setActionHandler(action, handler); } catch {}
  }
  for (const action of ['seekbackward', 'seekforward', 'seekto', 'previoustrack', 'nexttrack']) { try { session.setActionHandler(action, null); } catch {} }
}
window.starfmPlayer?.onCommand(window.radioCommand);
window.starfmPlayer?.onMetadata((data) => window.radioMetadata(data.song, data.artist, data.latvianSong, data.latvianArtist));
setInterval(() => { player.tick(); post({ type: 'snapshot', ...player.snapshot() }); }, 1000);
post({ type: 'ready', mediaSession: !!session, hlsSupported: !!window.Hls?.isSupported() });
