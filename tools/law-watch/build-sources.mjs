// Builds docs/law-watch/sources.json from what our content actually cites, plus the official "what's new" feeds.
//
//   node tools/law-watch/build-sources.mjs            update the list (keeps ids, extract settings and manual entries)
//   node tools/law-watch/build-sources.mjs --reset-extract   also reset every extract setting to the default for its site
//
// Read: guides (src/Complice.Core/Guides/Content), news (src/Complice.Core/News/Content), rules, sources and posters
// (src/Complice.Database/Seed/Obligations*.sql, Posters*.sql), templates (Templates*.sql: template -> obligation),
// template and rule changes (src/Complice.Database/LawChanges/*/change.json), web pages and calculators
// (src/Complice.Web, except the legal pages and the "get a person" referrals), docs/legal-review.md.
// An English and a French URL cited together are one source: the French page is watched in Québec, the English page
// in Ontario; the other is kept as urlAlt.

import { readFileSync, writeFileSync, readdirSync, existsSync, statSync } from 'node:fs';
import { join, relative, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const OUT = join(ROOT, 'docs', 'law-watch', 'sources.json');
const resetExtract = process.argv.includes('--reset-extract');
const rel = (p) => relative(ROOT, p).replaceAll('\\', '/');

// ---------- official sites ----------
const QC_HOSTS = /(^|\.)(gouv\.qc\.ca|quebec\.ca|revenuquebec\.ca|educaloi\.qc\.ca)$/i;
const ON_HOSTS = /(^|\.)(ontario\.ca|gov\.on\.ca|wsib\.ca)$/i;
const EXCLUDED_HOSTS = /^(clearances\.wsib\.ca|login\.|accounts\.)/i;

function hostOf(u) { try { return new URL(u).hostname.toLowerCase(); } catch { return ''; } }
// Home pages, contact pages and the e-Laws search page are cited as references to an organization, not for a rule:
// they change for reasons that have nothing to do with the law.
const NOT_CONTENT = /^\/?$|^\/(fr|en)\/?$|^\/laws\/?$|^\/lois\/?$|nous-joindre|contact-us|contactez-nous/i;
function isOfficial(u) {
  const h = hostOf(u);
  if (!h || EXCLUDED_HOSTS.test(h) || !(QC_HOSTS.test(h) || ON_HOSTS.test(h))) return false;
  return !NOT_CONTENT.test(new URL(u).pathname);
}
function provinceOfHost(u) {
  const h = hostOf(u);
  return QC_HOSTS.test(h) ? 'QC' : ON_HOSTS.test(h) ? 'ON' : null;
}
function normalize(u) {
  if (!u) return null;
  u = u.trim().replace(/[.,;:)\]]+$/, '');
  if (!/^https?:\/\//i.test(u)) u = 'https://' + u;
  try {
    const x = new URL(u);
    x.hash = '';
    if (x.protocol === 'http:') x.protocol = 'https:';
    return x.toString();
  } catch { return null; }
}

// ---------- citations ----------
const citations = []; // { urls: [..], province, title, ref: { type, id } }
function cite(urls, province, title, ref) {
  const list = urls.map(normalize).filter((u) => u && isOfficial(u));
  if (list.length) citations.push({ urls: [...new Set(list)], province, title, ref });
}
const URL_RE = /https?:\/\/[^\s"'`<>)\]]+/g;

function walk(dir, filter, out = []) {
  for (const name of readdirSync(dir)) {
    const p = join(dir, name);
    if (statSync(p).isDirectory()) { if (!/^(bin|obj|node_modules|lib)$/.test(name)) walk(p, filter, out); }
    else if (filter(p)) out.push(p);
  }
  return out;
}

// Guides and news: sources[] are { en, fr, url, urlFr }.
for (const [folder, type] of [['src/Complice.Core/Guides/Content', 'guide'], ['src/Complice.Core/News/Content', 'news']]) {
  for (const f of walk(join(ROOT, folder), (p) => p.endsWith('.json'))) {
    const raw = readFileSync(f, 'utf8');
    const j = JSON.parse(raw);
    const seen = new Set();
    for (const s of j.sources || []) {
      cite([s.url, s.urlFr].filter(Boolean), j.jurisdiction, s.en || s.fr, { type, id: j.slug });
      seen.add(s.url); seen.add(s.urlFr);
    }
    for (const u of raw.match(URL_RE) || []) if (!seen.has(u)) cite([u], j.jurisdiction, null, { type, id: j.slug });
  }
}

// SQL seed files: resolve DECLARE @Var NVARCHAR(..) = N'...' and "@Var + N'suffix'".
function sqlVars(text) {
  const vars = {};
  for (const m of text.matchAll(/@(\w+)\s+NVARCHAR\(\d+\)\s*=\s*N'([^']*)'/g)) vars[m[1]] = m[2];
  return vars;
}
function resolveLine(line, vars) {
  return line
    .replace(/@(\w+)\s*\+\s*N'([^']*)'/g, (m, v, s) => (v in vars ? `N'${vars[v]}${s}'` : m))
    .replace(/@(\w+)/g, (m, v) => (v in vars ? `N'${vars[v]}'` : m));
}
const sqlStrings = (line) => [...line.matchAll(/N?'((?:[^']|'')*)'/g)].map((m) => m[1].replace(/''/g, "'"));

