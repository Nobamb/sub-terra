const root = 'sub-terra/Assets/_Project/';
const ids = root + 'Scripts/Shared/Audio/SfxId.cs';
const defaults = root + 'Scripts/App/Audio/SfxLibraryDefaults.cs';
const library = root + 'Resources/SfxLibrary.asset';
const silent = new Map([[0, 'None'], [3, 'UiBack']]);

export function auditSfx(files, read, owners, report) {
  const missing = [ids, defaults, library].filter(path => !files.has(path));
  for (const path of missing) report('sfx-source', path, 'missing SFX catalog');
  if (missing.length) return;

  const names = new Map(), clips = new Map(), slots = new Map();
  function insert(map, key, value, path, line) {
    if (map.has(key)) report('sfx-duplicate', path, 'duplicate SFX ID ' + key, line);
    else map.set(key, value);
  }
  const source = path => read(path).replace(/\/\/[^\n]*|\/\*[\s\S]*?\*\//g, s => s.replace(/[^\n]/g, ' '));
  const lineOf = match => match.input.slice(0, match.index).split('\n').length;
  const members = source(ids).match(/enum\s+SfxId[^{]*\{([^}]*)\}/);
  for (const m of (members?.[1] ?? '').matchAll(/(\w+)\s*=\s*(\d+)\b/g)) {
    insert(names, Number(m[2]), m[1], ids, lineOf(members) + lineOf(m) - 1);
  }
  if (!names.size) report('sfx-format', ids, 'expected explicit numeric SfxId members');

  const code = source(defaults);
  const folder = code.match(/\bClipRoot\s*=\s*"([^"]+)"/)?.[1];
  if (!folder) report('sfx-format', defaults, 'missing ClipRoot');
  const entry = /new\s+SfxEntry\s*\(\s*SfxId\.(\w+)\s*,\s*SfxBus\.(\w+)[^)]*\)\s*,\s*"([^"]*)"/g;
  for (const m of code.matchAll(entry)) {
    const [, name, bus, file] = m;
    const path = ['sub-terra', folder, bus, file].join('/');
    insert(clips, name, { path, line: lineOf(m) }, defaults, lineOf(m));
  }
  const data = read(library);
  for (const m of data.matchAll(/^[ \t]*- id:\s*(-?\d+)[^\n]*(?:\n[ \t]+[a-zA-Z_][^\n]*)*/gm)) {
    const clip = m[0].match(/\bclip:\s*\{([^}]*)\}/)?.[1] ?? '';
    insert(slots, Number(m[1]), { clip, line: lineOf(m) }, library, lineOf(m));
  }

  for (const [id, name] of names) {
    if (silent.get(id) === name) continue;
    const label = name + ' (' + id + ')';
    const expected = clips.get(name), slot = slots.get(id);
    if (!expected) report('sfx-default', defaults, label + ' missing default');
    if (!slot) report('sfx-slot', library, label + ' missing slot ' + (expected?.path ?? ''));
    if (!expected) continue;
    // Match PromptB156SfxLibraryBuilder's extension priority.
    const path = ['.wav', '.ogg', '.mp3'].map(ext => expected.path + ext).find(p => files.has(p));
    if (!path) {
      report('sfx-path', defaults, label + ' missing ' + expected.path + '.{wav,ogg,mp3}', expected.line);
      continue;
    }
    if (!slot) continue;
    const guid = slot.clip.match(/\bguid:\s*([a-f0-9]{32})\b/i)?.[1]?.toLowerCase();
    const actual = owners.get(guid)?.map(p => p.slice(0, -5)) ?? [];
    if (!/\bfileID:\s*8300000\b/.test(slot.clip) || !actual.includes(path))
      report('sfx-clip', library, label + ' expected ' + path + ', got ' + (actual.join(', ') || slot.clip || 'null'), slot.line);
  }
  const known = new Set(names.values());
  for (const [name, item] of clips)
    if (!known.has(name)) report('sfx-id', defaults, 'unknown SfxId ' + name, item.line);
  for (const [id, slot] of slots)
    if (!names.has(id)) report('sfx-id', library, 'unknown SfxId ' + id, slot.line);
}
