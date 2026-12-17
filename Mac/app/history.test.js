'use strict';
const assert = require('node:assert/strict'), fs = require('node:fs'), os = require('node:os'), path = require('node:path');
const { parseTrack } = require('./core');
const { SongHistory, findVideo, lookupVideo, validVideo } = require('./history');
async function test() {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'starfm-history-')), file = path.join(dir, 'history.json');
  const history = new SongHistory(file);
  for (let n = 0; n < 55; n++) history.record(parseTrack(JSON.stringify({ artist: 'Artist', song: 'Song ' + n })));
  assert.equal(history.items.length, 50); assert.equal(history.items[0].song, 'Song 54'); assert.equal(history.items[49].song, 'Song 5');
  const newestId = history.items[0].id;
  history.record(parseTrack('{"artist":"Artist","song":"Song 54"}')); assert.equal(history.items[0].id, newestId);
  history.record(parseTrack('{"artist":"Artist","song":"Song 5"}')); assert.equal(history.items[0].song, 'Song 5'); assert.notEqual(history.items[0].id, newestId);
  assert.equal(new SongHistory(file).items.length, 50);
  const track = { song: 'Lalala', artist: 'Naughty Boy' };
  const video = { videoId: '3O1_3zBUKM8', title: { runs: [{ text: 'Naughty Boy - La la la ft. Sam Smith (Official Video)' }] }, ownerText: { simpleText: 'Naughty Boy' } };
  const html = '<script>var ytInitialData = ' + JSON.stringify({ contents: [{ videoRenderer: video }] }) + ';</script>';
  assert.equal(findVideo(html, track).url, 'https://www.youtube.com/watch?v=3O1_3zBUKM8');
  assert.equal(findVideo(html, { song: 'Unrelated', artist: 'Someone else' }), null);
  assert.equal(validVideo('https://example.com/watch?v=3O1_3zBUKM8'), false);
  const result = await lookupVideo(track, async url => url.includes('/oembed?') ? { ok: true, json: async () => ({ title: 'Naughty Boy - La la la', author_name: 'Naughty Boy' }) } : { ok: true, text: async () => html });
  assert.ok(validVideo(result.url));
  assert.equal(await lookupVideo(track, async () => { throw new Error('offline'); }), null);
  fs.unlinkSync(file); fs.rmdirSync(dir);
  console.log('PASS: 50-track history, order, repeats, persistence, video parsing/matching, oEmbed confirmation, unsafe URLs, and offline fallback.');
}
test().catch(error => { console.error(error); process.exitCode = 1; });
