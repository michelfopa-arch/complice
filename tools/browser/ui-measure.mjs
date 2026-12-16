// Quality loop measure (not part of the checks; docs/qa/quality-loop.md): a new owner on a 390 px phone, from the home
// page to a first policy signed by one employee. Prints screens, clicks, fields, choices, words and phone screens per page.
//   node ui-measure.mjs <base> <mailFolder> <ON|QC> <en|fr> <shotsDir> <suffix>
// Run it on your own database only: its "ui-measure-…" users and businesses are not deleted by the check scripts.
import { chromium } from 'playwright';
import fs from 'node:fs';
import path from 'node:path';

const [base, mailFolder, province, lang, shots, suffix] = process.argv.slice(2);
const site = province === 'QC' ? (() => { const u = new URL(base); u.hostname = 'quebec.dev.localhost'; return u.origin; })() : base;
const email = `ui-measure-${province.toLowerCase()}-${lang}-${suffix}@example.com`;
const empEmail = `ui-measure-emp-${province.toLowerCase()}-${lang}-${suffix}@example.com`;
const sleep = ms => new Promise(r => setTimeout(r, ms));
fs.mkdirSync(shots, { recursive: true });
const browser = await chromium.launch({ channel: 'chrome' }).catch(() => chromium.launch());
const phone = { ignoreHTTPSErrors: true, baseURL: site, viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true, locale: lang === 'fr' ? 'fr-CA' : 'en-CA' };
const stats = { owner: { screens: 0, clicks: 0, fields: 0, choices: 0, words: 0, phoneScreens: 0, pages: [] }, employee: { screens: 0, clicks: 0, fields: 0, choices: 0, words: 0, phoneScreens: 0, pages: [] } };
let who = 'owner';
let n = 0;
async function record(page, label) {
  await page.waitForLoadState('load');
  const s = stats[who];
  s.screens++;
  const words = await page.evaluate(() => (document.querySelector('main')?.innerText ?? document.body.innerText).split(/\s+/).filter(Boolean).length);
  // The policy's own text (read once, not part of the path's instructions): the time estimate leaves it out.
  const policyWords = await page.evaluate(() => [...document.querySelectorAll('main .policy-document')].map(d => d.innerText).join(' ').split(/\s+/).filter(Boolean).length);
  const height = await page.evaluate(() => document.documentElement.scrollHeight);
  const wide = await page.evaluate(() => document.documentElement.scrollWidth);
  s.words += words;
  s.phoneScreens += height / 844;
  s.policyWords = (s.policyWords ?? 0) + policyWords;
  s.pages.push({ label, path: new URL(page.url()).pathname, words, policyWords, phoneScreens: +(height / 844).toFixed(1), overflow: wide > 390 });
  await page.screenshot({ path: path.join(shots, `${String(++n).padStart(2, '0')}-${who}-${label}.png`), fullPage: true });
}
async function click(page, selector, label) {
  stats[who].clicks++;
  await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.locator(selector).first().click()]);
  await record(page, label);
}
async function fill(page, selector, value) { stats[who].fields++; await page.locator(selector).first().fill(value); }
async function choose(page, locator) { stats[who].choices++; await locator.check(); }
async function mail(to, after, pattern) {
  for (let i = 0; i < 80; i++) {
    const files = fs.readdirSync(mailFolder).filter(f => f.endsWith('.eml')).map(f => path.join(mailFolder, f))
      .filter(f => fs.statSync(f).mtimeMs >= after - 1000).sort((a, b) => fs.statSync(b).mtimeMs - fs.statSync(a).mtimeMs);
    for (const f of files) {
      const text = fs.readFileSync(f, 'utf8');
      if (new RegExp(`^To: ${to.replace(/[.+]/g, '\\$&')}\\s*$`, 'mi').test(text) && pattern.test(text)) return text;
    }
    await sleep(500);
  }
  throw new Error(`no email to ${to}`);
}

const t0 = Date.now();
const owner = await browser.newContext(phone);
const page = await owner.newPage();
await page.goto(`/${lang}`, { waitUntil: 'load' });
await record(page, 'home');
// Home: the trial link
await click(page, 'main a[href*="trial=true"]', 'signin');
let before = Date.now();
await fill(page, 'input[name=Email]', email);
await click(page, 'main form button[type=submit]', 'verify');
const code = (await mail(email, before, /^\s*\d{6}\s*$/m)).match(/^\s*(\d{6})\s*$/m)[1];
await fill(page, 'input[name=Code]', code);
await click(page, 'main form button[type=submit]', 'after-code');
if (page.url().includes('acceptterms')) {
  await choose(page, page.locator('#accept-terms'));
  await click(page, 'main [data-accept-terms-button]', 'after-terms');
}
// Set-up questions
await fill(page, 'input[name=LegalName]', `UI measure ${suffix} ${province} ${lang}`);
for (const field of await page.locator('main form input:not([type=radio]):not([type=hidden]):not([type=checkbox]):not([name=LegalName])').all())
  if (await field.isVisible() && !(await field.inputValue()) && await field.getAttribute('required') !== null) await fill(page, `#${await field.getAttribute('id')}`, '1');
