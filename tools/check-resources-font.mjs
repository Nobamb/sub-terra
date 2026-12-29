import { readFileSync, readdirSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { compare } from './check-resources.mjs';

const project = 'sub-terra/Assets/_Project/';
const folder = project + 'Fonts/';
const settings = 'sub-terra/Assets/TextMesh Pro/Resources/TMP Settings.asset';
const briefing = new Set(['quest.briefing_title', 'quest.briefing_body', 'quest.briefing_confirm']);

// Read just the serialized TMP tables. Local Unity file IDs can exceed Number.MAX_SAFE_INTEGER.
function table(text, name) {
  const match = text.match(new RegExp('^  ' + name + ':[^\\n]*\\n((?:(?:  - |    )[^\\n]*\\n?)*)', 'm'));
  if (!match) throw Error('missing TMP table ' + name);
  return match[1].split(/^  - /m).slice(1);
}

function references(text, name) {
  return table(text, name).filter(row => !/fileID: 0\b/.test(row)).map(row => {
    const guid = row.match(/\bguid: ([a-f0-9]{32})\b/)?.[1];
    if (!guid) throw Error('invalid font reference in ' + name);
    return guid;
  });
}

export function storedCharacters(text) {
  const textures = new Set([...text.matchAll(/^--- !u!28 &(-?\d+)\s*$/gm)].map(m => m[1]));
  const atlases = table(text, 'm_AtlasTextures').map(row => {
    const id = row.match(/fileID: (-?\d+)/)?.[1];
    return id !== '0' && !row.includes('guid:') && textures.has(id);
  });
  const glyphs = new Set();
  for (const row of table(text, 'm_GlyphTable')) {
    const index = row.match(/^m_Index: (\d+)/)?.[1];
    const atlas = row.match(/\bm_AtlasIndex: (\d+)/)?.[1];
    if (index && index !== '0' && atlases[atlas]) glyphs.add(index);
  }
  const chars = new Set();
  for (const row of table(text, 'm_CharacterTable')) {
    const code = row.match(/\bm_Unicode: (\d+)/)?.[1];
    if (code && glyphs.has(row.match(/\bm_GlyphIndex: (\d+)/)?.[1]))
      chars.add(String.fromCodePoint(Number(code)));
  }
  return chars;
}

export function visibleText(value) {
  return value.replace(/<\/?(?:b|i|u|s|color|size|alpha|br|sprite|link|font|mark|voffset|space)(?:[= ][^<>]*)?>/gi, '')
    .replace(/\{\{|\}\}|\{(?:\d+(?::[^{}]+)?|[A-Za-z_]\w*)\}/g, token =>
      token === '{{' || token === '}}' ? token[0] : '')
    .replace(/[\s\p{Cc}]/gu, '');
}

export function scanFonts(root) {
  const read = path => readFileSync(join(root, path), 'utf8').replace(/^\uFEFF/, '').replaceAll('\r\n', '\n');
  const tmp = read(settings);
  const defaultGuid = tmp.match(/^  m_defaultFontAsset: .*guid: ([a-f0-9]{32})/m)?.[1];
  const global = references(tmp, 'm_fallbackFontAssets');
  const paths = new Map();
  for (const file of readdirSync(join(root, folder)).filter(f => f.endsWith('.asset'))) {
    const path = folder + file;
    const guid = read(path + '.meta').match(/^guid: ([a-f0-9]{32})$/m)?.[1];
    if (!guid || paths.has(guid)) throw Error('invalid or duplicate font GUID: ' + path);
    paths.set(guid, path);
  }

  const fonts = new Map();
  function load(path) {
    if (!path) throw Error('TMP font missing from ' + folder);
    if (fonts.has(path)) return fonts.get(path);
    const text = read(path);
    const chars = storedCharacters(text);
    const fallbacks = references(text, 'm_FallbackFontAssetTable');
    fonts.set(path, { chars, fallbacks });
    return fonts.get(path);
  }

  function coverage(primary) {
    const chars = new Set(), seen = new Set();
    function add(path) {
      if (seen.has(path)) return;
      seen.add(path);
      const font = load(path);
      for (const ch of font.chars) chars.add(ch);
      for (const guid of font.fallbacks) add(paths.get(guid));
    }
    add(primary);
    for (const guid of global) add(paths.get(guid));
    add(paths.get(defaultGuid));
    return chars;
  }

  const standard = paths.get(defaultGuid);
  const koreanBriefing = folder + 'StartBriefingNotoSansKR_SDF.asset';
  const pickup = folder + 'SeoulAlrimTTF-Heavy_SDF.asset';
  const sets = new Map([standard, koreanBriefing, pickup].map(path => [path, coverage(path)]));
  const issues = [];
  let count = 0;
  for (const language of ['ko', 'en']) {
    const path = project + 'Resources/Localization/' + language + '.json';
    const { entries } = JSON.parse(read(path));
    if (!entries.length) throw Error('empty translations: ' + path);
    for (const { key, value } of entries) {
      // DemoObjectiveView switches to the regular UI font for the English briefing.
      const primary = language === 'ko' && briefing.has(key) ? koreanBriefing :
        key === 'mine.feedback.bonus_gold_g' ? pickup : standard;
      count++;
      for (const ch of new Set(visibleText(value))) {
        if (sets.get(primary).has(ch)) continue;
        const code = ch.codePointAt(0).toString(16).toUpperCase().padStart(4, '0');
        issues.push({ kind: 'missing-glyph', path, detail: key + ' ' + ch + ' U+' + code + ' font=' + primary });
      }
    }
  }
  return { issues, count };
}

if (resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const args = process.argv.slice(2);
  if (args.length && (args.length !== 2 || args[0] !== '--base'))
    throw Error('Usage: node tools/check-resources-font.mjs [--base <base checkout>]');
  const current = scanFonts('.');
  const { warnings, errors } = compare(current.issues, args.length ? scanFonts(args[1]).issues : []);
  for (const [level, list] of [['warning', warnings], ['error', errors]])
    for (const issue of list) console.log(level + ' [' + issue.kind + '] ' + issue.path + ' ' + issue.detail);
  console.log('Font audit: ' + current.count + ' entries, ' + warnings.length + ' existing, ' + errors.length + ' errors');
  if (errors.length) process.exitCode = 1;
}
