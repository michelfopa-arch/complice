// Makes one video from one script. Usually run by make-video.ps1, which starts a test copy of the app first.
//
//   node make.mjs <docs/marketing/videos/<id>.<lang>.md> --out <folder> [--base <Québec site URL>] [--mail <mail folder>]
//                 [--scenes 1,2,12] [--no-app]
//
// Output in <folder>: <id>.<lang>.mp4 (1920 x 1080, H.264 + AAC), <id>.<lang>.srt, thumbnail.png (1280 x 720),
// narration.wav, timings.json (start of each scene, for the chapters) and work/ (frames, slides, segments: can go).
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { pathToFileURL } from 'node:url';
import { chromium } from 'playwright';
import { readScript, sentences, displayText } from './script.mjs';
import { speak, trimSilence, writeWav, sampleRate } from './speech.mjs';
import { slideHtml, thumbnailHtml, renderHtml } from './slides.mjs';
import { Recorder, Actor, pointerScript } from './recorder.mjs';

const FPS = 30;
const args = process.argv.slice(2);
const option = (name, fallback = null) => { const i = args.indexOf(`--${name}`); return i >= 0 ? args[i + 1] : fallback; };
const scriptFile = args[0];
const out = path.resolve(option('out'));
const base = option('base');
const mail = option('mail');
const only = option('scenes')?.split(',').map(Number);
const noApp = args.includes('--no-app');

const script = readScript(scriptFile);
const scenes = script.scenes.filter(s => !only || only.includes(s.number));
const work = path.join(out, 'work');
fs.mkdirSync(work, { recursive: true });
const ffmpeg = (...a) => execFileSync('ffmpeg', ['-hide_banner', '-loglevel', 'error', '-y', ...a], { stdio: ['ignore', 'inherit', 'inherit'] });
const log = s => console.log(`[${script.id}.${script.lang}] ${s}`);

// --- 1. Narration: one request per sentence, then the scene's audio with short pauses ---
const lead = 0.45, gap = 0.38, tail = 0.75;
const silence = sec => new Int16Array(Math.round(sec * sampleRate));
let clock = 0;
const cues = [];
const sceneAudio = [];
for (const scene of scenes) {
  const parts = [silence(lead)];
  let t = lead;
  scene.sentences = [];
  for (const [i, sentence] of sentences(scene.narration).entries()) {
    const samples = trimSilence(await speak(sentence, script.lang, path.join(out, '..', '..', '.speech-cache')));
    const length = samples.length / sampleRate;
    scene.sentences.push({ text: sentence, start: t, end: t + length });
    cues.push({ start: clock + t, end: clock + t + length, text: displayText(sentence) });
    parts.push(samples);
    t += length;
    parts.push(silence(i === sentences(scene.narration).length - 1 ? tail : gap));
    t += i === sentences(scene.narration).length - 1 ? tail : gap;
  }
  const minimum = scene.kind === 'slide' && scene.slide.end ? 11 : 0;   // YouTube end screens need room
  const frames = Math.ceil(Math.max(t, minimum) * FPS);
  scene.duration = frames / FPS;
  scene.frames = frames;
  scene.start = clock;
  const audio = new Int16Array(Math.round(scene.duration * sampleRate));
  let offset = 0;
  for (const p of parts) { audio.set(p.subarray(0, Math.max(0, audio.length - offset)), offset); offset += p.length; }
  sceneAudio.push(audio);
  clock += scene.duration;
  log(`scene ${scene.number}: ${scene.duration.toFixed(1)} s (script estimate ${scene.estimate} s)`);
}
const fullAudio = new Int16Array(sceneAudio.reduce((n, a) => n + a.length, 0));
{ let o = 0; for (const a of sceneAudio) { fullAudio.set(a, o); o += a.length; } }
writeWav(path.join(out, 'narration.wav'), fullAudio);

// --- 2. Visuals ---
const browser = await chromium.launch({ channel: 'chrome' }).catch(() => chromium.launch());
const segments = [];

// Slides: the lines after the title appear when the narration gets to them.
async function slideSegment(scene, file) {
  const s = scene.slide;
  const lines = s.lines.slice(1);
  const reveal = s.end || lines.length === 0 || (!s.footer && s.lines.length <= 2) ? [] : revealTimes(lines, scene.sentences);
  const steps = [];
  for (let k = reveal.length ? 0 : lines.length; k <= lines.length; k++) {
    const png = path.join(work, `slide-${scene.number}-${k}.png`);
    await renderHtml(browser, slideHtml(s, { lang: script.lang, revealed: k }), png);
    steps.push({ png, from: k === 0 || !reveal.length ? 0 : reveal[k - 1] });
  }
  const list = steps.map((st, i) => `file '${st.png.replace(/\\/g, '/')}'\nduration ${((steps[i + 1]?.from ?? scene.duration) - st.from).toFixed(3)}`).join('\n');
  const listFile = path.join(work, `slide-${scene.number}.txt`);
  fs.writeFileSync(listFile, `ffconcat version 1.0\n${list}\nfile '${steps.at(-1).png.replace(/\\/g, '/')}'\n`);
  encode(['-f', 'concat', '-safe', '0', '-i', listFile], scene, file);
}

