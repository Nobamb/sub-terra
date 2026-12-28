import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { extname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { auditSfx } from './check-resources-sfx.mjs';

const assets = 'sub-terra/Assets/';
const project = assets + '_Project/';
const json = name => JSON.parse(readFileSync(new URL(name, import.meta.url), 'utf8'));
const required = json('required-resources.json');
const external = json('resource-packages.json');
const guidPattern = /^[a-f0-9]{32}$/i;
const builtin = /^0{16}[ef]0{15}$/i;
const empty = /^0{32}$/;
const stem = path => path.slice(0, path.length - extname(path).length);

// Keep the names of binary assets even when CI checks out only text files.
function inventory(root) {
  const list = execFileSync('git', ['ls-files', '-tz', '--cached', '--others', '--exclude-standard',
    '--', 'sub-terra/Assets', 'sub-terra/Packages'], { cwd: root, encoding: 'utf8', maxBuffer: 32 << 20 });
  const files = new Set();
  for (const entry of list.split('\0')) {
    if (!entry) continue;
    const path = entry.slice(2);
    if (entry.startsWith('S ') || existsSync(join(root, path))) files.add(path);
  }
  if (![...files].some(path => path.startsWith(project))) throw Error('Missing project inventory in ' + root);
  return files;
}

function add(map, key, value) {
  if (!map.has(key)) map.set(key, []);
  map.get(key).push(value);
}

export function audit(files, read, policy = required, packages = external) {
  const issues = [];
  const report = (kind, path, detail, line = 1) => issues.push({ kind, path, detail, line });
  const owners = new Map(), resources = new Map(), paths = new Map(), folders = new Set();
  for (const path of files) {
    for (let i = path.lastIndexOf('/'); i > 0; i = path.lastIndexOf('/', i - 1))
      folders.add(path.slice(0, i));
    if (!path.startsWith(assets)) continue;
    if (path.endsWith('.meta')) continue;
    add(paths, stem(path), path);
    const key = path.split('/Resources/')[1];
    if (key && !path.includes('/Editor/')) add(resources, stem(key), path);
  }

  for (const [ext, names] of Object.entries(policy)) {
    for (const name of names) {
      const expected = project + name + ext;
      if (files.has(expected)) continue;
      const found = paths.get(project + name);
      if (found) report('extension', expected, 'found ' + found.join(', '));
      else report('required', expected, 'missing required asset');
    }
  }

  const entries = [...folders].filter(path => path.startsWith(assets));
  for (const names of paths.values()) entries.push(...names);
  for (const path of entries) {
    if (!files.has(path + '.meta')) report('missing-meta', path + '.meta', 'for ' + path);
  }

  for (const path of files) {
    if (!path.endsWith('.meta')) continue;
    const text = read(path);
    const guid = text.match(/^\uFEFF?guid:[ \t]*(\S+)/m)?.[1]?.toLowerCase();
    const target = path.slice(0, -5);
    const orphan = !files.has(target) && !folders.has(target)
      && !/^folderAsset: yes\s*$/m.test(text);
    if (orphan) report('orphan-meta', path, 'missing ' + target);
    if (!guidPattern.test(guid) || empty.test(guid) || builtin.test(guid)) {
      report('invalid-guid', path, 'guid=' + (guid ?? '(missing)'));
      continue;
    }
    if (!orphan) add(owners, guid, path);
  }
  for (const [guid, names] of owners) {
    if (Object.hasOwn(packages, guid)) names.push(packages[guid]);
    if (names.length > 1) report('duplicate-guid', names[0], guid + ' ' + names.sort().join(', '));
  }

  for (const path of files) {
    if (!path.startsWith(assets)) continue;
    if (path.startsWith(project + 'Scripts/') && path.endsWith('.cs')) {
      const lines = read(path).split('\n');
      for (const [i, line] of lines.entries()) {
        if (/^\s*(?:\/\/|\/\*|\*)/.test(line)) continue;
        const literals = /\bResources\.Load(?:<[\w.]+>)?\(\s*"([^"]+)"\s*\)|\bconst\s+string\s+\w*ResourcePath\s*=\s*"([^"]+)"\s*;/g;
        for (const m of line.split('//')[0].matchAll(literals)) {
          const key = m[1] ?? m[2];
          if (!resources.has(key)) report('resource-path', path, key, i + 1);
        }
      }
      continue;
    }
    if (!/\.(unity|prefab)$/.test(path) &&
        !(path.startsWith(project) && /\.(asset|mat|controller|anim)$/.test(path))) continue;
    const text = read(path);
    if (!/^\uFEFF?%YAML/.test(text)) {
      report('serialization', path, 'expected Unity text serialization');
      continue;
    }
    // Only external Unity object references, not arbitrary strings containing "guid".
    const refs = /\{\s*fileID:\s*(-?\d+),\s*guid:\s*([^,}\s]*)/g;
    let pos = 0, line = 1;
    for (const m of text.matchAll(refs)) {
      const guid = m[2].toLowerCase();
      if (m[1] === '0' || builtin.test(guid) || owners.has(guid) || Object.hasOwn(packages, guid)) continue;
      while (pos < m.index) if (text[pos++] === '\n') line++;
      report('reference', path, 'guid=' + guid + ' fileID=' + m[1], line);
    }
  }
  auditSfx(files, read, owners, report);
  return issues;
}

// Ignore line movement, but count repeated uses of the same missing reference.
export function compare(current, previous) {
  const key = x => JSON.stringify([x.kind, x.path, x.detail]);
  const old = new Map();
  for (const issue of previous) old.set(key(issue), (old.get(key(issue)) ?? 0) + 1);
  const warnings = [], errors = [];
  for (const issue of current) {
    const id = key(issue), count = old.get(id) ?? 0;
    if (count > 0) {
      warnings.push(issue);
      old.set(id, count - 1);
    } else errors.push(issue);
  }
  return { warnings, errors };
}

function scan(root) {
  const read = path => readFileSync(join(root, path), 'utf8');
  // Use each revision's own data when the PR changes a requirement or package mapping.
  const policy = (name, fallback) => existsSync(join(root, 'tools', name))
    ? JSON.parse(read('tools/' + name)) : fallback;
  return audit(inventory(root), read, policy('required-resources.json', required),
    policy('resource-packages.json', external));
}

function main(args) {
  if (args.length && (args.length !== 2 || args[0] !== '--base'))
    throw Error('Usage: node tools/check-resources.mjs [--base <base checkout>]');
  const { warnings, errors } = compare(scan('.'), args.length ? scan(args[1]) : []);
  for (const [level, list] of [['warning', warnings], ['error', errors]]) {
    for (const { kind, path, detail, line } of list)
      console.log(level + ' [' + kind + '] ' + path + ':' + line + ' ' + detail);
  }
  console.log('Resource audit: ' + warnings.length + ' existing, ' + errors.length + ' errors');
  if (errors.length) process.exitCode = 1;
}

if (resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main(process.argv.slice(2));
