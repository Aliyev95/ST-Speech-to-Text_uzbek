const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const { performance } = require('node:perf_hooks');
const assets = path.join(__dirname, 'assets');
let ready, failed, errors = [], commits = [], languages = [];
const initialized = new Promise((resolve, reject) => { ready=resolve; failed=reject; });
const context = vm.createContext({
  WebAssembly, TextEncoder, TextDecoder, Uint8Array, Float32Array, performance, atob,
  fetch: async name => ({ ok:true, arrayBuffer: async () => {
    const b=fs.readFileSync(path.join(assets,name));
    return b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength);
  }}),
  TinyBridge: {
    ready, started() {}, partial() {},
    commit(id,text) { commits.push(text); },
    language(id,language,fallback) { languages.push({language,fallback}); },
    done() {}, error(id,message) { errors.push(message); failed(new Error(message)); }
  }
});
async function main() {
  vm.runInContext(fs.readFileSync(path.join(assets,'engine.js'),'utf8'),context);
  await initialized;
  const run = code => vm.runInContext(code,context);
  run("start(1,'auto','latin1995')"); await run('queue');
  const sample=process.argv[2];
  if(sample) {
    const wav=fs.readFileSync(sample), rate=wav.readUInt32LE(24), format=wav.readUInt16LE(20),
      bits=wav.readUInt16LE(34), channels=wav.readUInt16LE(22), off=wav.indexOf(Buffer.from('data'))+8;
    assert.equal(channels,1);
    assert.ok((format===1&&bits===16)||(format===3&&bits===32),'Expected mono PCM16 or float32 WAV');
    const width=bits/8, n=Math.floor((wav.length-off)/width*16000/rate), pcm=Buffer.alloc(n*2);
    for(let i=0;i<n;i++) {
      const p=Math.min(Math.floor(i*rate/16000),Math.floor((wav.length-off)/width)-1);
      const v=format===3?Math.round(wav.readFloatLE(off+p*width)*32768):wav.readInt16LE(off+p*width);
      pcm.writeInt16LE(Math.max(-32768,Math.min(32767,v)),i*2);
    }
    for(let i=0;i<pcm.length;i+=6400) run("audio(1,"+JSON.stringify(pcm.subarray(i,i+6400).toString('base64'))+")");
  } else run("audio(1,'"+Buffer.alloc(6400).toString('base64')+"')");
  await run('queue'); run('stop(1)'); await run('queue');
  assert.deepEqual(errors,[]);
  if(sample) { assert.ok(languages.length); assert.ok(commits.length); }
  console.log(JSON.stringify({languages,commits:commits.length}));
}
main().catch(e => { console.error(e); process.exitCode=1; });
