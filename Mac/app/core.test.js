'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const { parseTrack, parseTranslation, simplify, Translator, displayRows, plausible, vocalisation } = require('./core');
async function main() {
  const feed = [{id:957360,artist:'Ozols',song:'Nekad',date:'2026-12-16 20:04:03'}, {artist:'Bluhm',song:'Low Light'}];
  assert.equal(parseTrack(JSON.stringify(feed)).song, 'Nekad');
  assert.equal(parseTrack(JSON.stringify(feed)).artist, 'Ozols');
  for (const invalid of ['[]', '[null]', '[{}, {"artist":"Old","song":"Track"}]', 'null', '[1]']) assert.equal(parseTrack(invalid), null);
  assert.equal(parseTrack('<html>verification</html>'), null);
  assert.equal(parseTrack('{"artist":null,"song":"x"}'), null);
  assert.equal(parseTrack('{"artist":"x","song":" "}'), null);
  assert.equal(parseTrack('{"artist":" Grēta ","song":" Saulesbrilles "}').artist, 'Grēta');
  assert.equal(simplify('Grēta'), simplify('GRETA'));
  const contaminated = 'BatchSupported property: you can tell here whether the plugin supports the batch translation or not.';
  assert.equal(plausible('Lalala', contaminated), false);
  assert.equal(vocalisation('La la la'), true);
  assert.equal(vocalisation('Lai tev'), false);
  const response = text => ({ responseStatus: 200, responseData: { translatedText: text } });
  assert.equal(parseTranslation(response('Iron Wolf'), 'Dzelzs Vilks'), 'Iron Wolf');
  assert.equal(parseTranslation(response('Disturbed'), 'Disturbed'), '');
  assert.throws(() => parseTranslation({ ...response('bad'), quotaFinished: true }, 'x'));
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'starfm-test-'));
  const file = path.join(dir, 'cache.json');
  let calls = 0;
  const fixtures = { 'lv|en:Lietus iela': 'Rain Street', 'lv|en:Sudden Lights': 'Sudden Lights',
    'en|lv:Sudden Lights': 'Pēkšņas gaismas', 'lv|en:The Sound Of Silence': 'The Sound Of Silence',
    'en|lv:The Sound Of Silence': 'Klusuma skaņa' };
  const translator = new Translator(file, async url => {
    calls++; const u = new URL(url); const key = `${u.searchParams.get('langpair')}:${u.searchParams.get('q')}`;
    assert.ok(Object.hasOwn(fixtures, key), key);
    return { ok: true, json: async () => response(fixtures[key]) };
  });
  assert.deepEqual(await translator.both('Lietus iela'), { lv: 'Lietus iela', en: 'Rain Street', missing: false });
  assert.deepEqual(await translator.both('The Sound Of Silence'), { lv: 'Klusuma skaņa', en: 'The Sound Of Silence', missing: false });
  const artist = await translator.both('Sudden Lights');
  assert.deepEqual(displayRows(await translator.both('Lietus iela'), artist), ['Lietus iela', 'Pēkšņas gaismas', 'Rain Street', 'Sudden Lights']);
  assert.deepEqual(await translator.both('Lalala'), { lv: 'Lalala', en: 'Lalala', missing: false });
  const badFile = path.join(dir, 'bad.json');
  fs.writeFileSync(badFile, JSON.stringify({ [JSON.stringify(['en', 'Lalala'])]: contaminated }));
  const repaired = new Translator(badFile, () => { throw new Error('Vocalisations must not use the network'); });
  assert.equal(Object.keys(repaired.cache).length, 0);
  assert.deepEqual(await repaired.both('Lalala'), { lv: 'Lalala', en: 'Lalala', missing: false });
  fs.unlinkSync(badFile);
  assert.throws(() => parseTranslation(response(contaminated), 'Lalala'));
  const before = calls;
  const cached = new Translator(file, () => { throw new Error('Should use persisted cache'); });
  assert.equal((await cached.both('Sudden Lights')).lv, 'Pēkšņas gaismas');
  assert.equal(calls, before);
  const unavailable = new Translator(path.join(dir, 'missing.json'), async () => { throw new Error('offline'); });
  assert.equal((await unavailable.both('Example')).missing, true);
  assert.equal(Object.keys(unavailable.cache).length, 0);
  fs.unlinkSync(file); fs.rmdirSync(dir);
  console.log('PASS: metadata, Unicode, both translation directions, four-row order, cache persistence, quotas and offline fallback.');
}
main().catch(error => { console.error(error); process.exitCode = 1; });