// Time each line appears: at the start of the first sentence (after the title's) sharing the most words with it.
function revealTimes(lines, said) {
  const norm = s => s.toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/[^a-z0-9 ]/g, ' ').split(/\s+/).filter(w => w.length >= 4);
  const times = [];
  let from = 0;
  for (const [i, line] of lines.entries()) {
    const want = new Set(norm(line));
    let best = -1, bestScore = 0;
    for (let j = from; j < said.length; j++) {
      const score = norm(said[j].text).filter(w => want.has(w) || [...want].some(x => x.startsWith(w.slice(0, 5)))).length;
      if (score > bestScore) { best = j; bestScore = score; }
    }
    if (best < 0) best = Math.min(said.length - 1, from + Math.round((said.length - from) * i / lines.length));
    times.push(Math.max(said[best].start - 0.15, times.at(-1) ?? 0));
    from = best;
  }
  return times;
}

// Encodes one scene to exactly its number of frames, 1920 x 1080, with a short fade where the kind of picture changes.
function encode(input, scene, file, extraFilters = []) {
  const i = scenes.indexOf(scene);
  const fadeIn = i === 0 || scenes[i - 1].kind !== scene.kind || scene.kind === 'slide';
  const fadeOut = i === scenes.length - 1 || scenes[i + 1].kind !== scene.kind || scene.kind === 'slide';
  const filters = [...extraFilters, `fps=${FPS}`, 'scale=1920:1080:flags=lanczos', 'setsar=1', `tpad=stop_mode=clone:stop_duration=${scene.duration + 1}`];
  if (fadeIn) filters.push('fade=t=in:st=0:d=0.25');
  if (fadeOut) filters.push(`fade=t=out:st=${(scene.duration - 0.25).toFixed(3)}:d=0.25`);
  filters.push('format=yuv420p');
  ffmpeg(...input, '-vf', filters.join(','), '-frames:v', String(scene.frames), '-an',
    '-c:v', 'libx264', '-preset', 'medium', '-crf', '18', '-r', String(FPS), '-pix_fmt', 'yuv420p', '-profile:v', 'high', file);
  segments.push(file);
}

// App and phone scenes: filmed by the recipe, on a test business in the local app.
let recipe = null, state = null;
const filmed = scenes.filter(s => s.kind !== 'slide');
if (filmed.length && !noApp) {
  const recipeFile = path.join(path.dirname(new URL(import.meta.url).pathname.replace(/^\/(\w:)/, '$1')), 'recipes', `${script.id}.mjs`);
  recipe = (await import(pathToFileURL(recipeFile))).default;
  const newContext = (options = {}) => browser.newContext({ ignoreHTTPSErrors: true, baseURL: base, locale: script.lang === 'fr' ? 'fr-CA' : 'en-CA',
    viewport: { width: 1280, height: 720 }, deviceScaleFactor: 1.5, ...options }).then(async c => { c.setDefaultTimeout(20000); c.setDefaultNavigationTimeout(60000); await c.addInitScript(pointerScript); return c; });
  state = await recipe.setup({ browser, base, mail, lang: script.lang, newContext, log });
}

for (const scene of scenes) {
  const file = path.join(work, `seg-${String(scene.number).padStart(2, '0')}.mp4`);
  if (scene.kind === 'slide') { await slideSegment(scene, file); continue; }
  if (noApp) { // a grey card in place of the app, to check timing without the app
    const png = path.join(work, `placeholder-${scene.number}.png`);
    await renderHtml(browser, `<body style="margin:0;background:#ddd;font:60px Segoe UI;display:grid;place-items:center;height:100vh">${scene.kind} ${scene.number}</body>`, png);
    encode(['-loop', '1', '-framerate', String(FPS), '-i', png], scene, file);
    continue;
  }
  const spec = recipe.scenes[scene.number];
  if (!spec) throw new Error(`recipes/${script.id}.mjs has no scene ${scene.number}`);
  const page = state.pages[spec.on ?? 'owner'];
  if (spec.prepare) await spec.prepare(page, state);
  const phone = (spec.on ?? 'owner') === 'phone';
  const size = phone ? { width: 1080, height: 2340 } : { width: 1920, height: 1080 };
  const recorder = new Recorder(page);
  await recorder.start(path.join(work, `frames-${scene.number}`), size);
  const act = new Actor(page, scene.duration);
  await spec.run(act, state, scene);
  await act.hold();
  const { frames, started, stopped } = await recorder.stop();
  const t0 = frames[0].time;
  const lines = frames.map((f, i) => `file '${f.file.replace(/\\/g, '/')}'\nduration ${Math.max(0.001, (frames[i + 1]?.time ?? (t0 + stopped - started)) - f.time).toFixed(4)}`);
  const listFile = path.join(work, `frames-${scene.number}.txt`);
  fs.writeFileSync(listFile, `ffconcat version 1.0\n${lines.join('\n')}\nfile '${frames.at(-1).file.replace(/\\/g, '/')}'\n`);
  const length = stopped - started;
  const speed = length > scene.duration ? scene.duration / length : 1;
  if (speed < 0.8) log(`scene ${scene.number}: the filming took ${length.toFixed(1)} s for ${scene.duration.toFixed(1)} s of narration (played faster)`);
  const pre = speed < 1 ? [`setpts=${speed.toFixed(4)}*PTS`] : [];
  if (phone) {
    const bg = path.join(work, `phone-bg-${scene.number}.png`);
    await renderHtml(browser, phoneBackground(script.lang), bg);
    const filters = `[1:v]${pre.length ? pre[0] + ',' : ''}fps=${FPS},scale=-2:940:flags=lanczos[s];[0:v][s]overlay=(W-w)/2:70,` +
      `tpad=stop_mode=clone:stop_duration=${scene.duration + 1}`;
    const tmp = path.join(work, `phone-${scene.number}.mp4`);
    ffmpeg('-loop', '1', '-framerate', String(FPS), '-i', bg, '-f', 'concat', '-safe', '0', '-i', listFile,
      '-filter_complex', filters, '-frames:v', String(scene.frames), '-c:v', 'libx264', '-crf', '16', '-pix_fmt', 'yuv420p', tmp);
    encode(['-i', tmp], scene, file);
  }
  else encode(['-f', 'concat', '-safe', '0', '-i', listFile], scene, file, pre);
}

