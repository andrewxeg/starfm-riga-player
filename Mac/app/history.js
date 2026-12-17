'use strict';
const fs = require('node:fs');
const crypto = require('node:crypto');
const { parseTrack } = require('./core');
function normalized(text) { return text.normalize('NFD').replace(/\p{M}/gu, '').replace(/[^\p{L}\p{N}]/gu, '').toLowerCase(); }
function matches(song, artist, title, owner = '') {
  const hay = normalized(title + ' ' + owner), key = normalized(song);
  const mainArtist = normalized(artist.split(/\[\+\]|\bfeat\.?\b|\bft\.?\b/i)[0]);
  return key.length > 1 && mainArtist.length > 1 && hay.includes(key) && hay.includes(mainArtist);
}
function validVideo(url) { return /^https:\/\/www\.youtube\.com\/watch\?v=[A-Za-z0-9_-]{11}$/.test(url || ''); }
function initialData(html) {
  const match = /(?:var\s+)?ytInitialData\s*=\s*\{/.exec(html);
  if (!match) throw new Error('YouTube results unavailable');
  const start = html.indexOf('{', match.index);
  let depth = 0, quoted = false, escaped = false;
  for (let i = start; i < html.length; i++) {
    const c = html[i];
    if (quoted) {
      if (escaped) escaped = false;
      else if (c === '\\') escaped = true;
      else if (c === '"') quoted = false;
    } else if (c === '"') quoted = true;
    else if (c === '{') depth++;
    else if (c === '}' && --depth === 0) return JSON.parse(html.slice(start, i + 1));
  }
  throw new Error('Incomplete YouTube results');
}
function candidates(node, results = []) {
  if (!node || typeof node !== 'object') return results;
  if (node.videoRenderer) results.push(node.videoRenderer);
  for (const value of Object.values(node)) candidates(value, results);
  return results;
}
function text(value) { return value?.simpleText || (value?.runs || []).map(run => run.text || '').join(''); }
function findVideo(html, track) {
  for (const item of candidates(initialData(html))) {
    const url = 'https://www.youtube.com/watch?v=' + item.videoId;
    const title = text(item.title), owner = text(item.ownerText);
    if (validVideo(url) && matches(track.song, track.artist, title, owner)) return { url, title };
  }
  return null;
}
function searchUrl(track) { return 'https://www.youtube.com/results?search_query=' + encodeURIComponent(track.artist + ' ' + track.song); }
async function lookupVideo(track, fetcher = globalThis.fetch) {
  try {
    const page = await fetcher(searchUrl(track), { signal: AbortSignal.timeout(12000), headers: { 'User-Agent': 'Mozilla/5.0' } });
    if (!page.ok) return null;
    const result = findVideo(await page.text(), track);
    if (!result) return null;
    const response = await fetcher('https://www.youtube.com/oembed?format=json&url=' + encodeURIComponent(result.url), { signal: AbortSignal.timeout(12000) });
    if (!response.ok) return null;
    const meta = await response.json();
    if (!matches(track.song, track.artist, meta.title || '', meta.author_name || '')) return null;
    return { url: result.url, title: meta.title };
  } catch { return null; }
}
class SongHistory {
  constructor(file) {
    this.file = file; this.items = [];
    try {
      const saved = JSON.parse(fs.readFileSync(file, 'utf8'));
      if (Array.isArray(saved)) this.items = saved.filter(item => item && typeof item.id === 'string' && parseTrack(JSON.stringify(item))).slice(0, 50);
    } catch { /* first launch */ }
  }
  save() {
    try { fs.writeFileSync(this.file + '.tmp', JSON.stringify(this.items)); fs.renameSync(this.file + '.tmp', this.file); } catch { /* keep in memory */ }
    this.onChange?.();
  }
  record(track, observed = new Date().toISOString()) {
    if (this.items[0]?.key === track.key) return;
    this.items.unshift({ ...track, id: crypto.randomUUID(), observed });
    this.items = this.items.slice(0, 50); this.save();
  }
  english(track, pair) {
    for (const item of this.items) if (item.key === track.key) { item.englishSong = pair[0].en; item.englishArtist = pair[1].en; }
    this.save();
  }
}
module.exports = { SongHistory, matches, validVideo, initialData, findVideo, searchUrl, lookupVideo };
