import test from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { compare } from './check-resources.mjs';
import { inspectVideo, requiredVideos, scanVideos } from './check-resources-video.mjs';

const policy = 'sub-terra/Assets/_Project/Scripts/App/UI/Guide/GuideVideoPolicy.cs';
const source = readFileSync(new URL('../' + policy, import.meta.url), 'utf8');
function temporary(t) {
  const root = mkdtempSync(join(tmpdir(), 'guide-video-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  return root;
}

test('all five policy groups require both variants including oxygen and facilities', () => {
  const videos = requiredVideos(source);
  assert.ok(videos.size >= 94);
  for (const stem of ['guide-ctrl-move', 'guide-mech-oxygen', 'guide-first-enter',
    'guide-fac-support', 'guide-fac-light', 'controls-ladder-up']) {
    for (const suffix of ['', '-female'])
      assert.equal(videos.get(stem + suffix + '.mp4'), stem.startsWith('controls-') ? 640 : 960);
  }
  assert.throws(() => requiredVideos(source.replaceAll('DemoIds', 'OtherIds')), /DemoIds/);
});

test('male playback fallback never hides a newly missing female file', t => {
  const root = temporary(t);
  mkdirSync(dirname(join(root, policy)), { recursive: true });
  writeFileSync(join(root, policy), source);
  const dir = join(root, 'sub-terra/Assets/StreamingAssets/Video');
  mkdirSync(dir, { recursive: true });
  const scan = () => scanVideos(root, () => []).issues;
  for (const name of ['guide-fac-light.mp4', 'guide-fac-light-female.mp4']) writeFileSync(join(dir, name), '');
  const base = scan();
  rmSync(join(dir, 'guide-fac-light-female.mp4'));
  const { warnings, errors } = compare(scan(), base);
  assert.equal(warnings.length, base.length);
  assert.equal(errors.length, 1);
  assert.equal(errors[0].kind, 'video-missing');
  assert.ok(errors[0].path.endsWith('/guide-fac-light-female.mp4'));
});

test('real MP4 decode detects truncation, wrong dimensions, fps and audio', t => {
  const root = temporary(t);
  const file = join(root, 'sample.mp4');
  const encode = (fps, audio) => execFileSync('ffmpeg', ['-v', 'error', '-y', '-f', 'lavfi',
    '-i', 'testsrc2=size=640x360:rate=' + fps, ...(audio ? ['-f', 'lavfi', '-i', 'anullsrc'] : []),
    '-t', '0.4', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-colorspace', 'bt709',
    '-movflags', '+faststart', file]);
  encode(30, false);
  assert.deepEqual(inspectVideo(file, 640), []);
  const bytes = readFileSync(file);
  writeFileSync(file, bytes.subarray(0, Math.floor(bytes.length * 0.7)));
  assert.ok(inspectVideo(file, 640).length);
  writeFileSync(file, 'bad file');
  assert.deepEqual(inspectVideo(file, 640), ['unreadable MP4']);
  encode(24, true);
  const errors = inspectVideo(file, 960).join('\n');
  assert.match(errors, /960x360/);
  assert.match(errors, /expected 30/);
  assert.match(errors, /audio/);
});
