function latinText(text) {
  const letters = { 'ş':'sh', 'Ş':'Sh', 'ç':'ch', 'Ç':'Ch', 'ö':"o'", 'Ö':"O'", 'ğ':"g'", 'Ğ':"G'", 'ı':'i', 'İ':'I' };
  return text.replace(/[şŞçÇöÖğĞıİ]/g, letter => letters[letter]);
}

function normalizeUz(text) {
  return latinText(text).replace(/[ñÑ]/g, c => c === 'ñ' ? 'ng' : 'Ng')
    .replace(/[\u02bb\u02bc\u2018\u2019`]/g, "'");
}

function matchCase(value, source) {
  if (source === source.toLowerCase()) return value;
  if (source === source.toUpperCase()) return value.toUpperCase();
  if (source[0] === source[0].toUpperCase()) return value[0].toUpperCase() + value.slice(1);
  return value;
}

function formatText(text, language, script) {
  if (language !== 'uz') return text;
  text = normalizeUz(text);
  if (script === 'latin1993') {
    const old = { "o'": 'ö', "g'": 'ğ', sh: 'ş', ch: 'ç', ng: 'ñ' };
    return text.replace(/o'|g'|sh|ch|ng/gi, s => matchCase(old[s.toLowerCase()], s));
  }
  if (script !== 'cyrillic') return text;
  const pairs = { "o'": 'ў', "g'": 'ғ', sh: 'ш', ch: 'ч', ng: 'нг', yo: 'ё', yu: 'ю', ya: 'я', ye: 'е' };
  const single = { a:'а', b:'б', d:'д', f:'ф', g:'г', h:'ҳ', i:'и', j:'ж', k:'к', l:'л', m:'м', n:'н', o:'о', p:'п', q:'қ', r:'р', s:'с', t:'т', u:'у', v:'в', x:'х', y:'й', z:'з', "'":'ъ' };
  let result = '';
  for (let i = 0; i < text.length;) {
    const pair = text.slice(i, i + 2);
    const key = pair.toLowerCase();
    if (pairs[key]) { result += matchCase(pairs[key], pair); i += 2; continue; }
    const c = text[i], lower = c.toLowerCase();
    const initial = i === 0 || !/[a-z'\u0400-\u04ff]/i.test(text[i-1]);
    const value = lower === 'e' ? (initial ? 'э' : 'е') : single[lower];
    result += value ? matchCase(value, c) : c;
    i++;
  }
  return result;
}

if (require.main === module) {
  const assert = require('node:assert/strict');
  assert.equal(formatText('Özbekiston, ğalaba, şahar, çoy', 'uz', 'latin1995'), "O'zbekiston, g'alaba, shahar, choy");
  assert.equal(formatText("O'zbekiston, g'alaba, shahar, choy, yangi", 'uz', 'latin1993'), 'Özbekiston, ğalaba, şahar, çoy, yañi');
  assert.equal(formatText("O'zbekiston, g'alaba, shahar, choy, yangi, eski", 'uz', 'cyrillic'), 'Ўзбекистон, ғалаба, шаҳар, чой, янги, эски');
  assert.equal(formatText("ma'no, san'at, Is'hoq", 'uz', 'cyrillic'), 'маъно, санъат, Исъҳоқ');
  assert.equal(formatText('Hello, world!', 'en', 'cyrillic'), 'Hello, world!');
  process.stdout.write('Format tests passed\n');
}
module.exports = { formatText };