// The phone sits on the brand colour, in a dark frame.
function phoneBackground(lang) {
  return `<!doctype html><html><body style="margin:0;width:1920px;height:1080px;background:linear-gradient(150deg,#a4461f 0%,#843513 100%)">
    <div style="position:absolute;left:${960 - 434 / 2 - 18}px;top:52px;width:${434 + 36}px;height:976px;border-radius:56px;background:#1d2330;
      box-shadow:0 30px 70px rgba(0,0,0,.35)"></div></body></html>`;
}

// --- 3. Thumbnail ---
const thumbnail = path.join(out, 'thumbnail.png');
const shot = state?.thumbnailShot ?? null;
await renderHtml(browser, thumbnailHtml(script.thumbnail ?? script.title, { lang: script.lang, screenshot: shot }), thumbnail, { width: 1280, height: 720 });
if (recipe?.teardown) await recipe.teardown(state);
await browser.close();

// --- 4. The MP4 and its subtitles ---
const list = path.join(work, 'segments.txt');
fs.writeFileSync(list, segments.map(s => `file '${s.replace(/\\/g, '/')}'`).join('\n'));
const silent = path.join(work, 'video.mp4');
ffmpeg('-f', 'concat', '-safe', '0', '-i', list, '-c', 'copy', silent);
const mp4 = path.join(out, `${script.id}.${script.lang}.mp4`);
ffmpeg('-i', silent, '-i', path.join(out, 'narration.wav'), '-map', '0:v', '-map', '1:a', '-c:v', 'copy',
  '-c:a', 'aac', '-b:a', '192k', '-ar', '48000', '-ac', '2', '-shortest', '-movflags', '+faststart', mp4);
fs.writeFileSync(path.join(out, `${script.id}.${script.lang}.srt`), srt(cues), 'utf8');
fs.writeFileSync(path.join(out, 'timings.json'), JSON.stringify(scenes.map(s => ({ scene: s.number, start: +s.start.toFixed(2), duration: s.duration })), null, 2));
log(`done: ${mp4} (${clock.toFixed(1)} s)`);

// One cue a sentence; a long sentence is cut in two at a comma (or the middle), each part timed by its length.
function srt(items) {
  const split = [];
  for (const c of items) {
    if (c.text.length <= 84) { split.push(c); continue; }
    const mid = c.text.length / 2;
    let cut = -1;
    for (const m of c.text.matchAll(/[,;:]\s/g)) if (cut < 0 || Math.abs(m.index - mid) < Math.abs(cut - mid)) cut = m.index + 1;
    if (cut < 0 || Math.abs(cut - mid) > c.text.length * 0.3) cut = c.text.lastIndexOf(' ', mid);
    const a = c.text.slice(0, cut).trim(), b = c.text.slice(cut).trim();
    const at = c.start + (c.end - c.start) * a.length / (a.length + b.length);
    split.push({ start: c.start, end: at, text: a }, { start: at, end: c.end, text: b });
  }
  const stamp = t => { const ms = Math.round(t * 1000); const h = Math.floor(ms / 3600000), m = Math.floor(ms / 60000) % 60, s = Math.floor(ms / 1000) % 60;
    return `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')},${String(ms % 1000).padStart(3, '0')}`; };
  return split.map((c, i) => `${i + 1}\n${stamp(c.start)} --> ${stamp(c.end)}\n${wrap(c.text)}\n`).join('\n');
}

function wrap(text) {
  if (text.length <= 42) return text;
  const mid = text.length / 2;
  let cut = text.lastIndexOf(' ', mid);
  const after = text.indexOf(' ', mid);
  if (after > 0 && (cut < 0 || after - mid < mid - cut)) cut = after;
  return `${text.slice(0, cut)}\n${text.slice(cut + 1)}`;
}
