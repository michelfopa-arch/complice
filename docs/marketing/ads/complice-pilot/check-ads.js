// Checks the Google Ads Editor CSVs in this folder (Complice pilot, January 2027, Québec French search):
// headlines <= 30 characters, descriptions <= 90, display paths <= 15, 15 headlines and 4 descriptions per ad,
// 10-15 keywords per ad group, every final URL exactly the pilot page with ?src=gads-jan, no compliance promise or
// legal-advice wording, no punctuation that needs a French non-breaking space, no gendered words for staff.
// Run: node docs/marketing/ads/complice-pilot/check-ads.js
'use strict';
const fs = require('fs');
const path = require('path');

function parseCsv(text) {
  text = text.replace(/^\uFEFF/, '');
  const rows = []; let row = []; let cell = ''; let inQ = false;
  for (let i = 0; i < text.length; i++) {
    const c = text[i];
    if (inQ) {
      if (c === '"' && text[i + 1] === '"') { cell += '"'; i++; }
      else if (c === '"') inQ = false;
      else cell += c;
    } else if (c === '"') inQ = true;
    else if (c === ',') { row.push(cell); cell = ''; }
    else if (c === '\n') { row.push(cell.replace(/\r$/, '')); rows.push(row); row = []; cell = ''; }
    else cell += c;
  }
  if (cell || row.length) { row.push(cell); rows.push(row); }
  const [head, ...body] = rows;
  return body.filter(r => r.some(x => x)).map(r => Object.fromEntries(head.map((h, i) => [h, r[i] || ''])));
}

const dir = __dirname;
const URL = 'https://complicequebec.ca/fr/pilot?src=gads-jan';
// Promise of compliance, fear of fines, or advice. "pas un avis juridique" is allowed: it is the disclaimer.
const banned = [
  /conform/i, /garanti/i, /\bamendes?\b/i, /p[ée]nalit[ée]s?/i, /sanctions?/i, /[ée]vite[zr]?\b/i,
  /prot[ée]gez/i, /en r[èe]gle/i, /100\s*%/, /certifi[ée]/i, /approuv[ée]/i, /\bl[ée]gal/i, /obligatoire/i,
  /avocat/i, /sans risque/i, /compliant/i,
];
// Words for staff that are not gender-neutral (use "personnel", "personnes").
const gendered = /\b(employ[ée]s|travailleurs|salari[ée]s|dirigeants|patrons?)\b/i;
// Characters that take a non-breaking space in French, or that Google limits: avoided in the ads.
const punct = /[:;?!%«»]/;
const errors = [];
let nH = 0, nD = 0, nK = 0, nN = 0;

function text(where, s, max) {
  const n = [...s].length;
  if (n > max) errors.push(`${where} ${n} chars (max ${max}): ${s}`);
  for (const b of banned) if (b.test(s) && !/pas un avis juridique/i.test(s)) errors.push(`${where} forbidden wording ${b}: ${s}`);
  if (gendered.test(s)) errors.push(`${where} gendered word: ${s}`);
  if (punct.test(s)) errors.push(`${where} punctuation to avoid (: ; ? ! % « »): ${s}`);
  if (/  |^\s|\s$/.test(s)) errors.push(`${where} extra space: "${s}"`);
}

const ads = parseCsv(fs.readFileSync(path.join(dir, 'ads.csv'), 'utf8'));
const groups = new Set();
for (const a of ads) {
  const g = a['Ad group']; groups.add(g);
  const seen = new Set();
  for (let i = 1; i <= 15; i++) {
    const h = a['Headline ' + i];
    if (!h) { errors.push(`${g} H${i} missing`); continue; }
    nH++; text(`${g} H${i}`, h, 30);
    if (seen.has(h)) errors.push(`${g} H${i} duplicate: ${h}`); seen.add(h);
  }
  for (let i = 1; i <= 4; i++) {
    const d = a['Description ' + i];
    if (!d) { errors.push(`${g} D${i} missing`); continue; }
    nD++; text(`${g} D${i}`, d, 90);
  }
  for (const p of ['Path 1', 'Path 2']) {
    const v = a[p];
    if (!v) errors.push(`${g} ${p} missing`);
    else if ([...v].length > 15 || /[\s\/]/.test(v)) errors.push(`${g} ${p} bad display path: ${v}`);
  }
  if (a['Final URL'] !== URL) errors.push(`${g} final URL is not ${URL}: ${a['Final URL']}`);
}
if (groups.size < 3 || groups.size > 4) errors.push(`${groups.size} ad groups (want 3 or 4)`);

const kws = parseCsv(fs.readFileSync(path.join(dir, 'keywords.csv'), 'utf8'));
const per = {};
for (const k of kws) {
  nK++;
  if (!groups.has(k['Ad group'])) errors.push(`keyword "${k.Keyword}" in unknown ad group ${k['Ad group']}`);
  if (!['Phrase', 'Exact'].includes(k['Match type'])) errors.push(`keyword "${k.Keyword}" match type ${k['Match type']}`);
  per[k['Ad group']] = (per[k['Ad group']] || 0) + 1;
}
for (const g of groups) { const n = per[g] || 0; if (n < 10 || n > 15) errors.push(`${g}: ${n} keywords (want 10-15)`); }

const negs = parseCsv(fs.readFileSync(path.join(dir, 'negatives.csv'), 'utf8'));
const negWords = negs.map(n => n.Keyword.toLowerCase());
for (const n of negs) {
  nN++;
  if (n['Ad group'] || n['Match type'] !== 'Campaign negative phrase') errors.push(`negative "${n.Keyword}" must be a campaign negative phrase`);
}
// A negative must not block one of our own keywords (phrase negative = all its words in that order).
for (const k of kws) {
  const kw = ' ' + k.Keyword.toLowerCase() + ' ';
  for (const n of negWords) if (kw.includes(' ' + n + ' ')) errors.push(`negative "${n}" blocks keyword "${k.Keyword}"`);
}
const campaigns = new Set([...ads, ...kws, ...negs].map(r => r.Campaign));
if (campaigns.size !== 1) errors.push(`expected one campaign, found ${[...campaigns].join(', ')}`);

if (errors.length) { console.log('FAIL\n' + errors.join('\n')); process.exit(1); }
console.log(`OK: ${groups.size} ad groups, ${nH} headlines <= 30 chars, ${nD} descriptions <= 90 chars, display paths <= 15, ` +
  `${nK} keywords (10-15 per ad group), ${nN} campaign negatives (none blocks a keyword), every final URL is ${URL}, ` +
  `no forbidden wording.`);
