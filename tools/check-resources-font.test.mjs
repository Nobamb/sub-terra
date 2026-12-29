import assert from 'node:assert/strict';
import test from 'node:test';
import { mkdtempSync, mkdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { scanFonts, storedCharacters, visibleText } from './check-resources-font.mjs';

const atlas = '-3937285369958721982';
const main = '1'.repeat(32), other = '2'.repeat(32), bonus = '3'.repeat(32);
function asset(char, fallback) {
  return [
    '--- !u!28 &' + atlas, 'Texture2D:', '--- !u!114 &11400000', 'MonoBehaviour:',
    '  m_GlyphTable:', '  - m_Index: 19', '    m_AtlasIndex: 0',
    '  m_CharacterTable:', '  - m_ElementType: 1', '    m_Unicode: ' + char.codePointAt(0),
    '    m_GlyphIndex: 19', '  m_AtlasTextures:', '  - {fileID: ' + atlas + '}',
    fallback ? '  m_FallbackFontAssetTable:\n  - {fileID: 11400000, guid: ' + fallback + ', type: 2}' :
      '  m_FallbackFontAssetTable: []', '',
  ].join('\n');
}

test('requires a stored glyph and matching atlas, preserving exact 64-bit file IDs', () => {
  const text = asset('힣');
  assert.deepEqual([...storedCharacters(text)], ['힣']);
  for (const broken of ['m_GlyphIndex: 19', 'm_AtlasIndex: 0', '&' + atlas, 'fileID: ' + atlas])
    assert.equal(storedCharacters(text.replace(broken, broken.slice(0, -1) + '1')).size, 0);
  assert.throws(() => storedCharacters('invalid'), /missing TMP table/);
});

test('ignores formatting, whitespace and tokens, retaining visible punctuation and escaped braces', () => {
  assert.equal(visibleText('<color=#ABCD01><b>가</b> {0:N0}\n{count}</color>{{A}}<size=60%>’</size>'), '가{A}’');
});

function fixture(t) {
  const root = mkdtempSync(join(tmpdir(), 'font-audit-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  function write(path, text) {
    const file = join(root, 'sub-terra/Assets', path);
    mkdirSync(dirname(file), { recursive: true });
    writeFileSync(file, text);
  }
  write('TextMesh Pro/Resources/TMP Settings.asset',
    '  m_defaultFontAsset: {fileID: 11400000, guid: ' + main + ', type: 2}\n  m_fallbackFontAssets: []\n');
  for (const [name, guid, ch] of [['Standard', main, 'A'], ['StartBriefingNotoSansKR_SDF', other, '한'],
    ['SeoulAlrimTTF-Heavy_SDF', bonus, 'G']]) {
    const path = '_Project/Fonts/' + name + '.asset';
    write(path, asset(ch));
    write(path + '.meta', 'guid: ' + guid + '\n');
  }
  for (const lang of ['ko', 'en'])
    write('_Project/Resources/Localization/' + lang + '.json', JSON.stringify({ entries: [
      { key: 'quest.briefing_body', value: lang === 'ko' ? '한A' : 'A' },
      { key: 'mine.feedback.bonus_gold_g', value: 'GA' },
    ] }));
  return { root, write };
}

test('routes by language and key, follows only connected fallbacks and handles cycles', t => {
  const { root, write } = fixture(t);
  assert.deepEqual(scanFonts(root).issues, []);
  write('_Project/Resources/Localization/en.json', JSON.stringify({ entries: [
    { key: 'quest.briefing_body', value: '한한' },
  ] }));
  const result = scanFonts(root);
  assert.equal(result.issues.length, 1);
  assert.match(result.issues[0].detail, /quest.briefing_body 한 U\+D55C/);
  write('_Project/Fonts/Standard.asset', asset('A', other));
  write('_Project/Fonts/StartBriefingNotoSansKR_SDF.asset', asset('한', main));
  assert.deepEqual(scanFonts(root).issues, []);
});

test('CLI warns on unchanged gaps but blocks new untranslated glyph coverage gaps', t => {
  const base = fixture(t), current = fixture(t);
  const tool = fileURLToPath(new URL('check-resources-font.mjs', import.meta.url));
  const run = (...args) => spawnSync(process.execPath, [tool, ...args], { cwd: current.root, encoding: 'utf8' });
  const set = (tree, value) => tree.write('_Project/Resources/Localization/en.json',
    JSON.stringify({ entries: [{ key: 'rescue', value }] }));
  assert.equal(run().status, 0);
  set(current, '’');
  set(base, '’');
  assert.equal(run().status, 1);
  const old = run('--base', base.root);
  assert.equal(old.status, 0);
  assert.match(old.stdout, /warning .*rescue ’ U\+2019/);
  set(current, '’🪨');
  const added = run('--base', base.root);
  assert.equal(added.status, 1);
  assert.match(added.stdout, /error .*rescue 🪨 U\+1FAA8/);
});
