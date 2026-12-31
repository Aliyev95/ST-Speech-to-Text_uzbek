const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const readline = require('node:readline');
const { performance } = require('node:perf_hooks');
const { formatText } = require('./text-formats');
const { createLanguageId, decideLanguage } = require('./language-id');

function send(type, text = '') {
  process.stdout.write(type + Buffer.from(text, 'utf8').toString('base64') + '\n');
}

function loadEngine() {
  const wasm = fs.readFileSync(path.join(__dirname, 'tinyasr.wasm'));
  const vad = zlib.gunzipSync(fs.readFileSync(path.join(__dirname, 'silero_vad.onnx.gz')));
  const engine = new WebAssembly.Instance(new WebAssembly.Module(wasm), {
    env: { now: () => performance.now() / 1000 }
  }).exports;
  const allocate = size => {
    const pointer = engine.tinyasr_alloc(size);
    if (!pointer) throw new Error('Memory allocation failed');
    return pointer;
  };
  const put = bytes => {
    const pointer = allocate(bytes.length);
    new Uint8Array(engine.memory.buffer, pointer, bytes.length).set(bytes);
    return pointer;
  };
  const read = pointer => {
    if (!pointer) return '';
    const memory = new Uint8Array(engine.memory.buffer);
    let end = pointer;
    while (memory[end]) end++;
    return Buffer.from(memory.subarray(pointer, end)).toString('utf8');
  };
  const errorPointer = allocate(512);
  let models = 0, pack = '', language = 0, languageSize = 0;
  function selectLanguage(lang, requestedPack) {
    const nextPack = requestedPack || (lang === 'uz' ? 'uz' : 'en-ru-uk');
    if (!/^[a-z0-9-]+$/.test(nextPack)) throw new Error('Invalid model pack');
    if (pack !== nextPack) {
      const folder = nextPack === 'uz' || nextPack === 'en-ru-uk' ? __dirname : process.env.ST_MODEL_DIR;
      if (!folder) throw new Error('Model directory unavailable');
      const model = zlib.gunzipSync(fs.readFileSync(path.join(folder, nextPack + '.tzf.gz')));
      const mp = put(model), vp = put(vad);
      new Uint8Array(engine.memory.buffer, errorPointer, 512).fill(0);
      let next;
      try { next = engine.tinyasr_load(mp, model.length, vp, vad.length, errorPointer, 512); }
      finally { engine.tinyasr_dealloc(mp, model.length); engine.tinyasr_dealloc(vp, vad.length); }
      if (!next) throw new Error(read(errorPointer) || 'Could not load model');
      if (models) engine.tinyasr_free(models);
      models = next; pack = nextPack;
    }
    if (language) engine.tinyasr_dealloc(language, languageSize);
    const bytes = Buffer.from((lang === 'uz' ? 'uz-Latn' : lang) + '\0');
    language = put(bytes); languageSize = bytes.length;
  }
  selectLanguage('uz');
  return { engine, vad, selectLanguage, get models() { return models; }, get language() { return language; },
    close() { if (models) engine.tinyasr_free(models); if (language) engine.tinyasr_dealloc(language, languageSize); engine.tinyasr_dealloc(errorPointer, 512); },
    errorPointer, allocate, read };
}

