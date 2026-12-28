import { spawnSync } from 'node:child_process';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { compare } from './check-resources.mjs';

const policy = 'sub-terra/Assets/_Project/Scripts/App/UI/Guide/GuideVideoPolicy.cs';
const directory = 'sub-terra/Assets/StreamingAssets/Video';

// Runtime fallback is for playback only. Both variants of every listed demo are required.
export function requiredVideos(source) {
  const code = source.replace(/\/\/[^\n]*|\/\*[\s\S]*?\*\//g, '');
  const videos = new Map();
  const constant = key => code.match(new RegExp('\\b' + key + '\\s*=\\s*"([^"]+)"'))?.[1];
  if (constant('FemaleSuffix') !== '-female' || constant('Extension') !== '.mp4')
    throw Error('unsupported suffix or extension');
  for (const [list, key] of [
    ['DemoIds', 'Prefix'], ['MechanicIds', 'MechanicPrefix'], ['FirstStepIds', 'FirstPrefix'],
    ['FacilityIds', 'FacilityPrefix'], ['TerminalFileNames', 'TerminalPrefix'],
  ]) {
    const prefix = constant(key)?.match(/^Video\/([a-z-]+)$/)?.[1];
    const body = code.match(new RegExp('\\b' + list + '\\s*=[^{]*\\{([\\s\\S]*?)\\}\\s*;'))?.[1];
    const terminal = list === 'TerminalFileNames';
    const pattern = terminal ? /"terminal\.\w+"\s*,\s*"([\w-]+)"/g : /"([\w.-]+)"/g;
    const ids = [...(body ?? '').matchAll(pattern)].map(m => m[1]);
    if (!prefix || !ids.length || (body.match(/"/g) ?? []).length !== ids.length * (terminal ? 4 : 2))
      throw Error('cannot read ' + key + ' / ' + list);
    for (const id of ids) {
      const stem = id === 'structure' ? 'oxygen' : id.replace(/^(first|fac)\./, '');
      for (const suffix of ['', '-female']) {
        const name = prefix + stem + suffix + '.mp4';
        if (videos.has(name)) throw Error('duplicate video ' + name);
        videos.set(name, terminal ? 640 : 960);
      }
    }
  }
  return videos;
}

function run(tool, args) {
  const result = spawnSync(tool, args, { encoding: 'utf8', timeout: 30000, windowsHide: true });
  if (result.error) throw result.error;
  return result.status === 0 && !result.stderr.trim() ? result.stdout : null;
}

function fps30(rate) {
  const [n, d] = String(rate).split('/').map(Number);
  return d > 0 && n === 30 * d;
}

export function inspectVideo(file, width) {
  const input = ['-v', 'error', '-protocol_whitelist', 'file', '-f', 'mov', '-i', file];
  const info = run('ffprobe', ['-show_streams', '-of', 'json', ...input]);
  if (!info) return ['unreadable MP4'];
  const streams = JSON.parse(info).streams ?? [];
  const video = streams.filter(s => s.codec_type === 'video');
  const errors = [];
  if (streams.some(s => s.codec_type === 'audio')) errors.push('unexpected audio track');
  if (video.length !== 1) return [...errors, 'video tracks=' + video.length + ' expected 1'];
  const [v] = video;
  if (v.width !== width || v.height !== 360)
    errors.push(v.width + 'x' + v.height + ' expected ' + width + 'x360');
  if (!fps30(v.r_frame_rate) || !fps30(v.avg_frame_rate))
    errors.push('fps=' + v.r_frame_rate + '/' + v.avg_frame_rate + ' expected 30');
  if (v.codec_name !== 'h264' || v.pix_fmt !== 'yuv420p' || v.color_space !== 'bt709')
    errors.push([v.codec_name, v.pix_fmt, v.color_space].join(' ') + ' expected h264 yuv420p bt709');
  // A valid container can still contain a truncated or corrupt bitstream.
  const log = run('ffmpeg', ['-nostdin', '-xerror', '-err_detect', 'explode', '-threads', '2',
    ...input, '-map', '0:v:0', '-vsync', '0', '-progress', 'pipe:1', '-f', 'null', '-']);
  const frames = Number([...(log ?? '').matchAll(/^frame=(\d+)/gm)].at(-1)?.[1]);
  if (!frames || frames !== Number(v.nb_frames)) errors.push('decode failed or incomplete frame count');
  return errors;
}

export function scanVideos(root, inspect = inspectVideo) {
  const issues = [];
  const folder = join(root, directory);
  const files = new Set(existsSync(folder) ? readdirSync(folder) : []);
  const required = requiredVideos(readFileSync(join(root, policy), 'utf8'));
  for (const [name, width] of required) {
    const path = directory + '/' + name;
    if (!files.has(name)) issues.push({ kind: 'video-missing', path, detail: 'required guide video' });
    else for (const detail of inspect(join(root, path), width))
      issues.push({ kind: 'video-format', path, detail });
  }
  return { issues, count: required.size };
}

if (resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const args = process.argv.slice(2);
  if (args.length && (args.length !== 2 || args[0] !== '--base'))
    throw Error('Usage: node tools/check-resources-video.mjs [--base <base checkout>]');
  const current = scanVideos('.');
  const { warnings, errors } = compare(current.issues, args.length ? scanVideos(args[1]).issues : []);
  for (const [level, list] of [['warning', warnings], ['error', errors]])
    for (const issue of list) console.log(level + ' [' + issue.kind + '] ' + issue.path + ' ' + issue.detail);
  console.log('Guide videos: ' + current.count + ' required, ' + warnings.length + ' existing, ' + errors.length + ' errors');
  if (errors.length) process.exitCode = 1;
}
