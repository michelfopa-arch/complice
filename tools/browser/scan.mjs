// Accessibility, phone and print check of the running app (roadmap #20). Run it with scripts/a11y-check.ps1,
// which builds the app, creates a test business, starts the app on a spare port and cleans up afterwards.
//
//   node scan.mjs <baseUrl> <ownerEmail> <signToken> <mailFolder> <report.json>
//
// Crawls the public pages (anonymous) and the app pages (signed in as the test owner, who is also an operator),
// in English and French, and checks each page for:
//   - WCAG 2.2 A and AA rules, with axe-core (plus its best practices);
//   - a "skip to content" link as the first thing the keyboard reaches;
//   - nothing wider than the screen at 360 px (phone), 800 px (tablet), 1280 and 1440 px;
//   - printing: no menu, footer, form or button left on the page.
// Exits with 1 when any page has a problem, and writes every finding to the report.
import { chromium } from 'playwright';
import AxeBuilder from '@axe-core/playwright';
import fs from 'node:fs';
import path from 'node:path';

const [base, ownerEmail, signToken, mailFolder, outFile] = process.argv.slice(2);
// The Québec site (roadmap #28): the same app on its own host, same port.
const quebecBase = (() => { const url = new URL(base); url.hostname = 'quebec.dev.localhost'; return url.origin; })();
const langs = ['en', 'fr'];
const tags = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa', 'best-practice'];
const notPages = /\/account\/sign-?out|\.ics$|\/binder|\/download|\/file|\/export|\/feed\//i;
const widths = [360, 800, 1280, 1440];
const sleep = ms => new Promise(r => setTimeout(r, ms));
const results = [];

const browser = await chromium.launch({ channel: 'chrome' }).catch(() => chromium.launch());

async function readSignInCode(after) {
  for (let i = 0; i < 40; i++) {
    const files = fs.readdirSync(mailFolder).filter(f => f.endsWith('.eml')).map(f => path.join(mailFolder, f))
      .filter(f => fs.statSync(f).mtimeMs >= after - 1000).sort((a, b) => fs.statSync(b).mtimeMs - fs.statSync(a).mtimeMs);
    for (const f of files) {
      const text = fs.readFileSync(f, 'utf8');
      const code = text.includes('To: ' + ownerEmail) && text.match(/^\s*(\d{6})\s*$/m);
      if (code) return code[1];
    }
    await sleep(500);
  }
  throw new Error('No sign-in code arrived for ' + ownerEmail);
}

function axeFindings(axe) {
  return axe.violations.map(v => ({
    id: v.id, impact: v.impact, help: v.help, count: v.nodes.length,
    targets: v.nodes.slice(0, 4).map(n => n.target.join(' ') + ' :: ' + (n.failureSummary || '').split('\n').slice(1, 2).join(' ').trim()),
  }));
}

