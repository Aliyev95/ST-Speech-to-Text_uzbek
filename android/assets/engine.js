'use strict';
let engine, vad, models = 0, pack = '', langPtr = 0, langSize = 0, errorPtr = 0;
let lid = 0, lidLanguages = [], session = 0, sessionId = 0, lang = 'uz', script = 'latin1995';
let waiting = false, chunks = [], total = 0, check = 0, lastLanguage = 'uz';
let modelMap = {uz:'uz', en:'en-ru-uk', ru:'en-ru-uk', uk:'en-ru-uk'};
let queue = Promise.resolve();
const enc = new TextEncoder(), dec = new TextDecoder();
function enqueue(fn) {
  queue = queue.then(fn).catch(e => { TinyBridge.error(sessionId, String(e.message || e)); });
}
function alloc(n, lidMemory = false) {
  const p = lidMemory ? engine.tinylid_alloc(n) : engine.tinyasr_alloc(n);
  if (!p) throw new Error('WASM memory allocation failed');
  return p;
}
function free(p, n, lidMemory = false) {
  if (lidMemory) engine.tinylid_dealloc(p, n); else engine.tinyasr_dealloc(p, n);
}
function put(bytes, lidMemory = false) {
  const p = alloc(bytes.length, lidMemory);
  new Uint8Array(engine.memory.buffer, p, bytes.length).set(bytes);
  return p;
}
function read(p) {
  if (!p) return '';
  const m = new Uint8Array(engine.memory.buffer);
  let end = p; while (end < m.length && m[end]) end++;
  return dec.decode(m.subarray(p, end));
}
async function asset(name) {
  const r = await fetch(name);
  if (!r.ok) throw new Error('Asset unavailable: ' + name);
  return new Uint8Array(await r.arrayBuffer());
}
const letters = {'ş':'sh','Ş':'Sh','ç':'ch','Ç':'Ch','ö':"o'",'Ö':"O'",'ğ':"g'",'Ğ':"G'",'ı':'i','İ':'I','ñ':'ng','Ñ':'Ng'};
function match(value, source) {
  if (source === source.toLowerCase()) return value;
  if (source === source.toUpperCase()) return value.toUpperCase();
  return value[0].toUpperCase() + value.slice(1);
}
function format(words) {
  let text = (words || []).map(w => w.text).join(' ').replace(/\s+([,.!?;:])/g, '$1').trim();
  if (lang !== 'uz') return text;
  text = text.replace(/[şŞçÇöÖğĞıİñÑ]/g, c => letters[c]).replace(/[\u02bb\u02bc\u2018\u2019`]/g, "'");
  if (script === 'latin1993') {
    const m = {"o'":'ö',"g'":'ğ',sh:'ş',ch:'ç',ng:'ñ'};
    return text.replace(/o'|g'|sh|ch|ng/gi, s => match(m[s.toLowerCase()], s));
  }
  if (script !== 'cyrillic') return text;
  const pairs = {"o'":'ў',"g'":'ғ',sh:'ш',ch:'ч',ng:'нг',yo:'ё',yu:'ю',ya:'я',ye:'е'};
  const single = {a:'а',b:'б',d:'д',f:'ф',g:'г',h:'ҳ',i:'и',j:'ж',k:'к',l:'л',m:'м',n:'н',o:'о',p:'п',q:'қ',r:'р',s:'с',t:'т',u:'у',v:'в',x:'х',y:'й',z:'з',"'":'ъ'};
  let out = '';
  for (let i = 0; i < text.length;) {
    const pair = text.slice(i, i+2), p = pairs[pair.toLowerCase()];
    if (p) { out += match(p, pair); i += 2; continue; }
    const c = text[i], lower = c.toLowerCase();
    const initial = i === 0 || !/[a-z'\u0400-\u04ff]/i.test(text[i-1]);
    const v = lower === 'e' ? (initial ? 'э' : 'е') : single[lower];
    out += v ? match(v, c) : c; i++;
  }
  return out;
}
function events(p) {
  for (const e of JSON.parse(read(p) || '[]')) {
    if (e.type === 'commit') { const t = format(e.words); if (t) TinyBridge.commit(sessionId, t); }
    else if (e.type === 'partial') TinyBridge.partial(sessionId, format([...(e.open||[]), ...(e.tail||[])]));
  }
}
async function selectModel(code) {
  const next = modelMap[code];
  if (!next) throw new Error('Language model not installed: ' + code);
  if (pack !== next) {
    const bytes = await asset(next + '.tzf');
    if (models) { engine.tinyasr_free(models); models = 0; pack = ''; }
    const m = put(bytes), v = put(vad);
    try {
      new Uint8Array(engine.memory.buffer, errorPtr, 512).fill(0);
      models = engine.tinyasr_load(m, bytes.length, v, vad.length, errorPtr, 512);
    } finally { free(m, bytes.length); free(v, vad.length); }
    if (!models) throw new Error(read(errorPtr) || 'ASR model failed');
    pack = next;
  }
  if (langPtr) free(langPtr, langSize);
  const bytes = enc.encode((code === 'uz' ? 'uz-Latn' : code) + '\0');
  langPtr = put(bytes); langSize = bytes.length;
}
function closeSession() {
  if (session) { engine.tinyasr_session_free(session); session = 0; }
  waiting = false; chunks = []; total = check = 0;
}
async function begin(code) {
  lang = code;
  await selectModel(code);
  new Uint8Array(engine.memory.buffer, errorPtr, 512).fill(0);
  session = engine.tinyasr_session_new(models, langPtr, engine.tinyasr_clock(), 1, 0, errorPtr, 512);
  if (!session) throw new Error(read(errorPtr) || 'ASR session failed');
}
async function loadLid() {
  if (lid) return;
  const bytes = await asset('tinylid.bin'), p = put(bytes, true);
  try { lid = engine.tinylid_load(p, bytes.length); } finally { free(p, bytes.length, true); }
  if (!lid) throw new Error('TinyLID model failed');
  const v = put(vad, true);
  try { if (engine.tinylid_set_vad(lid, v, vad.length) !== 0) throw new Error('TinyLID VAD failed'); }
  finally { free(v, vad.length, true); }
  lidLanguages = Array.from({length:engine.tinylid_num_languages(lid)}, (_,i) => read(engine.tinylid_language(lid,i)));
}
function rank(audio) {
  const size = audio.length * 4, p = alloc(size, true), s = alloc(size, true), q = alloc(lidLanguages.length * 4, true);
  try {
    new Float32Array(engine.memory.buffer, p, audio.length).set(audio);
    const n = Number(engine.tinylid_speech(lid, p, audio.length, s));
    if (n < 0 || n > audio.length) throw new Error('Invalid VAD result');
    if (n < 7200) return {seconds:n/16000, ranking:[]};
    if (engine.tinylid_predict(lid, s, n, 16000, 0, q) !== 0) throw new Error('Language detection failed');
    const probs = new Float32Array(engine.memory.buffer, q, lidLanguages.length);
    const ranking = lidLanguages.map((language,i) => ({language, p:probs[i]})).sort((a,b) => b.p-a.p);
    return {seconds:n/16000, ranking};
  } finally { free(p,size,true); free(s,size,true); free(q,lidLanguages.length*4,true); }
}
function push(samples) {
  if (!session || !samples.length) return;
  const p = alloc(samples.length*4);
  try {
    new Float32Array(engine.memory.buffer,p,samples.length).set(samples);
    events(engine.tinyasr_session_push(session,p,samples.length));
  } finally { free(p,samples.length*4); }
}
async function identify(final) {
  if (!waiting || !total) return;
  const audio = new Float32Array(total);
  let offset=0; for (const c of chunks) { audio.set(c,offset); offset+=c.length; }
  const result = rank(audio), first = result.ranking[0], second = result.ranking[1];
  const detected = first && (first.language === 'no' && modelMap['no-Bokmål']
    ? 'no-Bokmål' : first.language);
  const supported = detected && !!modelMap[detected];
  const margin = first ? first.p - (second ? second.p : 0) : 0;
  let chosen = null, fallback = false;
  if (supported && result.seconds >= 1.3 && first.p >= .45 && margin >= .12) chosen = detected;
  else if ((final || total >= 96000) && result.seconds >= .45) {
    if (supported && first.p >= .25 && margin >= .06) chosen = detected;
    else { chosen = lastLanguage; fallback = true; }
  } else if (final) {
    let active = 0;
    for (let i=0; i+320<=audio.length; i+=320) {
      let e=0; for(let j=i;j<i+320;j++) e+=audio[j]*audio[j];
      if (e/320 > .000144) active++;
    }
    if (result.seconds === 0 && active < 6) { waiting=false; chunks=[]; total=0; return; }
    chosen=lastLanguage; fallback=true;
  }
  if (!chosen) return;
  waiting=false;
  if (!fallback) lastLanguage=chosen;
  await begin(chosen);
  TinyBridge.language(sessionId, chosen, fallback);
  for (let i=0;i<audio.length;i+=3200) push(audio.subarray(i,i+3200));
  chunks=[]; total=check=0;
}
function start(id, language, writing, installed) {
  enqueue(async () => {
    closeSession(); sessionId=id;
    modelMap=installed || {uz:'uz', en:'en-ru-uk', ru:'en-ru-uk', uk:'en-ru-uk'};
    if (!modelMap[lastLanguage]) lastLanguage='uz';
    script=['latin1995','latin1993','cyrillic'].includes(writing) ? writing : 'latin1995';
    if (language === 'auto') { await loadLid(); waiting=true; }
    else { lang=modelMap[language] ? language : 'uz'; lastLanguage=lang; await begin(lang); }
    TinyBridge.started(id);
  });
}
function audio(id, b64) {
  enqueue(async () => {
    if (id!==sessionId || (!session && !waiting)) return;
    const raw=atob(b64), samples=new Float32Array(raw.length>>1);
    for(let i=0;i<samples.length;i++) {
      let v=raw.charCodeAt(i*2)|(raw.charCodeAt(i*2+1)<<8); if(v&32768)v-=65536; samples[i]=v/32768;
    }
    if (!waiting) { push(samples); return; }
    chunks.push(samples); total+=samples.length; check+=samples.length;
    if (check>=12800) { check=0; await identify(false); }
    while(waiting && total>160000 && chunks.length>1) total-=chunks.shift().length;
  });
}
function stop(id) {
  enqueue(async () => {
    if(id!==sessionId)return;
    if(waiting) await identify(true);
    if(session) events(engine.tinyasr_session_finish(session));
    closeSession(); TinyBridge.done(id);
  });
}
function cancel(id) { enqueue(async () => { if(id===sessionId) closeSession(); }); }
async function load() {
  const [wasm, v] = await Promise.all([asset('tinyasr.wasm'),asset('silero_vad.onnx')]);
  vad=v;
  engine=(await WebAssembly.instantiate(wasm,{env:{now:()=>performance.now()/1000}})).instance.exports;
  errorPtr=alloc(512);
  TinyBridge.ready();
}
load().catch(e => TinyBridge.error(0,String(e.message||e)));