function run() {
  const state = loadEngine();
  const { engine, errorPointer, allocate, read } = state;
  let session = 0, previousPartial = '', lang = 'uz', script = 'latin1995';
  let automatic = false, waiting = false, lid = null, lastDetected = 'uz', selectedPack;
  let pending = [], pendingCount = 0, sinceCheck = 0;
  const format = words => formatText((words || []).map(word => word.text).join(' ')
    .replace(/\s+([,.!?;:])/g, '$1').trim(), lang, script);
  const events = pointer => {
    for (const event of JSON.parse(read(pointer) || '[]')) {
      if (event.type === 'commit') {
        const text = format(event.words);
        if (text) send('C', text);
        previousPartial = '';
      } else if (event.type === 'partial') {
        const text = format([...(event.open || []), ...(event.tail || [])]);
        if (text !== previousPartial) send('P', text);
        previousPartial = text;
      }
    }
  };
  function begin(code) {
    lang = code;
    state.selectLanguage(code, automatic ? undefined : selectedPack);
    new Uint8Array(engine.memory.buffer, errorPointer, 512).fill(0);
    session = engine.tinyasr_session_new(state.models, state.language, engine.tinyasr_clock(), 1, 0, errorPointer, 512);
    if (!session) throw new Error(read(errorPointer) || 'Could not start session');
    previousPartial = '';
  }
  function push(samples) {
    if (!session || !samples.length) return;
    const pointer = allocate(samples.length * 4);
    try {
      new Float32Array(engine.memory.buffer, pointer, samples.length).set(samples);
      events(engine.tinyasr_session_push(session, pointer, samples.length));
    } finally { engine.tinyasr_dealloc(pointer, samples.length * 4); }
  }
  function resetPending() { pending = []; pendingCount = 0; sinceCheck = 0; }
  function attempt(final) {
    if (!waiting || !pendingCount) return;
    const audio = new Float32Array(pendingCount);
    let offset = 0;
    for (const chunk of pending) { audio.set(chunk, offset); offset += chunk.length; }
    let decision;
    try {
      const result = lid.analyze(audio);
      if (result.seconds < .45 && final) {
        let activeFrames = 0;
        for (let i = 0; i + 320 <= audio.length; i += 320) {
          let energy = 0;
          for (let j = i; j < i + 320; j++) energy += audio[j] * audio[j];
          if (energy / 320 > .000144) activeFrames++;
        }
        if (result.seconds === 0 && activeFrames < 6) { waiting = false; resetPending(); return; }
        decision = { language: lastDetected, fallback: true };
      } else {
        decision = decideLanguage(result, final || (pendingCount >= 96000 && result.seconds >= .45), lastDetected);
      }
    } catch (error) {
      decision = { language: lastDetected, fallback: true };
    }
    if (!decision) return;
    waiting = false;
    if (!decision.fallback) lastDetected = decision.language;
    begin(decision.language);
    send('L', decision.language + (decision.fallback ? '|fallback' : '|auto'));
    for (let i = 0; i < audio.length; i += 3200) push(audio.subarray(i, i + 3200));
    resetPending();
  }
  const input = readline.createInterface({ input: process.stdin, crlfDelay: Infinity });
  input.on('line', line => {
    try {
      if (line === 'START' || line.startsWith('START ')) {
        if (session) { engine.tinyasr_session_free(session); session = 0; }
        const parts = line.split(' ');
        automatic = parts[1] === 'auto';
        lang = decodeURIComponent(parts[1] || 'uz');
        selectedPack = parts[3] && parts[3] !== '-' ? parts[3] : undefined;
        script = ['latin1995', 'latin1993', 'cyrillic'].includes(parts[2]) ? parts[2] : 'latin1995';
        waiting = automatic;
        resetPending();
        previousPartial = '';
        if (automatic) {
          try { if (!lid) lid = createLanguageId(engine, state.vad); }
          catch (error) {
            waiting = false; begin(lastDetected); send('L', lastDetected + '|fallback');
          }
        } else { lastDetected = lang; begin(lang); }
      } else if (line.startsWith('A') && (session || waiting)) {
        const pcm = Buffer.from(line.slice(1), 'base64');
        const count = Math.floor(pcm.length / 2);
        if (!count) return;
        const samples = new Float32Array(count);
        for (let i = 0; i < count; i++) samples[i] = pcm.readInt16LE(i * 2) / 32768;
        if (waiting) {
          pending.push(samples); pendingCount += count; sinceCheck += count;
          if (sinceCheck >= 12800) { sinceCheck = 0; attempt(false); }
          // Bound memory during long silence, retaining the most recent audio.
          while (waiting && pendingCount > 160000 && pending.length > 1) {
            pendingCount -= pending.shift().length;
          }
        } else push(samples);
      } else if (line === 'STOP') {
        if (waiting) { attempt(true); waiting = false; resetPending(); }
        if (session) {
          events(engine.tinyasr_session_finish(session));
          engine.tinyasr_session_free(session); session = 0;
        }
        send('D');
      }
    } catch (error) {
      waiting = false; resetPending();
      if (session) { engine.tinyasr_session_free(session); session = 0; }
      send('E', String(error.message || error));
    }
  });
  input.on('close', () => {
    if (session) engine.tinyasr_session_free(session);
    if (lid) lid.close();
    state.close();
  });
  send('R');
}
try { run(); } catch (error) { send('E', String(error.message || error)); process.exitCode = 1; }