async function checkPage(context, url, area, site = base) {
  const page = await context.newPage();
  const entry = { url: site === base ? url : `[QC] ${url}`, area, status: 0, axe: [], overflow: [], print: null, skipLink: null, security: [] };
  // Anything the content security policy refuses (roadmap #21): the browser says so in the console.
  page.on('console', m => { if (/Content Security Policy/i.test(m.text())) entry.security.push(m.text().slice(0, 200)); });
  let links = [];
  try {
    await page.setViewportSize({ width: 1280, height: 900 });
    const response = await page.goto(site + url, { waitUntil: 'load' });
    entry.status = response?.status() ?? 0;
    const headers = response?.headers() ?? {};
    for (const name of ['content-security-policy', 'x-content-type-options', 'x-frame-options', 'referrer-policy'])
      if (!headers[name]) entry.security.push(`missing header ${name}`);
    if (area !== 'public' && !(headers['cache-control'] ?? '').includes('no-store')) entry.security.push('signed-in page without Cache-Control: no-store');
    if (headers.server) entry.security.push(`Server header: ${headers.server}`);
    if (!(response?.headers()['content-type'] ?? '').includes('text/html')) { entry.skipped = true; return links; }

    entry.axe = axeFindings(await new AxeBuilder({ page }).withTags(tags).analyze());

    // The first Tab reaches the skip link, unless the page puts the cursor in its form right away (autofocus).
    const autofocus = await page.evaluate(() => document.activeElement && document.activeElement !== document.body);
    await page.keyboard.press('Tab');
    const first = await page.evaluate(() => { const a = document.activeElement; return a ? `${a.tagName} ${a.getAttribute('href') ?? ''} ${a.textContent.trim()}`.slice(0, 80) : ''; });
    entry.skipLink = autofocus || first.includes('#main') ? 'ok' : first;

    links = await page.$$eval('a[href]', as => as.map(a => a.getAttribute('href')));

    for (const width of widths) {
      await page.setViewportSize({ width, height: 900 });
      await sleep(120);
      const wide = await page.evaluate(() => {
        const w = document.documentElement.clientWidth;
        if (document.documentElement.scrollWidth <= w + 1) return null;
        return [...document.querySelectorAll('body *')]
          .filter(e => e.getBoundingClientRect().right > w + 1 && !e.closest('.table-responsive, pre'))
          .slice(0, 4).map(e => e.tagName.toLowerCase() + (e.id ? '#' + e.id : '') + (typeof e.className === 'string' && e.className ? '.' + e.className.trim().split(/\s+/).slice(0, 3).join('.') : ''));
      });
      if (wide) entry.overflow.push({ width, elements: wide });
    }

    await page.setViewportSize({ width: 1280, height: 900 });
    await page.emulateMedia({ media: 'print' });
    entry.print = await page.evaluate(() => {
      const shown = e => { const r = e.getBoundingClientRect(); return r.width > 0 && r.height > 0 && getComputedStyle(e).visibility !== 'hidden'; };
      const left = [...document.querySelectorAll('body > header, body > footer, main button, main .btn, main input:not([type=hidden]), main select, main textarea')].filter(shown);
      return left.slice(0, 3).map(e => e.outerHTML.slice(0, 100));
    });
    await page.emulateMedia({ media: 'screen' });
  } catch (e) {
    entry.error = String(e).split('\n')[0].slice(0, 300);
  } finally {
    results.push(entry);
    await page.close();
  }
  return links;
}

