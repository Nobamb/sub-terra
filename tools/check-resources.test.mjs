import test from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { audit, compare } from './check-resources.mjs';

const root = 'sub-terra/Assets/_Project/';
const image = root + 'Resources/Icon.png';
const scene = root + 'Mine.unity';
const local = 'a'.repeat(32), external = 'b'.repeat(32);
const meta = guid => 'fileFormatVersion: 2\nguid: ' + guid + '\n';
const yaml = '%YAML 1.1\n';
const ref = guid => '  m_Sprite: {fileID: 21300000, guid: ' + guid + ', type: 3}\n';
const fixture = {
  'sub-terra/Assets/_Project.meta': meta('1'.repeat(32)),
  [root + 'Resources.meta']: meta('2'.repeat(32)),
  [root + 'Scripts.meta']: meta('3'.repeat(32)),
  [image]: '', [image + '.meta']: meta(local),
  [scene]: yaml + ref(local), [scene + '.meta']: meta('4'.repeat(32)),
  [root + 'Scripts/Test.cs']: 'var icon = Resources.Load<Sprite>("Icon");',
  [root + 'Scripts/Test.cs.meta']: meta('5'.repeat(32)),
};
function check(changes = {}) {
  const files = { ...fixture, ...changes };
  return audit(new Set(Object.keys(files).filter(k => files[k] !== null)),
    k => files[k], { '.png': ['Resources/Icon'] }, { [external]: 'package/Script.cs' });
}

test('valid local, built-in, registered, embedded and null references', () => {
  const embedded = 'c'.repeat(32);
  assert.deepEqual(check({
    'sub-terra/Packages/demo/Foo.cs': '',
    'sub-terra/Packages/demo.meta': meta('7'.repeat(32)),
    'sub-terra/Packages/demo/Foo.cs.meta': meta(embedded),
    [scene]: yaml + ref(local) + ref(external) + ref(embedded) +
      ref('0000000000000000f000000000000000') + '  m_Image: {fileID: 0}\n',
  }), []);
});

test('missing or malformed metadata cannot satisfy a scene reference', () => {
  for (const [value, kind] of [[null, 'missing-meta'], [meta(local + 'a'), 'invalid-guid']]) {
    const issues = check({ [image + '.meta']: value });
    assert.ok(issues.some(x => x.kind === kind && x.path === image + '.meta'));
    assert.ok(issues.some(x => x.kind === 'reference' && x.detail.includes(local) && x.line === 2));
  }
});

test('orphan metadata, missing asset and literal Resources.Load path', () => {
  const issues = check({ [image]: null });
  for (const kind of ['orphan-meta', 'required', 'reference', 'resource-path'])
    assert.ok(issues.some(x => x.kind === kind), kind);
});

test('wrong extension, duplicate owners and package collision', () => {
  const wrong = root + 'Resources/Icon.jpg';
  assert.ok(check({ [image]: null, [wrong]: '' }).some(x => x.kind === 'extension' && x.detail.includes(wrong)));
  const duplicate = check({ [scene + '.meta']: meta(local) }).find(x => x.kind === 'duplicate-guid');
  assert.ok(duplicate.detail.includes(scene) && duplicate.detail.includes(image));
  assert.ok(check({ [scene + '.meta']: meta(external) }).some(x => x.kind === 'duplicate-guid'));
});

test('base warnings survive line shifts, new occurrences in prefabs fail', () => {
  const prefab = root + 'Item.prefab';
  const missing = ref('9'.repeat(32));
  const issue = body => check({ [prefab]: yaml + body, [prefab + '.meta']: meta('6'.repeat(32)) });
  const result = compare(issue('\n' + missing + missing), issue(missing));
  assert.equal(result.warnings.length, 1);
  assert.equal(result.errors.length, 1);
  assert.equal(result.errors[0].path, prefab);
  assert.equal(result.errors[0].line, 4);
});

test('CLI passes valid files, warns on old problems, fails new deletion in temporary git trees', t => {
  const dir = mkdtempSync(join(tmpdir(), 'subterra-resources-'));
  t.after(() => rmSync(dir, { recursive: true, force: true }));
  const tool = fileURLToPath(new URL('check-resources.mjs', import.meta.url));
  const policy = JSON.parse(readFileSync(new URL('required-resources.json', import.meta.url)));
  const create = (name, missingCount) => {
    const cwd = join(dir, name);
    mkdirSync(cwd);
    const write = (file, body) => {
      mkdirSync(dirname(join(cwd, file)), { recursive: true });
      writeFileSync(join(cwd, file), body);
    };
    const folders = new Set();
    let id = 0, index = 0;
    const next = () => meta((++id).toString(16).padStart(32, '0'));
    for (const [ext, names] of Object.entries(policy)) {
      for (const key of names) {
        const file = root + key + ext;
        for (let f = dirname(file).replaceAll('\\', '/'); f !== 'sub-terra/Assets'; f = f.slice(0, f.lastIndexOf('/')))
          folders.add(f);
        write(file, yaml);
        if (++index > missingCount) write(file + '.meta', next());
      }
    }
    for (const f of folders) write(f + '.meta', next());
    execFileSync('git', ['init', '-q'], { cwd });
    return cwd;
  };
  const run = (cwd, ...args) => spawnSync(process.execPath, [tool, ...args], { cwd, encoding: 'utf8' });
  const clean = create('clean', 0);
  const base = create('base', 1);
  const candidate = create('candidate', 3);
  const pass = run(clean);
  assert.equal(pass.status, 0, pass.stdout + pass.stderr);
  const old = run(base, '--base', base);
  assert.equal(old.status, 0, old.stderr);
  assert.match(old.stdout, /warning \[missing-meta\]/);
  const fail = run(candidate, '--base', base);
  assert.equal(fail.status, 1, fail.stderr);
  assert.match(fail.stdout, /error \[missing-meta\]/);
});
