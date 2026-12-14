// Weekly law watch (roadmap #79). Deterministic: no AI, no secrets. A person reviews every change.
//
//   node tools/law-watch/law-watch.mjs                 fetch every source, update snapshots, write the report
//   node tools/law-watch/law-watch.mjs --only id1,id2  only these sources (snapshots of the others are untouched)
//   node tools/law-watch/law-watch.mjs --no-save       write the report only, keep the snapshots and state as they are
//
// For each source in docs/law-watch/sources.json: fetch politely (one request at a time, a pause between requests to
// the same site, a 30 s timeout, one retry), keep only the meaningful text (extract settings), compare with
// docs/law-watch/snapshots/<id>.txt, then write docs/law-watch/report-latest.md and docs/law-watch/state.json.
// The exit code is always 0: a failed source is reported, never fatal. On GitHub Actions the outputs needs_review,
// changed, relevant_items, new_failures and title are written to $GITHUB_OUTPUT.

import { readFileSync, writeFileSync, existsSync, mkdirSync, appendFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createHash } from 'node:crypto';
import http from 'node:http';
import https from 'node:https';
import zlib from 'node:zlib';
import { selectFirst, removeElements, stripNoise, htmlToText, links, findElements, decodeEntities } from './lib/html.mjs';
import { diffLines } from './lib/diff.mjs';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const DIR = join(ROOT, 'docs', 'law-watch');
const SNAP = join(DIR, 'snapshots');
const STATE = join(DIR, 'state.json');
const REPORT = join(DIR, 'report-latest.md');

const args = process.argv.slice(2);
const only = (() => { const i = args.indexOf('--only'); return i >= 0 ? new Set(args[i + 1].split(',')) : null; })();
const save = !args.includes('--no-save');

const config = JSON.parse(readFileSync(join(DIR, 'sources.json'), 'utf8'));
const USER_AGENT = config.userAgent || 'Complice law watch (+https://complicequebec.ca)';
const TIMEOUT_MS = 30_000;
const SAME_HOST_PAUSE_MS = 1500;
const MAX_FEED_SNAPSHOT_ITEMS = 300;
const today = new Date().toISOString().slice(0, 10);

// Lines that change without the rule changing ("last updated" stamps, visit counters, cookie banners).
const DEFAULT_IGNORE = [
  /^(date de (la )?(dernière )?mise à jour|dernière mise à jour|mise à jour|mis à jour|last updated|date modified|updated|modifié|published|publié|date de publication)(\s*:|\s+(le\s+|on\s+)?\d)/i,
  /^(skip this page navigation|on this page|sur cette page|aidez-nous à améliorer notre site web|help us improve our website)$/i,
  /^(cette page vous a-t-elle été utile|was this page helpful|did you find what you were looking for)/i,
  /^(nous utilisons des (témoins|cookies)|ce site (web )?utilise des (témoins|cookies)|we use cookies|this (web)?site uses cookies)/i,
];

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

// A plain GET with node:https (redirects followed, gzip/deflate/br decoded). Node's fetch() is not used: it adds
// browser fetch-metadata headers (sec-fetch-mode: cors) that some government firewalls refuse, while the same honest
// request through node:https or curl is accepted (Revenu Québec, December 2026).
function httpGet(url, headers, redirects = 5) {
  return new Promise((resolve, reject) => {
    const u = new URL(url);
    const lib = u.protocol === 'http:' ? http : https;
    const req = lib.get(u, { headers: { ...headers, 'Accept-Encoding': 'gzip, deflate, br' } }, (res) => {
      const status = res.statusCode || 0;
      if (status >= 300 && status < 400 && res.headers.location && redirects > 0) {
        res.resume();
        resolve(httpGet(new URL(res.headers.location, url).toString(), headers, redirects - 1));
        return;
      }
      const enc = (res.headers['content-encoding'] || '').toLowerCase();
      const stream = enc === 'gzip' ? res.pipe(zlib.createGunzip()) : enc === 'deflate' ? res.pipe(zlib.createInflate())
        : enc === 'br' ? res.pipe(zlib.createBrotliDecompress()) : res;
      const chunks = [];
      stream.on('data', (c) => chunks.push(c));
      stream.on('end', () => resolve({ ok: status >= 200 && status < 300, status, buf: Buffer.concat(chunks), contentType: res.headers['content-type'] || '', finalUrl: url }));
      stream.on('error', reject);
    });
    req.setTimeout(TIMEOUT_MS, () => req.destroy(Object.assign(new Error(`timeout after ${TIMEOUT_MS / 1000} s`), { code: undefined })));
    req.on('error', reject);
  });
}
const lastHit = new Map();