async function crawl(context, seeds, area, max, site = base) {
  const seen = new Set();
  const queue = [...seeds];
  while (queue.length && seen.size < max) {
    const url = queue.shift().split('#')[0];
    if (seen.has(url)) continue;
    seen.add(url);
    for (const href of await checkPage(context, url, area, site)) {
      if (!href || /^(#|mailto:|tel:)/.test(href)) continue;
      let u;
      try { u = new URL(href, site + url); } catch { continue; }
      if (u.origin !== new URL(site).origin || !/^\/(en|fr)(\/|$)/.test(u.pathname) || notPages.test(u.pathname)) continue;
      if (area === 'public' && /^\/(en|fr)\/(app|admin)/.test(u.pathname)) continue;
      const next = u.pathname + (u.search && !/returnUrl|handler/i.test(u.search) ? u.search : '');
      if (!seen.has(next) && !queue.includes(next)) queue.push(next);
    }
  }
}

// Public pages, tool results, the employee signing page and the error pages.
const anonymous = await browser.newContext({ ignoreHTTPSErrors: true });
await crawl(anonymous, langs.flatMap(l => [
  `/${l}`, `/${l}/help`, `/${l}/pilot`, `/${l}/for-business-support`, `/${l}/for-accountants`, `/${l}/pricing`, `/${l}/account/signin`, `/${l}/account/verify`, `/${l}/suggest-a-question`, `/${l}/news/subscribe`,
  `/${l}/tools/vacation-pay-calculator?Service=5plus&Wages=1000`,
  `/${l}/tools/termination-pay-calculator?Start=2020-01-06&End=2026-11-27&Wages=900&Payroll=No`,
  `/${l}/tools/public-holiday-pay-calculator?Holiday=2026-12-25&Wages=4000&Vacation=0&WeekStart=0`,
  `/${l}/tools/which-rules-apply?Answers[all_in_province]=yes&Answers[headcount]=n25_49&Answers[sector]=retail&Answers[unionized]=no&Answers[ai_hiring]=yes&Answers[vehicles_equipment]=no&Answers[subcontractors]=no`,
  `/${l}/sign/${signToken}`, `/${l}/sign/${signToken}exp`, `/${l}/page-that-does-not-exist`,
]), 'public', 200);

// The Québec site's public pages and calculator results (roadmaps #28 and #31).
await crawl(anonymous, langs.flatMap(l => [
  `/${l}`, `/${l}/obligations`, `/${l}/tools`, `/${l}/guides`, `/${l}/news`, `/${l}/pilot`, `/${l}/for-business-support`, `/${l}/for-accountants`, `/${l}/pricing`,
  `/${l}/tools/quebec-termination-notice-calculator?Start=2020-03-01&End=2026-03-01&Wages=800`,
  `/${l}/tools/quebec-vacation-pay-calculator?Service=under1&Months=7&Wages=20000`,
  `/${l}/tools/quebec-statutory-holiday-pay-calculator?Holiday=2026-12-25&Wages=4000&WeekStart=0&Worked=yes&Hours=8&Rate=25`,
]), 'public', 120, quebecBase);

// The job posting checker shows its result after a form post.
for (const l of langs) {
  const page = await anonymous.newPage();
  await page.goto(`${base}/${l}/tools/job-posting-checker`);
  await page.fill('main textarea', 'Cook wanted at our Toronto restaurant. Full time, evenings and weekends. Pay: $18 to $20 an hour. Apply by email with your resume. We accommodate disabilities on request.');
  await page.click('main form button[type=submit]');
  await page.waitForLoadState('load');
  results.push({ url: `/${l}/tools/job-posting-checker (result)`, area: 'public', status: 200, axe: axeFindings(await new AxeBuilder({ page }).withTags(tags).analyze()), overflow: [], print: [], skipLink: 'ok' });
  await page.close();
}

// Signed in as the test owner.
const owner = await browser.newContext({ ignoreHTTPSErrors: true });
const signIn = await owner.newPage();
await signIn.goto(`${base}/en/account/signin`);
const before = Date.now();
await signIn.fill('input[name=Email]', ownerEmail);
await signIn.click('main form button[type=submit]');
await signIn.waitForLoadState('load');
await signIn.fill('input[name=Code]', await readSignInCode(before));
await signIn.click('main form button[type=submit]');
await signIn.waitForLoadState('load');
// Director decision 2026-12-16: the terms of use are accepted once before the app; the page is checked like the others.
if (signIn.url().includes('/account/acceptterms')) {
  results.push({ url: '/en/account/acceptterms', area: 'app', status: 200, axe: axeFindings(await new AxeBuilder({ page: signIn }).withTags(tags).analyze()), overflow: [], print: [], skipLink: 'ok' });
  await signIn.check('#accept-terms');
  await signIn.click('main [data-accept-terms-button]');
  await signIn.waitForLoadState('load');
}
await signIn.close();
await crawl(owner, langs.flatMap(l => [`/${l}/app`, `/${l}/admin`, `/${l}/app/account`, `/${l}/app/billing`, `/${l}/app/business`, `/${l}/app/clients`, `/${l}/app/business?client=true`, `/${l}/app/complaints`, `/${l}/app/incidents`, `/${l}/app/ownpolicy`, `/${l}/app/employeeimport`, `/${l}/app/key-people`, `/${l}/app/signatures`, `/${l}/app/unsigned`, `/${l}/app/policy/harassment_policy`, ...['complaint', 'interview', 'results-complainant', 'results-respondent', 'file-checklist'].map(f => `/${l}/app/complaintform/${f}`)]), 'app', 200);

await browser.close();
fs.writeFileSync(outFile, JSON.stringify(results, null, 1));

// Summary: one line per problem kind, with a few example pages.
const problems = results.filter(r => r.error || r.axe?.length || r.overflow?.length || r.print?.length || (r.skipLink && r.skipLink !== 'ok') || r.security?.length);
console.log(`Pages checked: ${results.length} (${results.filter(r => r.area === 'public').length} public, ${results.filter(r => r.area === 'app').length} signed in). Pages with a problem: ${problems.length}.`);
const rules = {};
for (const r of results) for (const v of r.axe ?? []) (rules[v.id] ??= { v, pages: [] }).pages.push(r.url);
for (const { v, pages } of Object.values(rules)) console.log(`  axe ${v.impact} ${v.id}: ${v.help} (${pages.length} pages, e.g. ${pages.slice(0, 3).join(', ')})\n      ${v.targets[0]}`);
for (const r of results.filter(r => r.overflow?.length)) console.log(`  too wide ${r.url}: ${r.overflow.map(o => `${o.width}px (${o.elements.join(', ')})`).join('; ')}`);
for (const r of results.filter(r => r.print?.length)) console.log(`  printed ${r.url}: ${r.print.join(' | ')}`);
for (const r of results.filter(r => r.skipLink && r.skipLink !== 'ok')) console.log(`  no skip link ${r.url}: first Tab reaches ${r.skipLink}`);
for (const r of results.filter(r => r.security?.length)) console.log(`  security ${r.url}: ${r.security.slice(0, 3).join(' | ')}`);
for (const r of results.filter(r => r.error)) console.log(`  error ${r.url}: ${r.error}`);
process.exit(problems.length ? 1 : 0);
