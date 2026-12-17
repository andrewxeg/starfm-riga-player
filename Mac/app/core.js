'use strict';
const fs = require('node:fs');
const path = require('node:path');

function parseTrack(body) {
  try {
    // The new station feed is newest-first. Do not fall back to an older item.
    const parsed = JSON.parse(body);
    const data = Array.isArray(parsed) ? parsed[0] : parsed;
    if (!data || typeof data !== 'object') return null;
    if (typeof data.artist !== 'string' || typeof data.song !== 'string') return null;
    const artist = data.artist.trim(), song = data.song.trim();
    if (!artist || !song || artist.length > 500 || song.length > 500) return null;
    return { artist, song, key: JSON.stringify([artist, song]) };
  } catch { return null; }
}
function simplify(text) {
  return text.normalize('NFD').replace(/\p{M}/gu, '').replace(/[^\p{L}\p{N}]/gu, '').toLowerCase();
}
function vocalisation(text) { return /^(la){2,}$/.test(simplify(text)); }
function plausible(original, translated) {
  if (typeof translated !== 'string') return false;
  const words = original.match(/\S+/g)?.length || 0;
  const translatedWords = translated.match(/\S+/g)?.length || 0;
  return translated.length <= Math.max(40, original.length * 4) && translatedWords <= Math.max(8, words * 4);
}
function parseTranslation(data, original) {
  if (Number(data.responseStatus) !== 200 || data.quotaFinished === true || typeof data.responseData?.translatedText !== 'string') {
    throw new Error('Translation unavailable or quota exhausted');
  }
  // MyMemory returns JSON text; decode the common entities its translations can contain.
  const text = data.responseData.translatedText.replace(/&(?:amp|lt|gt|quot|apos|#39);/g,
    entity => ({ '&amp;': '&', '&lt;': '<', '&gt;': '>', '&quot;': '"', '&apos;': "'", '&#39;': "'" })[entity]).trim();
  if (!text) throw new Error('Empty translation');
  if (!plausible(original, text)) throw new Error('Implausible translation length');
  return simplify(text) === simplify(original) ? '' : text;
}
class Translator {
  constructor(file, fetcher = globalThis.fetch) {
    this.file = file; this.fetcher = fetcher; this.cache = Object.create(null); this.pending = new Map();
    try {
      const saved = JSON.parse(fs.readFileSync(file, 'utf8'));
      for (const [key, value] of Object.entries(saved)) {
        const [target, source] = JSON.parse(key);
        if (['en', 'lv'].includes(target) && typeof source === 'string' && !vocalisation(source) && plausible(source, value)) this.cache[key] = value;
      }
    } catch { /* first launch or invalid cache */ }
  }
  async translate(text, target) {
    if (vocalisation(text)) return '';
    const key = JSON.stringify([target, text]);
    if (Object.hasOwn(this.cache, key)) return this.cache[key];
    if (this.pending.has(key)) return this.pending.get(key);
    const glossary = target === 'en' && simplify(text) === simplify('Prāta Vētra') ? 'Brainstorm'
      : target === 'lv' && simplify(text) === 'brainstorm' ? 'Prāta Vētra' : null;
    if (glossary) return glossary;
    const job = (async () => {
      try {
        if (Buffer.byteLength(text, 'utf8') > 500) throw new Error('Text exceeds provider limit');
        const params = new URLSearchParams({ q: text, langpair: target === 'en' ? 'lv|en' : 'en|lv' });
        const response = await this.fetcher('https://api.mymemory.translated.net/get?' + params, { signal: AbortSignal.timeout(4000) });
        if (!response.ok) throw new Error('Translation HTTP ' + response.status);
        const value = parseTranslation(await response.json(), text);
        this.cache[key] = value;
        try {
          fs.mkdirSync(path.dirname(this.file), { recursive: true });
          fs.writeFileSync(this.file + '.tmp', JSON.stringify(this.cache));
          fs.renameSync(this.file + '.tmp', this.file);
        } catch { /* cache failures must not hide a song */ }
        return value;
      } catch { return null; }
    })();
    this.pending.set(key, job);
    try { return await job; } finally { this.pending.delete(key); }
  }
  async both(text) {
    const english = await this.translate(text, 'en');
    if (english) return { lv: text, en: english, missing: false };
    const latvian = await this.translate(text, 'lv');
    if (latvian === null) return { lv: 'Latvian translation unavailable', en: text, missing: true };
    return { lv: latvian || text, en: text, missing: english === null };
  }
}
function displayRows(song, artist) { return [song.lv, artist.lv, song.en, artist.en]; }
module.exports = { parseTrack, simplify, parseTranslation, Translator, displayRows, plausible, vocalisation };
