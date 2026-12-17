'use strict';
const assert = require('node:assert/strict');
const { Player, STREAM } = require('./player-core');
class Audio {
  constructor() { this.handlers = {}; this.paused = true; this.currentTime = 0; this.volume = 0.7; this.muted = false; }
  addEventListener(name, handler) { (this.handlers[name] ||= []).push(handler); }
  fire(name) { for (const handler of this.handlers[name] || []) handler(); }
  pause() { const changed = !this.paused; this.paused = true; if (changed) this.fire('pause'); }
  play() { this.paused = false; this.fire('play'); if (!this.paused) this.fire('playing'); return Promise.resolve(); }
  removeAttribute() { this.src = ''; } load() { this.currentTime = 0; } canPlayType() { return ''; }
}
class Hls {
  static Events = { MEDIA_ATTACHED: 'attached', MANIFEST_PARSED: 'manifest', ERROR: 'error' };
  static isSupported() { return true; }
  constructor(config) { this.config = config; this.handlers = {}; Hls.instances.push(this); this.liveSyncPosition = 50; }
  on(event, handler) { this.handlers[event] = handler; }
  attachMedia(audio) { this.audio = audio; this.handlers.attached(); }
  loadSource(url) { this.url = url; }
  stopLoad() { this.stopped = true; } destroy() { this.destroyed = true; }
  manifest() { this.handlers.manifest(); }
}
Hls.instances = [];
let now = 1000000;
const timers = new Map(); let id = 0;
const audio = new Audio();
const player = new Player(audio, Hls, { now: () => now, schedule: fn => { timers.set(++id, fn); return id; }, cancel: key => timers.delete(key) });
player.playLive(); let first = player.engine; assert.ok(first.url.startsWith(STREAM)); first.manifest();
assert.equal(player.state, 'playing'); assert.equal(audio.currentTime, 50);
player.pause(); assert.equal(player.state, 'paused'); assert.equal(first.stopped, true); assert.equal(audio.paused, true);
now += 180000; player.playLive('headphone-resume'); const second = player.engine;
assert.notEqual(second, first); assert.equal(first.destroyed, true); assert.notEqual(first.url, second.url);
assert.equal(audio.currentTime, 0); second.liveSyncPosition = 230; second.manifest(); assert.equal(audio.currentTime, 230);
assert.equal(player.state, 'playing'); assert.equal(player.connections, 2);
// A device that resumes the audio element directly also gets a fresh connection.
player.pause(); now += 180000; audio.play(); const third = player.engine;
assert.notEqual(third, second); assert.equal(second.destroyed, true); third.manifest(); assert.equal(player.state, 'playing');
// A paused/cancelled old manifest callback cannot resume audio.
player.playLive(); const stale = player.engine; player.pause(); stale.manifest(); assert.equal(audio.paused, true);
player.playLive(); player.retry('offline'); assert.equal(timers.size, 1); player.pause(); assert.equal(timers.size, 0);
player.playLive(); player.engine.manifest(); const beforeSleep = player.engine; now += 180000; player.tick(); assert.notEqual(player.engine, beforeSleep);
player.stop(); assert.equal(player.state, 'stopped'); assert.equal(player.engine, null); assert.equal(audio.paused, true);
console.log('PASS: three-minute media resume creates a new live source; direct device resume, stale callbacks, cancelled retries, sleep recovery and stop.');
