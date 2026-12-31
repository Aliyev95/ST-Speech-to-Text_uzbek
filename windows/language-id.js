const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');

// TinyLID and TinyASR share the same WASM instance and linear memory.
function createLanguageId(engine, vad) {
  const alloc = n => {
    const p = engine.tinylid_alloc(n);
    if (!p) throw new Error('TinyLID memory allocation failed');
    return p;
  };
  const put = bytes => {
    const p = alloc(bytes.length);
    new Uint8Array(engine.memory.buffer, p, bytes.length).set(bytes);
    return p;
  };
  const read = p => {
    const memory = new Uint8Array(engine.memory.buffer);
    let end = p;
    while (memory[end]) end++;
    return Buffer.from(memory.subarray(p, end)).toString('utf8');
  };
  const bytes = zlib.gunzipSync(fs.readFileSync(path.join(__dirname, 'tinylid.bin.gz')));
  const p = put(bytes);
  let model;
  try { model = engine.tinylid_load(p, bytes.length); }
  finally { engine.tinylid_dealloc(p, bytes.length); }
  if (!model) throw new Error('Could not load TinyLID');
  try {
    const v = put(vad);
    try {
      if (engine.tinylid_set_vad(model, v, vad.length) !== 0) throw new Error('Could not load TinyLID VAD');
    } finally { engine.tinylid_dealloc(v, vad.length); }
    const count = engine.tinylid_num_languages(model);
    const languages = Array.from({ length: count }, (_, i) => read(engine.tinylid_language(model, i)));

    return {
      analyze(audio) {
        if (!audio.length) return { seconds: 0, ranking: [] };
        const size = audio.length * 4;
        const input = alloc(size), speech = alloc(size), probs = alloc(count * 4);
        try {
          new Float32Array(engine.memory.buffer, input, audio.length).set(audio);
          const n = Number(engine.tinylid_speech(model, input, audio.length, speech));
          if (n < 0 || n > audio.length) throw new Error('Invalid TinyLID speech length');
          if (n === 0) return { seconds: 0, ranking: [] };
          if (n < 7200) return { seconds: n / 16000, ranking: [] };
          const rc = engine.tinylid_predict(model, speech, n, 16000, 0, probs);
          if (rc !== 0) throw new Error('TinyLID prediction failed');
          const values = new Float32Array(engine.memory.buffer, probs, count);
          const ranking = languages.map((language, i) => ({ language, probability: values[i] }))
            .sort((a, b) => b.probability - a.probability);
          return { seconds: n / 16000, ranking };
        } finally {
          engine.tinylid_dealloc(input, size);
          engine.tinylid_dealloc(speech, size);
          engine.tinylid_dealloc(probs, count * 4);
        }
      },
      close() { engine.tinylid_free(model); }
    };
  } catch (error) { engine.tinylid_free(model); throw error; }
}

// A confident full-distribution result avoids forcing unrelated languages into the three choices.
function decideLanguage(result, final, previous = 'uz') {
  const ranked = result.ranking;
  if (!ranked.length) return null;
  const first = ranked[0], second = ranked[1] || { probability: 0 };
  const supported = ['uz', 'ru', 'en'].includes(first.language);
  const margin = first.probability - second.probability;
  if (supported && result.seconds >= 1.3 && first.probability >= .45 && margin >= .12)
    return { language: first.language, fallback: false };
  if (!final) return null;
  if (supported && first.probability >= .25 && margin >= .06)
    return { language: first.language, fallback: false };
  return { language: previous, fallback: true };
}

module.exports = { createLanguageId, decideLanguage };

if (require.main === module) {
  const assert = require('node:assert/strict');
  assert.deepEqual(decideLanguage({ seconds: 2, ranking: [
    { language: 'uz', probability: .8 }, { language: 'ru', probability: .1 }
  ] }, false), { language: 'uz', fallback: false });
  assert.equal(decideLanguage({ seconds: 2, ranking: [
    { language: 'de', probability: .9 }, { language: 'uz', probability: .05 }
  ] }, false), null);
  assert.deepEqual(decideLanguage({ seconds: 2, ranking: [
    { language: 'de', probability: .9 }, { language: 'uz', probability: .05 }
  ] }, true, 'ru'), { language: 'ru', fallback: true });
  console.log('Language selection tests passed');
}