const names = [...new Set(await page.$$eval('main form input[type=radio]', i => i.map(x => x.name)))];
for (const name of names) {
  if (await page.locator(`input[name="${name}"]:checked`).count()) continue;
  const no = page.locator(`input[name="${name}"][value="${name.includes('all_in_province') ? 'yes' : 'no'}"]`);
  await choose(page, (await no.count()) ? no : page.locator(`input[name="${name}"]`).nth(1).or(page.locator(`input[name="${name}"]`).first()).first());
}
await click(page, 'main form button[type=submit]', 'dashboard');
// Round 3: set-up opens the "Start here" policy's form; before, the dashboard and its checklist first.
if (new URL(page.url()).pathname.includes('/app/policy/')) stats[who].pages.at(-1).label = 'policy-form';
// Checklist: adopt (round 2: the checklist opens the "Start here" policy's form; before, the policies list first)
else await click(page, '#checklist a.checklist-go[href*="/app/policies"]', 'policies');
if (!new URL(page.url()).pathname.includes('/app/policy/') && !new URL(page.url()).pathname.includes('/app/policydocument/')) {
  const start = page.locator('main .list-group-item:has([data-start-here]) a.btn').first();
  stats[who].clicks++;
  await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), start.click()]);
  await record(page, 'policy-form');
} else if (stats[who].pages.at(-1).label !== 'policy-form') stats[who].pages.at(-1).label = 'policy-form';
for (const box of await page.locator('#policy-form input:not([type]), #policy-form input[type=text], #policy-form input[type=email], #policy-form input[type=tel], #policy-form textarea').all()) {
  if (!(await box.isVisible()) || await box.inputValue()) continue;
  if (await box.getAttribute('required') === null) continue;
  stats[who].fields++;
  await box.fill(lang === 'fr' ? 'Alex Martin' : 'Alex Martin');
}
await click(page, '#policy-form button[formaction*="handler=Adopt"]', 'adopted');
const policyPath = new URL(page.url()).pathname;
// Round 2: the first person is added on the adopted policy's page; before, "Add employees" opened the staff page.
if (!(await page.locator('[data-quick-add]').count())) await click(page, 'main a[data-next-step]', 'employees');
await fill(page, 'form[action*="handler=Add"] #FullName', 'Jordan Roy');
await fill(page, 'form[action*="handler=Add"] #Email', empEmail);
before = Date.now();
await click(page, 'form[action*="handler=Add"] button[type=submit]', 'added');
// Round 2: "Send for signature" in the message sends at once; before, it opened "Signatures by person" to send from.
const send = page.locator('[data-added-send]');
// Round 3: "Add and send to sign" on the adopted policy sends at once and opens "Signatures by person".
if (new URL(page.url()).pathname.endsWith('/app/signatures')) stats[who].pages.at(-1).label = 'sent';
else if (await page.locator('button[data-added-send]').count()) await click(page, 'button[data-added-send]', 'sent');
else {
  if (await send.count()) await click(page, '[data-added-send]', 'signatures');
  else await click(page, '[data-send-all] a', 'signatures');
  before = Date.now();
  await click(page, '#send-form button[type=submit]', 'sent');
}
const ownerSeconds = (Date.now() - t0) / 1000;

// Answers from the owner's policy page (the employee's language)
const answers = [];
{
  const p2 = await owner.newPage();
  await p2.goto(policyPath, { waitUntil: 'load' });
  answers.push(...await p2.$$eval('details ol li', items => items.map(li => {
    const span = li.querySelector('span');
    return { prompt: li.textContent.replace(span?.textContent ?? '', '').trim(), answer: (span?.textContent ?? '').replace(/^\(|\)$/g, '').split(/:\s*/).slice(1).join(': ').trim() };
  })));
  await p2.close();
}
const squash = t => t.replace(/\s+/g, ' ').trim();
who = 'employee';
const m = await mail(empEmail, before, /\/sign\//);
const link = m.match(/https?:\/\/[^\s"<>']*\/sign\/[^\s"<>']*/)[0];
const emp = await (await browser.newContext({ ...phone, baseURL: undefined })).newPage();
await emp.goto(link, { waitUntil: 'load' });
await record(emp, 'sign-1');
for (let i = 0; i < 6; i++) {
  if (await emp.locator('[data-all-signed]').count()) break;
  const cont = emp.locator('form[data-continue] button[type=submit]');
  if (await cont.count()) {
    // the rights step may open a new tab
    const [popup] = await Promise.all([emp.context().waitForEvent('page', { timeout: 3000 }).catch(() => null), Promise.resolve()]);
    await click(emp, 'form[data-continue] button[type=submit]', `sign-step${i}`);
    if (popup) await popup.close();
    continue;
  }
  const questions = await emp.locator('form [id^="q-"]:has(input[type=radio])').all();
  if (!questions.length && !(await emp.locator('input[name=TypedName]').count())) break;
  for (const q of questions) {
    const prompt = squash((await q.locator('.fw-semibold').innerText()).replace(/^\d+\.\s*/, ''));
    const right = answers.find(a => squash(a.prompt) === prompt);
    stats.employee.choices++;
    if (right) await q.getByLabel(right.answer, { exact: true }).check(); else await q.locator('input[type=radio]').first().check();
  }
  await choose(emp, emp.locator('input[type=checkbox][name=Confirmed]'));
  if (!(await emp.inputValue('input[name=TypedName]'))) await fill(emp, 'input[name=TypedName]', 'Jordan Roy');
  await click(emp, 'main form button[type=submit]', `sign-after${i}`);
}
const signed = await emp.locator('[data-all-signed]').count() > 0;
const total = (Date.now() - t0) / 1000;
for (const s of Object.values(stats)) s.phoneScreens = +s.phoneScreens.toFixed(1);
console.log(JSON.stringify({ province, lang, signed, ownerSeconds, total, stats }, null, 1));
await browser.close();
