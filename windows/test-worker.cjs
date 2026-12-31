const assert = require('node:assert/strict');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const build = path.resolve(process.argv[2] || path.join(__dirname, 'build'));
const result = spawnSync(process.execPath, [path.join(build, 'live-worker.js')], {
  input: 'START ru latin1995 en-ru-uk\nSTOP\n',
  encoding: 'utf8', timeout: 90000, maxBuffer: 1024 * 1024
});
if (result.error) throw result.error;
assert.equal(result.status, 0, result.stderr);
const lines = result.stdout.trim().split(/\r?\n/);
assert.ok(lines.includes('R'), result.stdout);
assert.ok(lines.includes('D'), result.stdout);
assert.ok(!lines.some(line => line.startsWith('E')), result.stdout);
console.log('Windows worker smoke test passed.');