async function politeFetch(url, { accept, lang }) {
  const host = new URL(url).hostname;
  const wait = (lastHit.get(host) || 0) + SAME_HOST_PAUSE_MS - Date.now();
  if (wait > 0) await sleep(wait);
  const headers = {
    'User-Agent': USER_AGENT,
    Accept: accept || 'text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8',
    'Accept-Language': lang === 'fr' ? 'fr-CA,fr;q=0.9,en-CA;q=0.8,en;q=0.7' : 'en-CA,en;q=0.9,fr-CA;q=0.8,fr;q=0.7',
  };
  let lastError;
  for (let attempt = 1; attempt <= 2; attempt++) {
    try {
      lastHit.set(host, Date.now());
      const res = await httpGet(url, headers);
      const buf = res.buf;
      lastHit.set(host, Date.now());
      if (res.ok) return { status: res.status, buf, contentType: res.contentType, finalUrl: res.finalUrl };
      lastError = { status: res.status, message: `HTTP ${res.status}` };
      if (res.status !== 429 && res.status < 500) break; // 403/404: retrying will not help
    } catch (e) {
      lastError = { status: 0, message: e.code || e.message };
    }
    if (attempt === 1) await sleep(5000);
  }
  const err = new Error(lastError.message);
  err.status = lastError.status;
  throw err;
}