const templatesByObligation = {}; // "QC/code" -> [template codes]
for (const [prov, file] of [['QC', 'TemplatesQuebec.sql'], ['ON', 'TemplatesOntario.sql']]) {
  const text = readFileSync(join(ROOT, 'src/Complice.Database/Seed', file), 'utf8');
  for (const m of text.matchAll(/^\s*\('([a-z0-9_]+)',\s*'([a-z0-9_]+)',\s*\d+,/gm)) {
    (templatesByObligation[`${prov}/${m[2]}`] ||= []).push(m[1]);
  }
}

for (const [prov, file] of [['QC', 'ObligationsQuebec.sql'], ['ON', 'ObligationsOntario.sql']]) {
  const text = readFileSync(join(ROOT, 'src/Complice.Database/Seed', file), 'utf8');
  const vars = sqlVars(text);
  const start = text.search(/DECLARE @\w*Source TABLE/);
  for (const line of text.slice(start).split('\n')) {
    const m = line.match(/^\s*\('([a-z0-9_]+)',\s*\d+,/);
    if (!m) continue;
    const strs = sqlStrings(resolveLine(line, vars));
    // strs: code, titleEn, titleFr, urlEn, urlFr (NULLs are not strings)
    const urls = strs.filter((s) => /^https?:\/\//.test(s));
    cite(urls, prov, strs[1], { type: 'obligation', id: `${prov}/${m[1]}` });
  }
}

for (const [prov, file] of [['QC', 'PostersQuebec.sql'], ['ON', 'PostersOntario.sql']]) {
  const text = readFileSync(join(ROOT, 'src/Complice.Database/Seed', file), 'utf8');
  const vars = sqlVars(text);
  let current = null;
  for (const raw of text.split('\n')) {
    const line = resolveLine(raw, vars);
    const m = line.match(/^\s*\('([a-z0-9_]+)',\s*'([a-z0-9_]+)',/);
    if (m) current = { poster: m[1], obligation: m[2], title: null };
    if (!current) continue;
    if (!current.title) { const t = sqlStrings(line).find((s) => / /.test(s)); if (t && !m) current.title = t; }
    const urls = (line.match(URL_RE) || []).map((u) => u.replace(/'$/, ''));
    if (urls.length && !/^\s*DECLARE/.test(raw)) {
      cite(urls, prov, current.title, { type: 'poster', id: `${prov}/${current.poster}` });
      cite(urls, prov, current.title, { type: 'obligation', id: `${prov}/${current.obligation}` });
    }
  }
}

const lawChangesDir = join(ROOT, 'src/Complice.Database/LawChanges');
for (const f of walk(lawChangesDir, (p) => p.endsWith('change.json'))) {
  const j = JSON.parse(readFileSync(f, 'utf8'));
  const code = j.template || j.rule || j.obligation;
  for (const u of JSON.stringify(j.sources || []).match(URL_RE) || [])
    cite([u], j.jurisdiction, null, { type: j.kind === 'template' ? 'template' : 'obligation', id: `${j.jurisdiction}/${code}` });
}

// Web pages and calculators. ("en", "fr") tuples in C# are one source.
for (const f of walk(join(ROOT, 'src/Complice.Web'), (p) => /\.(cs|cshtml)$/.test(p) && !/[\\/]Pages[\\/]Legal[\\/]|_GetAPerson/.test(p))) {
  const text = readFileSync(f, 'utf8');
  const id = rel(f);
  const paired = new Set();
  for (const m of text.matchAll(/\(\s*"(https?:\/\/[^"]+)"\s*,\s*"(https?:\/\/[^"]+)"\s*\)/g)) {
    cite([m[1], m[2]], null, null, { type: 'page', id });
    paired.add(m[1]); paired.add(m[2]);
  }
  for (const u of text.match(URL_RE) || []) if (!paired.has(u)) cite([u], null, null, { type: 'page', id });
}

// docs/legal-review.md: the lawyer's future list (URLs with or without https://).
{
  const text = readFileSync(join(ROOT, 'docs/legal-review.md'), 'utf8');
  const re = /(?:https?:\/\/)?(?:www\.)?(?:[a-z0-9-]+\.)*(?:gouv\.qc\.ca|quebec\.ca|revenuquebec\.ca|ontario\.ca|gov\.on\.ca|wsib\.ca)\/[^\s"'`<>)\]]*/gi;
  for (const m of text.match(re) || []) {
    let u = m.replace(/[.,;:`]+$/, '');
    if (!/^https?:/.test(u)) u = 'https://' + (/^www\./.test(u) || /^[a-z0-9-]+\.[a-z0-9-]+\.(gouv|gov)\./.test(u) ? u : 'www.' + u);
    cite([u], null, null, { type: 'legalReview', id: 'docs/legal-review.md' });
  }
}

// ---------- group EN/FR pairs (union-find) ----------
const parent = new Map();
const find = (u) => { while (parent.get(u) !== u) { parent.set(u, parent.get(parent.get(u))); u = parent.get(u); } return u; };
const union = (a, b) => { parent.set(find(a), find(b)); };
for (const c of citations) for (const u of c.urls) if (!parent.has(u)) parent.set(u, u);
for (const c of citations) for (let i = 1; i < c.urls.length; i++) union(c.urls[0], c.urls[i]);
const groups = new Map();
for (const c of citations) {
  const g = find(c.urls[0]);
  if (!groups.has(g)) groups.set(g, { urls: new Set(), citations: [] });
  const grp = groups.get(g);
  c.urls.forEach((u) => grp.urls.add(u));
  grp.citations.push(c);
}

const isFrench = (u) => /\/fr(\/|$)|\/fr\/lois\//.test(new URL(u).pathname) || /[?&]lang=fr/.test(u);

function kindOf(u) {
  const x = new URL(u);
  if (/legisquebec/.test(x.hostname)) return /\/(rc|cr)\//.test(x.pathname) ? 'regulation' : 'law';
  if (/ontario\.ca$/.test(x.hostname)) {
    if (/^\/(laws\/statute|fr\/lois\/loi)\//.test(x.pathname)) return 'law';
    if (/^\/(laws\/regulation|fr\/lois\/reglement)\//.test(x.pathname)) return 'regulation';
  }
  return 'guidance';
}

// How the meaningful text is taken from each site, so menus, banners and "last updated" stamps do not count.
export function defaultExtract(u) {
  const x = new URL(u);
  const h = x.hostname;
  if (/\.pdf$/i.test(x.pathname)) return { type: 'hash' };
  const elaws = x.pathname.match(/^\/(?:laws\/(statute|regulation)|fr\/lois\/(loi|reglement))\/([a-z0-9]+)$/i);
  if (/ontario\.ca$/.test(h) && elaws) {
    const type = elaws[1] || (elaws[2] === 'loi' ? 'statute' : 'regulation');
    return { type: 'elaws-versions', alias: `${type}/${elaws[3]}` };
  }
  if (/legisquebec/.test(h)) return { type: 'html', select: ['#mainContent', 'main', 'body'], drop: ['nav', 'header', 'footer', 'form'] };
  if (/cnesst\.gouv\.qc\.ca$/.test(h)) return { type: 'html', select: ['main', 'body'], drop: ['nav', 'header', 'footer', 'aside', 'form', '.breadcrumb', '.region-header'] };
  if (/ontario\.ca$/.test(h)) return { type: 'html', select: ['main', '#main-content', 'body'], drop: ['nav', 'header', 'footer', 'aside', 'form', '.ontario-page__date'] };
  if (/wsib\.ca$/.test(h)) return { type: 'html', select: ['main', 'body'], drop: ['nav', 'header', 'footer', 'aside', 'form'] };
  return { type: 'html', select: ['main', 'article', 'body'], drop: ['nav', 'header', 'footer', 'aside', 'form'] };
}

function slug(s) {
  return s.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase().replace(/%20/g, '-').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
}
function makeId(province, u) {
  const x = new URL(u);
  const host = x.hostname.replace(/^www\./, '').replace(/\.(gouv\.qc\.ca|gov\.on\.ca|qc\.ca|ca)$/, '').replace(/\./g, '-');
  const segs = x.pathname.split('/').filter(Boolean).filter((s) => !/^(fr|en|document|page|laws|lois)$/.test(s));
  const tail = segs.slice(-2).join('-') || 'home';
  return `${province.toLowerCase()}-${slug(host)}-${slug(tail)}`.slice(0, 80).replace(/-$/, '');
}

const existing = existsSync(OUT) ? JSON.parse(readFileSync(OUT, 'utf8')) : { sources: [] };
const byUrl = new Map(existing.sources.map((s) => [s.url, s]));
const usedIds = new Set(existing.sources.filter((s) => s.kind === 'feed' || s.manual).map((s) => s.id));

const cited = [];
for (const grp of groups.values()) {
  const urls = [...grp.urls].sort();
  const province = provinceOfHost(urls[0]) || grp.citations.find((c) => c.province)?.province;
  if (!province) continue;
  const primary = urls.find((u) => (province === 'QC' ? isFrench(u) : !isFrench(u))) || urls[0];
  const alt = urls.filter((u) => u !== primary);
  const prev = byUrl.get(primary) || alt.map((u) => byUrl.get(u)).find(Boolean);
  let id = prev?.id || makeId(province, primary);
  if (!prev) { let n = 2; const base = id; while (usedIds.has(id)) id = `${base}-${n++}`; }
  usedIds.add(id);
  const dependsOn = {};
  for (const c of grp.citations) {
    const key = { guide: 'guides', news: 'news', obligation: 'obligations', template: 'templates', poster: 'posters', page: 'pages', legalReview: 'legalReview' }[c.ref.type];
    (dependsOn[key] ||= new Set()).add(c.ref.id);
    if (c.ref.type === 'obligation') for (const t of templatesByObligation[c.ref.id] || []) (dependsOn.templates ||= new Set()).add(`${c.ref.id.split('/')[0]}/${t}`);
  }
  const title = grp.citations.map((c) => c.title).find(Boolean) || prev?.title || null;
  const entry = {
    id,
    province,
    kind: kindOf(primary),
    title,
    url: primary,
    ...(alt.length ? { urlAlt: alt.length === 1 ? alt[0] : alt } : {}),
    dependsOn: Object.fromEntries(Object.entries(dependsOn).sort().map(([k, v]) => [k, [...v].sort()])),
    extract: !resetExtract && prev?.extract ? prev.extract : defaultExtract(primary),
  };
  cited.push(entry);
}
cited.sort((a, b) => a.province.localeCompare(b.province) || a.kind.localeCompare(b.kind) || a.id.localeCompare(b.id));

// ---------- feeds: the official "what's new" pages, checked by fetching (December 2026) ----------
const QC_MATCH = ['normes du travail', 'santé et (la |de la )?sécurité du travail', 'accidents du travail', 'maladies professionnelles',
  'équité salariale', 'langue française', 'francisation', 'renseignements personnels', 'salaire minimum', 'harcèlement',
  'CNESST', 'premiers secours', 'premiers soins', 'jours fériés', 'congés?', 'vacances', 'main-d.œuvre', 'employeurs?',
  'personnes? salariées?', 'travailleu(r|se)s?', 'prévention', 'régime de santé', 'relations du travail'];
const ON_MATCH = ['Employment Standards', 'Occupational Health and Safety', 'Workplace Safety and Insurance', 'WSIB',
  'Pay Equity', 'Accessibility for Ontarians', 'Human Rights Code', 'Working for Workers', 'minimum wage', 'workplace',
  'employers?', 'employees?', 'workers?', 'harassment', 'public holidays?', 'first aid', 'labour', 'job postings?'];
const FEEDS = [
  { id: 'qc-feed-cnesst-communiques', province: 'QC', title: 'CNESST: news releases (salle de presse, communiqués)',
    url: 'https://www.cnesst.gouv.qc.ca/fr/salle-presse/communiques',
    extract: { type: 'html-links', select: ['main', 'body'], hrefPattern: '/fr/salle-presse/communiques/[^/?#]+$', match: QC_MATCH, relevantByDefault: true } },
  { id: 'qc-feed-gazette-officielle-partie-2', province: 'QC', title: 'Gazette officielle du Québec, Partie 2: Lois et règlements (latest issues)',
    url: 'https://www.publicationsduquebec.gouv.qc.ca/gazette-officielle/partie-2-lois-et-reglements/',
    extract: { type: 'gazette-qc', issues: 3, match: QC_MATCH } },
  { id: 'qc-feed-legisquebec-mises-a-jour', province: 'QC', title: 'LégisQuébec: consolidated laws and regulations (home page, update date)',
    url: 'https://www.legisquebec.gouv.qc.ca/fr',
    extract: { type: 'html', select: ['#mainContent', 'main', 'body'], drop: ['nav', 'header', 'footer', 'form'] } },
  { id: 'on-feed-elaws-recent-regulations', province: 'ON', title: 'Ontario e-Laws: most recently amended regulations',
    url: 'https://www.ontario.ca/laws?type=regulation',
    extract: { type: 'elaws-recent', result: 'regulation', pageSize: 50, match: ON_MATCH } },
  { id: 'on-feed-elaws-recent-statutes', province: 'ON', title: 'Ontario e-Laws: most recently amended statutes',
    url: 'https://www.ontario.ca/laws?type=statute',
    extract: { type: 'elaws-recent', result: 'statute', pageSize: 50, match: ON_MATCH } },
  { id: 'on-feed-regulatory-registry', province: 'ON', title: 'Ontario Regulatory Registry: news (new and updated proposals, approved regulations)',
    url: 'https://www.regulatoryregistry.gov.on.ca/api/api/rss?type=news&lang=en',
    extract: { type: 'rss', match: ON_MATCH } },
  { id: 'on-feed-ministry-of-labour-news', province: 'ON', title: 'Ontario Ministry of Labour, Immigration, Training and Skills Development: news',
    url: 'https://news.ontario.ca/mlitsd/en/rss/news.rss',
    extract: { type: 'rss', match: ON_MATCH, relevantByDefault: true } },
  { id: 'on-feed-wsib-newsroom', province: 'ON', title: 'WSIB: newsroom (news releases)',
    url: 'https://www.wsib.ca/en/newsroom',
    extract: { type: 'html-links', select: ['main', 'body'], hrefPattern: '/en/news-release/[^/?#]+$', match: ON_MATCH, relevantByDefault: true } },
].map((f) => ({ ...f, kind: 'feed', dependsOn: { all: ['every guide, rule and template of the province'] } }));

const manual = existing.sources.filter((s) => s.manual);
const feeds = FEEDS.map((f) => {
  const prev = existing.sources.find((s) => s.id === f.id);
  return prev && !resetExtract ? { ...f, extract: prev.extract } : f;
});
const sources = [...feeds, ...manual, ...cited.filter((c) => !manual.some((m) => m.url === c.url))];

const count = (pred) => sources.filter(pred).length;
const doc = {
  $comment: 'Built by tools/law-watch/build-sources.mjs from what our content cites, plus the official feeds. Rebuild after adding a citation; entries with "manual": true are kept as written. See docs/law-watch/README.md.',
  built: new Date().toISOString().slice(0, 10),
  userAgent: 'Complice law watch (+https://complicequebec.ca)',
  sources,
};
writeFileSync(OUT, JSON.stringify(doc, null, 2) + '\n');
console.log(`${sources.length} sources: QC ${count((s) => s.province === 'QC')}, ON ${count((s) => s.province === 'ON')}; ` +
  ['law', 'regulation', 'guidance', 'feed'].map((k) => `${k} ${count((s) => s.kind === k)}`).join(', '));
