import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import assert from 'node:assert/strict';

const read = path => JSON.parse(readFileSync(path, 'utf8'));
const packages = 'sub-terra/Packages';
const registry = read('docs/third-party-packages.json');

function unregistered(dependencies, records) {
  return Object.entries(dependencies).flatMap(([id, item]) => {
    const record = records[id];
    return record && record.version === item.version && record.source === item.source
      && ['pending', 'reviewed'].includes(record.status) && record.evidence?.trim()
      ? [] : [id + '@' + item.version];
  });
}

test('all locked dependencies have a versioned inventory entry', () => {
  const { dependencies } = read(packages + '/packages-lock.json');
  for (const [id, item] of Object.entries(dependencies)) {
    if (item.source === 'embedded') item.version = read(packages + '/' + id + '/package.json').version;
  }
  assert.deepEqual(unregistered(dependencies, registry), []);
  const pending = Object.keys(registry).filter(id => registry[id].status === 'pending');
  console.log('Pending distribution review (' + pending.length + '): ' + pending.join(', '));
  if (process.argv.includes('--release')) assert.deepEqual(pending, [], 'PM review required');
});

test('unknown packages, version changes and missing evidence are detected', () => {
  const item = { version: '1', source: 'registry' };
  const records = { sample: { ...item, status: 'pending', evidence: 'fixture' } };
  assert.deepEqual(unregistered({ sample: item }, records), []);
  assert.deepEqual(unregistered({ extra: item }, records), ['extra@1']);
  assert.deepEqual(unregistered({ sample: { ...item, version: '2' } }, records), ['sample@2']);
  records.sample.evidence = '';
  assert.deepEqual(unregistered({ sample: item }, records), ['sample@1']);
});
