(function (root, factory) {
  if (typeof module === 'object' && module.exports) module.exports = factory();
  else root.LiveRadio = factory();
})(typeof globalThis !== 'undefined' ? globalThis : this, function () {
  'use strict';
  const STREAM = 'https://live.advailo.com/audio/live/playlist.m3u8';
  class Player {
    constructor(audio, Hls, options = {}) {
      this.audio = audio; this.Hls = Hls; this.emit = options.emit || (() => {});
      this.now = options.now || Date.now; this.schedule = options.schedule || setTimeout;
      this.cancel = options.cancel || clearTimeout; this.engine = null; this.generation = 0;
      this.connections = 0; this.desired = false; this.allowedPlay = false; this.state = 'stopped';
      this.message = 'Ready to play live'; this.retryTimer = null; this.retries = 0;
      this.lastTick = this.now(); this.lastProgress = this.now(); this.lastTime = 0;
      audio.addEventListener('play', () => {
        // Unhandled OS/device/native-control resumes must never play the old buffer.
        if (this.allowedPlay && this.desired) { this.allowedPlay = false; return; }
        audio.pause(); this.playLive('device-resume');
      });
      audio.addEventListener('pause', () => {
        if (this.desired && this.state !== 'connecting' && !audio.ended) this.pause();
      });
      audio.addEventListener('playing', () => {
        if (!this.desired) { audio.pause(); return; }
        this.retries = 0; this.lastProgress = this.now(); this.setState('playing', 'LIVE');
      });
      audio.addEventListener('waiting', () => { if (this.desired && this.state === 'playing') this.setState('buffering', 'Buffering live audio…'); });
      audio.addEventListener('error', () => { if (this.desired) this.retry('Stream interrupted'); });
      audio.addEventListener('ended', () => { if (this.desired) this.retry('Reconnecting to live'); });
    }
    setState(state, message) { this.state = state; this.message = message; this.emit(this.snapshot()); }
    snapshot() {
      const live = this.engine?.liveSyncPosition;
      return { state: this.state, message: this.message, desired: this.desired, connections: this.connections,
        currentTime: Number(this.audio.currentTime) || 0, livePosition: Number.isFinite(live) ? live : null,
        liveLag: Number.isFinite(live) ? Math.max(0, live - this.audio.currentTime) : null,
        paused: this.audio.paused, muted: this.audio.muted, volume: this.audio.volume };
    }
    release() {
      const engine = this.engine; this.engine = null;
      if (engine) engine.destroy();
      this.audio.pause(); this.audio.removeAttribute('src'); this.audio.load();
    }
    clearRetry() { if (this.retryTimer !== null) this.cancel(this.retryTimer); this.retryTimer = null; }
    playLive(reason = 'play') {
      this.desired = true; this.allowedPlay = false; this.clearRetry();
      const generation = ++this.generation;
      this.setState('connecting', reason === 'device-resume' ? 'Resuming at live broadcast…' : 'Connecting to live broadcast…');
      this.release(); this.connections++; this.lastProgress = this.now(); this.lastTime = 0;
      // A new HLS instance, MediaSource and manifest are created on EVERY resume.
      const url = STREAM + '?_starfm_live=' + this.now() + '-' + this.connections;
      const startAudio = () => {
        if (!this.desired || generation !== this.generation) return;
        const live = this.engine?.liveSyncPosition;
        if (Number.isFinite(live)) { try { this.audio.currentTime = live; } catch {} }
        this.allowedPlay = true;
        Promise.resolve(this.audio.play()).catch(error => {
          if (generation !== this.generation || !this.desired) return;
          if (error.name === 'NotAllowedError') { this.desired = false; this.setState('error', 'Press Play live to allow playback.'); }
          else this.retry('Unable to play stream');
        });
      };
      if (this.Hls?.isSupported()) {
        const engine = this.engine = new this.Hls({
          liveSyncDurationCount: 2, liveMaxLatencyDurationCount: 4, maxBufferLength: 12,
          maxMaxBufferLength: 20, backBufferLength: 0, liveDurationInfinity: true,
          enableWorker: false, startPosition: -1
        });
        engine.on(this.Hls.Events.MEDIA_ATTACHED, () => {
          if (generation === this.generation && this.desired) engine.loadSource(url);
        });
        engine.on(this.Hls.Events.MANIFEST_PARSED, startAudio);
        engine.on(this.Hls.Events.ERROR, (_event, data) => {
          if (generation === this.generation && this.desired && data.fatal) this.retry('Stream connection interrupted');
        });
        engine.attachMedia(this.audio);
      } else if (this.audio.canPlayType('application/vnd.apple.mpegurl')) {
        this.audio.addEventListener('loadedmetadata', () => {
          if (generation !== this.generation || !this.desired) return;
          if (this.audio.seekable.length) this.audio.currentTime = Math.max(0, this.audio.seekable.end(this.audio.seekable.length - 1) - 0.5);
          startAudio();
        }, { once: true });
        this.audio.src = url; this.audio.load();
      } else { this.desired = false; this.setState('error', 'This media engine cannot play the radio stream.'); }
    }
    pause() {
      this.desired = false; this.allowedPlay = false; ++this.generation; this.clearRetry();
      this.engine?.stopLoad();
      this.setState('paused', 'Paused — Resume will return to live');
      this.audio.pause();
      // Keep the paused media session addressable by headphone controls.
      // Its buffer is never reused: playLive() destroys it before resuming.
    }
    stop() {
      this.desired = false; this.allowedPlay = false; ++this.generation; this.clearRetry();
      this.setState('stopped', 'Stopped'); this.release();
    }
    toggle() { if (this.desired) this.pause(); else this.playLive('resume'); }
    retry(message) {
      if (!this.desired || this.retryTimer !== null) return;
      const delay = Math.min(15000, 1000 * Math.pow(2, Math.min(this.retries++, 4)));
      this.setState('buffering', message + ' — reconnecting live…');
      this.retryTimer = this.schedule(() => { this.retryTimer = null; if (this.desired) this.playLive('reconnect'); }, delay);
    }
    tick() {
      const now = this.now(), gap = now - this.lastTick; this.lastTick = now;
      if (!this.desired) return;
      if (gap > 15000) { this.playLive('wake'); return; }
      const time = Number(this.audio.currentTime) || 0;
      if (time > this.lastTime + 0.1) { this.lastProgress = now; this.lastTime = time; }
      if (now - this.lastProgress > 25000) { this.lastProgress = now; this.playLive('stalled'); return; }
      const live = this.engine?.liveSyncPosition;
      if (this.state === 'playing' && Number.isFinite(live) && live - time > 15) {
        try { this.audio.currentTime = live; } catch { this.playLive('behind-live'); }
      }
    }
  }
  return { Player, STREAM };
});