function decode(buf, contentType) {
  let charset = (contentType.match(/charset=([\w-]+)/i) || [])[1];
  if (!charset) {
    const head = buf.subarray(0, 2048).toString('latin1');
    charset = (head.match(/<meta[^>]+charset=["']?([\w-]+)/i) || head.match(/encoding=["']([\w-]+)/i) || [])[1];
  }
  try { return new TextDecoder((charset || 'utf-8').toLowerCase()).decode(buf); } catch { return buf.toString('utf8'); }
}

const langOf = (s) => (s.province === 'QC' && !/\/en\//.test(s.url) ? 'fr' : 'en');

function cleanLines(text, ignore = []) {
  const res = [...DEFAULT_IGNORE, ...ignore.map((p) => new RegExp(p, 'i'))];
  return text.split('\n').filter((l) => !res.some((r) => r.test(l))).join('\n');
}

function relevant(text, ex) {
  if (!ex.match?.length) return true;
  return ex.match.some((p) => new RegExp(`(^|[^\\p{L}])${p}([^\\p{L}]|$)`, 'iu').test(text));
}

// ---------- extractors: page sources return { text }, feeds return { items: [{ key, title, date }] } ----------
const extractors = {
  async html(s, ex) {
    const r = await politeFetch(s.url, { lang: langOf(s) });
    let html = stripNoise(decode(r.buf, r.contentType));
    const region = selectFirst(html, ex.select || ['main', 'body']) || { selector: '(whole page)', html };
    const text = htmlToText(removeElements(region.html, ex.drop || []));
    return { text: cleanLines(text, ex.ignore), note: `region ${region.selector}`, finalUrl: r.finalUrl };
  },

  async hash(s) {
    const r = await politeFetch(s.url, { accept: '*/*', lang: langOf(s) });
    const sha = createHash('sha256').update(r.buf).digest('hex');
    return { text: `sha256 ${sha}\nbytes ${r.buf.length}\ncontent-type ${r.contentType.split(';')[0]}` };
  },

  // Ontario e-Laws: the list of consolidated versions of one statute or regulation (the site's own API, as its pages use).
  async 'elaws-versions'(s, ex) {
    const api = `https://www.ontario.ca/laws/api/v2/legislation/en/act-versions/${ex.alias}`;
    const r = await politeFetch(api, { accept: 'application/json', lang: 'en' });
    const j = JSON.parse(r.buf.toString('utf8'));
    const hits = j?.aggregations?.all?.versions?.hits?.hits?.hits;
    if (!Array.isArray(hits) || !hits.length) throw Object.assign(new Error('no versions in the e-Laws answer'), { status: r.status });
    const d = (x) => (x ? x.slice(0, 10) : '');
    const lines = hits.map((h) => h._source).map((v) =>
      `${v.alias?.en || ''} | ${v.state?.en || ''} | from ${d(v.dateFrom?.en)}${v.dateTo ? ' to ' + d(v.dateTo.en) : ''} | ${v.title?.en || ''}`);
    return { text: lines.join('\n') };
  },

  async 'elaws-recent'(s, ex) {
    const q = new URLSearchParams({ text: '', selection: 'current', result: ex.result, page: '1', pageSize: String(ex.pageSize || 50), sort: 'Newest' });
    const r = await politeFetch(`https://www.ontario.ca/laws/api/v2/legislation/en/browse-search?${q}`, { accept: 'application/json', lang: 'en' });
    const j = JSON.parse(r.buf.toString('utf8'));
    const hits = j?.hits?.hits;
    if (!Array.isArray(hits)) throw Object.assign(new Error('no results in the e-Laws answer'), { status: r.status });
    return {
      items: hits.map((h) => h._source).map((v) => {
        const date = (v.dateFrom?.en || '').slice(0, 10);
        const title = `${v.volume?.en ? v.volume.en + ': ' : ''}${v.title?.en || ''} (${v.act?.en || ''})`.replace(/\s+/g, ' ');
        return { key: `https://www.ontario.ca/laws/${v.alias?.en}#${date}`, title, date };
      }),
    };
  },

  async rss(s) {
    const r = await politeFetch(s.url, { accept: 'application/rss+xml,application/atom+xml,application/xml;q=0.9,*/*;q=0.8', lang: langOf(s) });
    const xml = decode(r.buf, r.contentType);
    const field = (block, name) => {
      const m = block.match(new RegExp(`<${name}\\b[^>]*>([\\s\\S]*?)</${name}>`, 'i'));
      if (!m) { const l = block.match(new RegExp(`<${name}\\b[^>]*href=["']([^"']+)`, 'i')); return l ? l[1] : ''; }
      return decodeEntities(m[1].replace(/^\s*<!\[CDATA\[|\]\]>\s*$/g, '')).replace(/<[^>]+>/g, '').trim();
    };
    const blocks = [...xml.matchAll(/<(item|entry)\b[\s\S]*?<\/\1>/gi)].map((m) => m[0]);
    if (!blocks.length && !/<(rss|feed)\b/i.test(xml)) throw Object.assign(new Error('not an RSS or Atom feed'), { status: r.status });
    return {
      items: blocks.map((b) => {
        const link = field(b, 'link') || field(b, 'guid') || field(b, 'id');
        const raw = field(b, 'pubDate') || field(b, 'updated') || field(b, 'published') || field(b, 'dc:date');
        const t = Date.parse(raw);
        return { key: link, title: field(b, 'title').replace(/\s+/g, ' '), date: Number.isFinite(t) ? new Date(t).toISOString().slice(0, 10) : '' };
      }).filter((i) => i.key),
    };
  },

  async 'html-links'(s, ex) {
    const r = await politeFetch(s.url, { lang: langOf(s) });
    const html = stripNoise(decode(r.buf, r.contentType));
    const region = selectFirst(html, ex.select || ['main', 'body']) || { html };
    const re = new RegExp(ex.hrefPattern);
    const seen = new Map();
    for (const l of links(region.html, r.finalUrl || s.url)) {
      const path = new URL(l.href).pathname;
      if (!re.test(path)) continue;
      const title = l.text || decodeURIComponent(path.split('/').filter(Boolean).pop()).replace(/-/g, ' ');
      if (!seen.has(l.href) || (l.text && !seen.get(l.href).text)) seen.set(l.href, { key: l.href, title, date: '', text: l.text });
    }
    if (!seen.size) throw Object.assign(new Error(`no links matching ${ex.hrefPattern} (the page layout may have changed)`), { status: r.status });
    return { items: [...seen.values()].map(({ key, title, date }) => ({ key, title, date })) };
  },

  // Gazette officielle du Québec, Partie 2: the latest issues' tables of contents (title, number, section, PDF link).
  async 'gazette-qc'(s, ex) {
    const r = await politeFetch(s.url, { lang: 'fr' });
    const html = decode(r.buf, r.contentType);
    const issueLinks = [...new Set([...html.matchAll(/href="([^"]*gazetteId%5D=[^"]+)"/g)].map((m) => decodeEntities(m[1])))].slice(0, ex.issues || 3);
    if (!issueLinks.length) throw Object.assign(new Error('no issue links on the Partie 2 page (layout changed?)'), { status: r.status });
    const items = [];
    for (const href of issueLinks) {
      const url = new URL(href, s.url).toString();
      const ir = await politeFetch(url, { lang: 'fr' });
      const ih = decode(ir.buf, ir.contentType);
      for (const el of findElements(ih, 'div.rubriqueElement')) {
        const block = ih.slice(el.innerStart, el.innerEnd);
        const get = (cls) => { const m = block.match(new RegExp(`class="${cls}"[^>]*>([\\s\\S]*?)</div>`)); return m ? htmlToText(m[1]).replace(/\n/g, ' ') : ''; };
        const pdf = (block.match(/href="([^"]+\.pdf)"/) || [])[1];
        const details = get('details');
        const dm = details.match(/(\d{2})-(\d{2})-(\d{4})/);
        const title = `${get('rubrique')}: ${get('noDecret') ? get('noDecret') + ' ' : ''}${get('titre')}`;
        items.push({ key: pdf ? new URL(pdf, url).toString() : `${url}#${title}`, title, date: dm ? `${dm[3]}-${dm[2]}-${dm[1]}` : '' });
      }
    }
    if (!items.length) throw Object.assign(new Error('no items in the latest issues (layout changed?)'), { status: 200 });
    return { items };
  },
};

// ---------- feed snapshots: "date | title | key" lines ----------
function readFeedSnapshot(text) {
  return text.split('\n').filter(Boolean).map((l) => {
    const parts = l.split(' | ');
    return { date: parts[0], title: parts.slice(1, -1).join(' | '), key: parts[parts.length - 1] };
  });
}
const feedLine = (i) => `${i.date || '----------'} | ${i.title.replace(/\n/g, ' ')} | ${i.key}`;

// ---------- run ----------
mkdirSync(SNAP, { recursive: true });
const state = existsSync(STATE) ? JSON.parse(readFileSync(STATE, 'utf8')) : { sources: {} };
const results = [];
const sources = config.sources.filter((s) => !only || only.has(s.id));
console.error(`Law watch ${today}: ${sources.length} sources`);

for (const s of sources) {
  const ex = s.extract || { type: 'html' };
  const snapPath = join(SNAP, `${s.id}.txt`);
  const before = existsSync(snapPath) ? readFileSync(snapPath, 'utf8').replace(/\r\n/g, '\n') : null;
  const prev = state.sources[s.id] || {};
  const res = { source: s, prev };
  try {
    const fn = extractors[ex.type];
    if (!fn) throw Object.assign(new Error(`unknown extract type ${ex.type}`), { status: 0 });
    const out = await fn(s, ex);
    res.ok = true;
    if (out.items) {
      const old = before ? readFeedSnapshot(before) : [];
      const oldKeys = new Set(old.map((i) => i.key));
      const fresh = out.items.filter((i) => !oldKeys.has(i.key));
      res.feed = true;
      res.baseline = before === null;
      res.newItems = res.baseline ? [] : fresh.map((i) => ({ ...i, relevant: ex.relevantByDefault || relevant(i.title, ex) }));
      const merged = [...out.items, ...old.filter((i) => !out.items.some((n) => n.key === i.key))]
        .sort((a, b) => (b.date || '').localeCompare(a.date || '')).slice(0, MAX_FEED_SNAPSHOT_ITEMS);
      res.after = merged.map(feedLine).join('\n') + '\n';
      res.changed = res.newItems.length > 0;
      res.itemCount = out.items.length;
    } else {
      const text = out.text.trim() + '\n';
      if (text.trim().length < 40) throw Object.assign(new Error(`almost no text extracted (${text.trim().length} characters): blocked or layout changed`), { status: 200 });
      res.after = text;
      res.baseline = before === null;
      res.changed = !res.baseline && before !== text;
      if (res.changed) res.diff = diffLines(before, text);
      res.note = out.note;
      const bare = (x) => (x || '').replace(/\/$/, '');
      if (out.finalUrl && bare(out.finalUrl) !== bare(s.url)) res.movedTo = out.finalUrl;
    }
    console.error(`  ok   ${s.id}${res.baseline ? ' (baseline)' : res.changed ? ' CHANGED' : ''}`);
  } catch (e) {
    res.ok = false;
    res.status = e.status ?? 0;
    res.error = e.message;
    res.newFailure = prev.ok !== false || prev.error !== e.message;
    console.error(`  FAIL ${s.id}: ${e.message}`);
  }
  results.push(res);
  if (save) {
    if (res.ok && (res.baseline || res.changed || res.feed)) writeFileSync(snapPath, res.after);
    state.sources[s.id] = res.ok
      ? { ok: true, lastOk: today, lastChanged: res.changed || res.baseline ? today : prev.lastChanged || null }
      : { ok: false, status: res.status, error: res.error, failingSince: prev.ok === false ? prev.failingSince || today : today, lastOk: prev.lastOk || null, lastChanged: prev.lastChanged || null };
  }
}

// ---------- report ----------
const okList = results.filter((r) => r.ok);
const failed = results.filter((r) => !r.ok);
const changedPages = okList.filter((r) => r.changed && !r.feed);
const feedNews = okList.filter((r) => r.feed && r.newItems?.length);
const relevantItems = feedNews.flatMap((r) => r.newItems.filter((i) => i.relevant));
const baselines = okList.filter((r) => r.baseline);
const newFailures = failed.filter((r) => r.newFailure);
const unchanged = okList.filter((r) => !r.changed && !r.baseline).length;
const needsReview = changedPages.length > 0 || relevantItems.length > 0 || newFailures.length > 0;

function affects(s) {
  const d = s.dependsOn || {};
  const label = { guides: 'Guides', obligations: 'Rules (obligations)', templates: 'Templates', posters: 'Posters', news: 'News', pages: 'Pages and calculators', legalReview: 'Legal review list', all: 'All' };
  return Object.entries(d).map(([k, v]) => `${label[k] || k}: ${v.map((x) => '`' + x + '`').join(', ')}`).join('; ');
}

const md = [];
const title = `Law watch ${today}: ${changedPages.length} change${changedPages.length === 1 ? '' : 's'}` +
  (relevantItems.length ? `, ${relevantItems.length} new item${relevantItems.length === 1 ? '' : 's'} to check` : '') +
  (newFailures.length ? `, ${newFailures.length} new failure${newFailures.length === 1 ? '' : 's'}` : '');
md.push(`# ${title}`, '');
md.push('Deterministic comparison of the official sources with last week\'s snapshot. Nothing here changes our content by itself: the Director triages, then the guide, rule or template is updated and a new version is published (docs/law-watch/README.md).', '');
const count = (list, p) => list.filter((r) => r.source.province === p).length;
md.push('| | Québec | Ontario | Total |', '|---|---|---|---|');
md.push(`| Sources checked | ${count(results, 'QC')} | ${count(results, 'ON')} | ${results.length} |`);
md.push(`| Fetched OK | ${count(okList, 'QC')} | ${count(okList, 'ON')} | ${okList.length} |`);
md.push(`| Changed (pages, laws, regulations) | ${count(changedPages, 'QC')} | ${count(changedPages, 'ON')} | ${changedPages.length} |`);
const relevantIn = (p) => feedNews.filter((r) => r.source.province === p).reduce((n, r) => n + r.newItems.filter((i) => i.relevant).length, 0);
md.push(`| New feed items that may concern us | ${relevantIn('QC')} | ${relevantIn('ON')} | ${relevantItems.length} |`);
md.push(`| First snapshot (baseline) | ${count(baselines, 'QC')} | ${count(baselines, 'ON')} | ${baselines.length} |`);
md.push(`| Unchanged | | | ${unchanged} |`);
md.push(`| Failed | ${count(failed, 'QC')} | ${count(failed, 'ON')} | ${failed.length} (${newFailures.length} new) |`, '');

md.push('## Changed sources', '');
if (!changedPages.length) md.push('None.', '');
for (const r of changedPages) {
  const s = r.source;
  md.push(`### ${s.id}`, '');
  md.push(`- ${s.title ? s.title + ': ' : ''}<${s.url}> (${s.province}, ${s.kind})`);
  md.push(`- Affects: ${affects(s) || 'nothing recorded'}`);
  md.push(`- ${r.diff.added} line${r.diff.added === 1 ? '' : 's'} added, ${r.diff.removed} removed`, '');
  md.push('```diff', r.diff.excerpt, '```', '');
}

md.push('## New items in the official feeds', '');
if (!feedNews.length) md.push('None.', '');
for (const r of feedNews) {
  const rel = r.newItems.filter((i) => i.relevant), other = r.newItems.filter((i) => !i.relevant);
  md.push(`### ${r.source.title || r.source.id}`, '', `<${r.source.url}>`, '');
  for (const i of rel) md.push(`- ${i.date ? i.date + ': ' : ''}${i.title} <${i.key.replace(/#\d{4}-\d{2}-\d{2}$/, '')}>`);
  if (!rel.length) md.push('- Nothing that matches our subjects.');
  if (other.length) {
    md.push('', `<details><summary>${other.length} other new item${other.length === 1 ? '' : 's'} (no match with our subjects)</summary>`, '');
    for (const i of other) md.push(`- ${i.date ? i.date + ': ' : ''}${i.title}`);
    md.push('', '</details>');
  }
  md.push('');
}

md.push('## Failed sources', '');
if (!failed.length) md.push('None.', '');
else {
  md.push('| Source | URL | Status | Error | Failing since |', '|---|---|---|---|---|');
  for (const r of failed) {
    const since = r.prev.ok === false ? r.prev.failingSince || '' : today;
    md.push(`| ${r.source.id}${r.newFailure ? ' (new)' : ''} | <${r.source.url}> | ${r.status || '-'} | ${r.error.replace(/\|/g, '/')} | ${since} |`);
  }
  md.push('', 'A failed source is not checked this week: look at it by hand (docs/law-watch/README.md, "When a source fails").', '');
}

const moved = okList.filter((r) => r.movedTo);
if (moved.length) {
  md.push('## Moved pages (redirected)', '', 'The page still answers, at a new address: update the link in our content, then rebuild the list (build-sources.mjs).', '');
  for (const r of moved) md.push(`- ${r.source.id}: <${r.source.url}> now <${r.movedTo}>`);
  md.push('');
}

if (baselines.length) {
  md.push('## First snapshot taken', '', baselines.map((r) => '`' + r.source.id + '`').join(', '), '');
}
md.push(`Unchanged: ${unchanged} source${unchanged === 1 ? '' : 's'}.`, '');

const report = md.join('\n');
writeFileSync(REPORT, report);
if (save) {
  state.lastRun = today;
  state.sources = Object.fromEntries(Object.entries(state.sources).filter(([id]) => config.sources.some((s) => s.id === id)).sort());
  writeFileSync(STATE, JSON.stringify(state, null, 2) + '\n');
}

console.error(`\n${title}\nfetched ${okList.length}/${results.length}, failed ${failed.length} (${newFailures.length} new), baseline ${baselines.length}, unchanged ${unchanged}`);
if (process.env.GITHUB_OUTPUT) {
  appendFileSync(process.env.GITHUB_OUTPUT, [
    `needs_review=${needsReview}`, `changed=${changedPages.length}`, `relevant_items=${relevantItems.length}`,
    `new_failures=${newFailures.length}`, `title=${title}`, '',
  ].join('\n'));
}
process.exitCode = 0;
