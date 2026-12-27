// End-to-end check of the main paths through the running app (roadmap #22). Run it with scripts/e2e-check.ps1
// (or scripts/release-check.ps1), which builds the app, starts it on a spare port and deletes what this created.
//
//   node paths.mjs <baseUrl> <mailFolder> <suffix> <report.json>
//
// Plays a new customer from the first visit to closing the business, in a real browser: the free tools, the
// newsletter, the contact form, signing up, setting up the business, employees, a policy and its signatures (by
// the employee, in French, from the email link), training, posters, the calendar, the binder, a team member,
// reminders, billing, the admin page, the data export and closing. Emails are read from the file mail folder.
// Every business it creates is named "E2E check …" and every address starts with "e2e-check-", so the script
// that runs it can delete them. Exits with 1 when a path fails; a screenshot of each failure goes to failures/.
import { chromium } from 'playwright';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { execFileSync } from 'node:child_process';

const [base, mailFolder, suffix, outFile] = process.argv.slice(2);
const owner = { email: `e2e-check-${suffix}@example.com` };
const member = { email: `e2e-check-member-${suffix}@example.com` };
const reader = `e2e-check-news-${suffix}@example.com`;
const business = `E2E check ${suffix} Café`;
const dana = { name: 'Dana Tremblay', email: `e2e-check-dana-${suffix}@example.com` };   // signs in French
const sam = { name: 'Sam Lee', email: `e2e-check-sam-${suffix}@example.com` };          // a new hire
const accountant = { email: `e2e-check-cpa-${suffix}@example.com` };            // roadmap #24
const clientOwner = { email: `e2e-check-client-${suffix}@example.com` };
const client = `E2E check ${suffix} Client Bakery`;
const quebecOwner = { email: `e2e-check-qc-${suffix}@example.com` };   // roadmap #28
const quebecBusiness = `E2E check ${suffix} Dépanneur`;
let quebecHire = null;   // the Québec new hire: { id, signLink }
const quebecBase = (() => { const url = new URL(base); url.hostname = 'quebec.dev.localhost'; return url.origin; })();
const failDir = path.join(path.dirname(outFile), 'failures');
const sleep = ms => new Promise(r => setTimeout(r, ms));
const today = new Date().toLocaleDateString('en-CA', { timeZone: 'America/Toronto' });
const daysAgo = n => new Date(Date.now() - n * 86400000).toLocaleDateString('en-CA', { timeZone: 'America/Toronto' });
const daysAhead = n => daysAgo(-n);
const squash = text => text.replace(/\s+/g, ' ').trim();

// A real one-pixel PNG and a small PDF, for the poster photo and the training certificate.
const png = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==', 'base64');
const pdf = Buffer.from('%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj 2 0 obj<</Type/Pages/Kids[3 0 R]/Count 1>>endobj ' +
  '3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 200 200]>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF\n');

fs.rmSync(failDir, { recursive: true, force: true });
const browser = await chromium.launch({ channel: 'chrome' }).catch(() => chromium.launch());
const newContext = () => browser.newContext({ ignoreHTTPSErrors: true, baseURL: base });
const visitor = await newContext();
owner.context = await newContext();
member.context = await newContext();
accountant.context = await newContext();
clientOwner.context = await newContext();
quebecOwner.context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: quebecBase, locale: 'en-CA' });
const employeeBrowser = await newContext();

class PathError extends Error {}
// Screenshots of chosen screens, only when COMPLICE_SHOTS names a folder (for a report; the check never needs them).
const shotsDir = process.env.COMPLICE_SHOTS;
async function shot(page, name) {
  if (!shotsDir) return;
  fs.mkdirSync(shotsDir, { recursive: true });
  await page.screenshot({ path: path.join(shotsDir, `${name}.png`), fullPage: true });
}
function check(condition, message) { if (!condition) throw new PathError(message); }

// --- Helpers ---

let lastPage = null;   // for the screenshot when a path fails

async function open(context, url) {
  const page = context.pages()[0] ?? await context.newPage();
  lastPage = page;
  const response = await page.goto(url, { waitUntil: 'load' });
  check(response && response.status() < 400, `${url} answered ${response?.status()} `);
  return page;
}

// Clicks a submit button and waits for the page that comes back.
async function submit(page, button) {
  const [response] = await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.locator(button).first().click()]);
  check(response && response.status() < 400, `${button} answered ${response?.status()} on ${page.url()}`);
  return response;
}

// Quality loop round 3 (LR3-01, LR3-02, LR3-05): a double click sends the form twice. When the first request is done
// before the second arrives, the browser shows the second one's answer: the button is clicked, then the same form (same
// values, same "page shown" time) is sent again from the page it led to, as a second click or a second tab would.
async function doubleSubmit(page, button) {
  const copy = await page.locator(button).first().evaluate(b => {
    const form = b.form;
    const fields = [...new FormData(form, b)].filter(([, v]) => typeof v === 'string');
    return { action: b.hasAttribute('formaction') ? b.formAction : form.action, fields };
  });
  await submit(page, button);
  const [response] = await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.evaluate(({ action, fields }) => {
    const form = document.createElement('form');
    form.method = 'post';
    form.action = action;
    for (const [name, value] of fields) {
      const input = document.createElement('input');
      input.type = 'hidden';
      input.name = name;
      input.value = value;
      form.append(input);
    }
    document.body.append(form);
    form.submit();
  }, copy)]);
  check(response && response.status() < 400, `${button} sent twice answered ${response?.status()} on ${page.url()}`);
}

function mailsTo(to, after) {
  return fs.readdirSync(mailFolder).filter(f => f.endsWith('.eml')).map(f => path.join(mailFolder, f))
    .filter(f => fs.statSync(f).mtimeMs >= after - 1000)
    .filter(f => new RegExp(`^To: ${to.replace(/[.+]/g, '\\$&')}\\s*$`, 'mi').test(fs.readFileSync(f, 'utf8'))).length;
}

// Layout checks run with a wide font on every machine: DejaVu Sans (the Linux fallback, as on the GitHub run) or
// Verdana (same widths, on Windows), about 10% wider than Segoe UI. The site's stylesheet gets the font at the end.
const wideFont = '*, *::before, *::after { font-family: "DejaVu Sans", Verdana, sans-serif !important; }';
async function useWideFont(target) {
  await target.route(/\/css\/site\.[^/]*css(\?|$)/, async route => {
    const url = new URL(route.request().url());
    const response = await route.fetch({ url: new URL(url.pathname + url.search, base).href });   // Node does not resolve quebec.dev.localhost
    await route.fulfill({ response, body: `${await response.text()}\n${wideFont}\n` });
  });
}
async function checkWideFont(page) {
  const font = await page.evaluate(() => getComputedStyle(document.body).fontFamily);
  check(font.startsWith('"DejaVu Sans"'), `the layout check does not use the wide font (${font})`);
}

async function expectAlert(page, kind = 'success') {
  const alert = page.locator(`.alert-${kind}`).first();
  check(await alert.count() > 0, `no ${kind} message on ${new URL(page.url()).pathname}`);
  return (await alert.innerText()).trim();
}

// Simplify review 2026-12-16 (change 3): "Send for signature" is the one send (for a new hire, their pack). Sends to one
// person only: their box checked, every other box unchecked. Returns the success message.
async function sendForSignature(context, language, employeeId) {
  const page = await open(context, `/${language}/app/signatures`);
  for (const box of await page.locator('input[name=Send]').all()) await box.setChecked(false);
  await page.check(`#send-${employeeId}`);
  await submit(page, '#send-form button[type=submit]');
  return expectAlert(page);
}

// QT-04: adding a person returns to the staff list, which names them and links to their page. Returns their id.
async function addedId(page, name) {
  check(/\/app\/employees$/.test(new URL(page.url()).pathname), `adding ${name} went to ${page.url()}`);
  const added = page.locator('[data-added]');
  check(await added.count() === 1 && (await added.innerText()).includes(name), `the staff list does not confirm that ${name} was added`);
  return added.getAttribute('data-added');
}

// The newest email to `to` sent after `after` whose text matches `pattern`; waits for the outbox worker.
async function mailTo(to, after, pattern = /./) {
  for (let i = 0; i < 60; i++) {
    const files = fs.readdirSync(mailFolder).filter(f => f.endsWith('.eml')).map(f => path.join(mailFolder, f))
      .filter(f => fs.statSync(f).mtimeMs >= after - 1000).sort((a, b) => fs.statSync(b).mtimeMs - fs.statSync(a).mtimeMs);
    for (const f of files) {
      const text = fs.readFileSync(f, 'utf8');
      if (new RegExp(`^To: ${to.replace(/[.+]/g, '\\$&')}\\s*$`, 'mi').test(text) && pattern.test(text)) return text;
    }
    await sleep(500);
  }
  throw new PathError(`no email to ${to} matching ${pattern}`);
}

function linkIn(mail, part) {
  const link = mail.match(new RegExp(`https?://[^\\s"<>]*${part}[^\\s"<>]*`))?.[0];
  check(link, `no ${part} link in the email`);
  return link;
}

// Signs in with the emailed code. The sign-in pages allow 10 requests a minute from one address; when the run
// gets there, it waits for the next minute once.
async function signIn(person, language = 'en') {
  try { return await signInOnce(person, language); }
  catch (error) {
    if (!String(error.message).includes(' 429 ')) throw error;
    await sleep(61000);
    return await signInOnce(person, language);
  }
}

async function signInOnce(person, language) {
  const before = Date.now();
  const page = await open(person.context, `/${language}/account/signin${person.returnUrl ? `?returnUrl=${encodeURIComponent(person.returnUrl)}` : ''}`);
  await page.fill('input[name=Email]', person.email);
  await submit(page, 'main form button[type=submit]');
  check(page.url().includes('/account/verify'), `sign-in went to ${page.url()} instead of the code page`);
  const code = (await mailTo(person.email, before, /^\s*\d{6}\s*$/m)).match(/^\s*(\d{6})\s*$/m)[1];
  await page.fill('input[name=Code]', code);
  await submit(page, 'main form button[type=submit]');
  if (!person.termsAccepted) await acceptTerms(page, person);
  check(!page.url().includes('/account/'), `the code did not sign in (now on ${page.url()})`);
  return page;
}

// Director decision 2026-12-16: everyone who signs in accepts the terms of use once, before the app. A new person
// lands on the acceptance page: four short points, a required box linked to the terms, then the page they asked for.
// The first time in a run, the form is also sent without the box (the browser's "required" removed): it is refused.
let refusalChecked = false;
async function acceptTerms(page, person) {
  check(page.url().includes('/account/acceptterms'), `${person.email} was not asked to accept the terms first (now on ${page.url()})`);
  const form = page.locator('main [data-accept-terms]');
  check(await form.locator('ul li').count() >= 4, 'the acceptance page does not list the four points');
  check(await form.locator('label[for=accept-terms] a[href*="/terms"]').count() >= 1, 'the acceptance box does not link to the terms');
  if (!refusalChecked) {
    await page.locator('#accept-terms').evaluate(box => box.removeAttribute('required'));
    await submit(page, 'main [data-accept-terms-button]');
    check(page.url().includes('/account/acceptterms'), `the app opened without the terms accepted (now on ${page.url()})`);
    check(await page.locator('#accept-terms-error').isVisible(), 'no message when the terms box is not ticked');
    refusalChecked = true;
  }
  await page.check('#accept-terms');
  await submit(page, 'main [data-accept-terms-button]');
  check(!page.url().includes('/account/acceptterms'), 'accepting the terms did not open the app');
  person.termsAccepted = true;
}

// Opens a page behind the sign-in rate limit (10 requests a minute from one address), waiting a minute once if needed.
async function openLimited(context, url) {
  try { return await open(context, url); }
  catch (error) {
    if (!String(error.message).includes(' 429 ')) throw error;
    await sleep(61000);
    return await open(context, url);
  }
}

// Downloads a link the way the browser would (with the session cookie) and returns the response.
async function fetchAs(context, url, type) {
  const response = await context.request.get(url);
  check(response.ok(), `${url} answered ${response.status()}`);
  check(!type || (response.headers()['content-type'] ?? '').includes(type), `${url} is ${response.headers()['content-type']}, not ${type}`);
  return response;
}

// Roadmap #115: the update notice, raised and ended in the database as a deploy does (scripts/e2e-check.ps1 names it).
function deploySql(sql) {
  const user = process.env.COMPLICE_SQL_USER;
  execFileSync('sqlcmd', ['-S', process.env.COMPLICE_CHECK_SERVER, '-d', process.env.COMPLICE_CHECK_DATABASE,
    ...(user ? ['-U', user, '-C'] : ['-E']), '-b', '-Q', sql],
  { env: { ...process.env, ...(user ? { SQLCMDPASSWORD: process.env.COMPLICE_SQL_PASSWORD } : {}) }, stdio: 'pipe' });
}

// Clicks a form's button while the site does not answer (the state check fails, as during a restart): the page stays,
// the message shows and no form is sent. The site answers again afterwards.
async function whileRestarting(page, button) {
  const posts = [];
  const count = request => { if (request.method() === 'POST') posts.push(request.url()); };
  const url = page.url();
  const restarting = route => route.fulfill({ status: 503, contentType: 'text/html', body: 'Service Unavailable' });
  await page.route('**/deploy-status', restarting);
  page.on('request', count);
  await page.locator(button).first().click();
  await page.locator('[data-deploy-not-sent]').waitFor({ state: 'visible' });
  page.off('request', count);
  await page.unroute('**/deploy-status', restarting);
  check(posts.length === 0, `a form was sent while the site was restarting: ${posts}`);
  check(page.url() === url, `the page changed while the site was restarting: ${page.url()}`);
}

// --- The paths, in order; a path that needs an earlier one is skipped when that one failed ---

const paths = [];
const step = (name, run, needs = []) => paths.push({ name, run, needs });

step('Home page in English and French', async () => {
  const page = await open(visitor, '/');
  check(/\/(en|fr)\/?$/.test(new URL(page.url()).pathname), `/ went to ${page.url()}`);
  for (const language of ['en', 'fr']) {
    await open(visitor, `/${language}`);
    check((await page.getAttribute('html', 'lang'))?.startsWith(language), `/${language} is not marked lang=${language}`);
    check(await page.locator('h1').count() > 0, `/${language} has no heading`);
  }
  const missing = await visitor.request.get('/en/page-that-does-not-exist');
  check(missing.status() === 404, `an unknown page answered ${missing.status()}, not 404`);
  // A short address typed without the language ("/pilot") opens the page in the visitor's language; a file name stays 404.
  const short = await visitor.request.get('/pilot?from=flyer', { maxRedirects: 0 });
  check(short.status() === 302 && /^\/(en|fr)\/pilot\?from=flyer$/.test(short.headers()['location'] ?? ''), `/pilot answered ${short.status()} to ${short.headers()['location']}`);
  const pilot = await open(visitor, '/pilot');
  check(/\/(en|fr)\/pilot$/.test(new URL(pilot.url()).pathname), `/pilot went to ${pilot.url()}`);
  const bot = await visitor.request.get('/wp-login.php', { maxRedirects: 0 });
  check(bot.status() === 404, `/wp-login.php answered ${bot.status()}, not 404`);
  const head = await visitor.request.head('/', { maxRedirects: 0 });
  check(head.status() === 302, `HEAD / answered ${head.status()}, not 302`);
});

// "Continue with Google / Microsoft" shows only for a configured provider; the test app configures none
// (scripts/lib/TestApp.ps1), so the sign-in page offers the email code alone (docs/design/sign-in-providers.md).
step('Sign-in page without sign-in providers', async () => {
  for (const language of ['en', 'fr']) {
    const page = await openLimited(visitor, `/${language}/account/signin`);
    check(await page.locator('main input[name=Email]').count() === 1, `/${language}/account/signin has no email field`);
    check(await page.locator('main form[action*="handler=External" i]').count() === 0, `/${language}/account/signin offers a sign-in provider that is not configured`);
  }
});

// Roadmap #91: the home page says what the owner gets, the starting price and the no-card trial, on both sites and
// in both languages, each with its own province's policies; the "Try free" link opens a page that says "trial".
const EN_HERO = 'The proof that keeps up with your team';
const FR_HERO = 'La preuve qui avance avec votre équipe';
step('Home page message and the free trial page', async () => {
  const sites = [
    [visitor, 'Ontario', 'en', [EN_HERO, 'without an HR department', 'then the follow-up, month after month', 'Keep track of the HR rules that may apply to your business', 'subcontractor documents with an expiry date are reminded before they expire', 'not legal advice', 'We do not guarantee compliance', 'PDF proof binder', '$29/month', 'No contract', '14 days', 'no credit card'], ['Law 25', 'Québec', 'CNESST']],
    [visitor, 'Ontario', 'fr', [FR_HERO, 'sans service RH', 'puis le suivi, mois après mois', 'Gardez le fil des règles RH qui peuvent s\'appliquer à votre entreprise', "les documents de vos sous-traitants qui ont une date d'expiration vous sont rappelés avant d'expirer", 'pas des conseils juridiques', 'Nous ne garantissons pas la conformité', 'cahier de preuves PDF', '29', 'Aucun contrat', '14', 'sans carte de crédit'], ['Loi 25', 'Québec', 'CNESST']],
    [quebecOwner.context, 'Québec', 'fr', [FR_HERO, 'sans service RH', 'puis le suivi, mois après mois', 'Gardez le fil des règles RH qui peuvent s\'appliquer à votre entreprise', "les documents de vos sous-traitants qui ont une date d'expiration vous sont rappelés avant d'expirer", 'pas des conseils juridiques', 'Nous ne garantissons pas la conformité', 'cahier de preuves PDF', '29', 'Aucun contrat', '14', 'sans carte de crédit'], ['Ontario', 'WSIB']],
    [quebecOwner.context, 'Québec', 'en', [EN_HERO, 'without an HR department', 'then the follow-up, month after month', 'Keep track of the HR rules that may apply to your business', 'subcontractor documents with an expiry date are reminded before they expire', 'not legal advice', 'We do not guarantee compliance', 'PDF proof binder', '$29/month', 'No contract', '14 days', 'no credit card'], ['Ontario', 'WSIB']],
  ];
  for (const [context, site, language, expected, absent] of sites) {
    const home = await open(context, `/${language}`);
    const hero = (await home.locator('.hero').innerText()).replace(/ | /g, ' ');
    for (const text of expected) check(hero.includes(text), `the ${site} home page (${language}) does not say "${text}"`);
    for (const text of absent) check(!hero.includes(text), `the ${site} home page (${language}) says "${text}"`);
    check(!/\b(compliant|conforme|minutes?)\b/i.test(hero), `the ${site} home page (${language}) promises compliance or a setup time`);
    check(await home.locator('#home-gets li').count() === 3, `the ${site} home page (${language}) does not list 3 things you get`);
    // Roadmap #111: the hero title is the new message, and the not-a-law-firm notice is in the same hero.
    check(squash(await home.locator('.hero h1').innerText()) === (language === 'en' ? EN_HERO : FR_HERO), `the ${site} home page (${language}) is not headed with the new message`);
    check(await home.locator('.hero #home-not-law-firm').isVisible(), `the ${site} home page (${language}) does not show the not-a-law-firm notice in the hero`);
    check(!/(preuves? de conformité|preuves? (légale|valide)|proofs? of compliance|(legal|valid) proof)/i.test(hero), `the ${site} home page (${language}) calls the proof legal or of compliance`);
    const homeTitle = squash(await home.title());
    check(homeTitle.includes(language === 'en' ? 'keep track of your HR obligations' : 'gardez le fil de vos obligations RH'), `the ${site} home page (${language}) title is "${homeTitle}"`);
    const description = squash(await home.locator('meta[name=description]').getAttribute('content'));
    check(description.startsWith(language === 'en' ? 'Keep track of your HR obligations' : 'Gardez le fil de vos obligations RH') && description.includes(site), `the ${site} home page (${language}) description is "${description}"`);

    const href = await home.locator('.hero a.btn-link[href*="/account/signin"]').getAttribute('href');
    check(href === `/${language}/account/signin?trial=true`, `the ${site} home page's trial link (${language}) goes to ${href}`);
    const trial = await openLimited(context, href);
    const title = (await trial.locator('main h1').innerText()).replace(/ /g, ' ');
    check(language === 'en' ? title.includes('free 14-day trial') : title.includes('essai gratuit de 14 jours'), `the ${site} trial page (${language}) is headed "${title}"`);
    const body = await trial.locator('main').innerText();
    check(body.includes(language === 'en' ? 'No credit card' : 'Aucune carte de crédit'), `the ${site} trial page (${language}) does not say "no card"`);
    check(await trial.locator('main input[name=Email]').count() === 1, `the ${site} trial page (${language}) has no email field`);
    check(await trial.locator('main input[name=Trial][value=true i]').count() === 1, `the ${site} trial page (${language}) does not keep the trial mode on submit`);
  }
  // The plain sign-in page stays a sign-in page.
  const plain = await openLimited(visitor, '/en/account/signin');
  check(!(await plain.locator('main h1').innerText()).includes('trial'), 'the plain sign-in page talks about the trial');
});

step('Which rules apply to my business', async () => {
  const page = await open(visitor, '/en/tools/which-rules-apply');
  const picks = { all_in_province: 'yes', headcount: 'n25_49', sector: 'retail', unionized: 'no', ai_hiring: 'yes', vehicles_equipment: 'no', subcontractors: 'yes' };
  for (const [question, answer] of Object.entries(picks)) await page.check(`input[name="Answers[${question}]"][value="${answer}"]`);
  await submit(page, 'main form button[type=submit]');
  const rules = await page.locator('#result a[href*="/obligations/"]').count();
  check(rules >= 5, `the result lists ${rules} rules`);
  for (const slug of ['ohs-policy', 'ohs-program', 'violence-policy', 'violence-program', 'harassment-policy', 'harassment-program'])
    check(await page.locator(`#result a[href="/en/obligations/${slug}"]`).count() === 1, `the result does not list ${slug}`);
  // Legal review 2026-12-22: the limits of the list right under its count, before the trial offer; the "why" line gives
  // the rule's own threshold; the title says "may apply".
  const limits = page.locator('#result [data-quiz-limits]');
  check(await limits.isVisible() && (await limits.innerText()).includes('it is not complete'), 'the result does not say what the list is not');
  check(await page.evaluate(() => {
    const notice = document.querySelector('#result [data-quiz-limits]'), first = document.querySelector('#result a[href*="/obligations/"]'),
      offer = document.querySelector('#result a[href*="/account/signin"]');
    return !!(notice.compareDocumentPosition(first) & Node.DOCUMENT_POSITION_FOLLOWING) && !!(notice.compareDocumentPosition(offer) & Node.DOCUMENT_POSITION_FOLLOWING);
  }), 'the limits of the list do not come before the list and the trial offer');
  check((await page.locator('main h1').innerText()).includes('may apply'), 'the quiz title does not say "may apply"');
  const whyPolicy = await page.locator('#result li', { has: page.locator('a[href="/en/obligations/ohs-policy"]') }).locator('[data-why]').innerText();
  check(whyPolicy.includes("the rule's threshold: more than 5 workers regularly employed"), `the "why" line of the health and safety policy reads "${whyPolicy}"`);

  // Roadmap #77: "yes" to subcontractors points to the WSIB clearance guide, which leads back to the quiz.
  const guideLink = page.locator('#result a[href="/en/guides/wsib-clearance-certificate"]');
  check(await guideLink.count() === 1, 'a "yes" to subcontractors does not point to the WSIB clearance guide');
  await guideLink.click();
  await page.waitForLoadState();
  const guide = await page.locator('main').innerText();
  check(guide.includes('90 days') && !guide.includes('CNESST'), 'the WSIB clearance guide does not give the 90 days, or names the CNESST');
  check(await page.locator('main a[href*="wsib.ca"]').count() > 0, 'the WSIB clearance guide does not link to the WSIB');
  check(await page.locator('main a[href="/en/tools/which-rules-apply"]').count() > 0, 'the WSIB clearance guide gives no next step to the quiz');
  const french = await open(visitor, '/fr/guides/certificat-decharge-cspaat');
  check((await french.locator('main').innerText()).includes('certificat de décharge'), 'the French WSIB clearance guide is missing');
  const quebecGuide = await french.goto('/fr/guides/sous-traitance-attestation-conformite-cnesst');
  check(quebecGuide?.status() === 404, `the Québec subcontractor guide answered ${quebecGuide?.status()} on the Ontario site`);
  const programRule = await open(visitor, '/en/obligations/harassment-program');
  check(await programRule.locator('[data-program-not-provided]').count() === 1, 'the public program page does not say that Complice does not provide it');
});

// Roadmap #60: the rules quiz is the main call to action of the home page and of every guide, and its result leads
// to the free trial. Roadmap #62: guides, tools and rules link to each other, on the same province's site only.
const ontarioTools = ['job-posting-checker', 'termination-pay-calculator', 'vacation-pay-calculator', 'public-holiday-pay-calculator'];
const quebecTools = ['quebec-termination-notice-calculator', 'quebec-vacation-pay-calculator', 'quebec-statutory-holiday-pay-calculator'];
async function noLinksTo(page, language, tools, what) {
  for (const tool of tools) check(await page.locator(`main a[href="/${language}/tools/${tool}"]`).count() === 0, `${what} links to /${language}/tools/${tool}`);
}

step('The quiz first, and guides, tools and rules linked', async () => {
  for (const language of ['en', 'fr']) {
    const home = await open(visitor, `/${language}`);
    const primary = await home.locator('.hero a.btn.bg-brand').evaluateAll(links => links.map(a => a.getAttribute('href')));
    check(primary.length === 1 && primary[0] === `/${language}/tools/which-rules-apply`, `the ${language} home page's main button goes to ${primary}, not the quiz`);
    check(await home.locator(`.hero a[href="/${language}/account/signin?trial=true"]`).count() === 1, `the ${language} home page has no link to the free trial page`);
  }

  const guide = await open(visitor, '/en/guides/vacation-pay');
  check(await guide.locator('#quiz-cta a.bg-brand[href="/en/tools/which-rules-apply"]').count() === 1, 'the vacation pay guide does not lead to the quiz first');
  check(await guide.locator('#guide-next a.bg-brand').count() === 0, 'the vacation pay guide\'s next step is a main button too');
  check(await guide.locator('#related-guides a').count() > 0, 'the vacation pay guide lists no related guides');
  await noLinksTo(guide, 'en', quebecTools, 'the Ontario vacation pay guide');
  const tool = guide.locator('#related-tools a[href="/en/tools/vacation-pay-calculator"]');
  check(await tool.count() === 1, 'the vacation pay guide does not link to the vacation pay calculator');
  await tool.click();
  await guide.waitForLoadState();
  check(new URL(guide.url()).pathname === '/en/tools/vacation-pay-calculator', `the related tool link went to ${guide.url()}`);
  check(await guide.locator('#related-guides a[href="/en/guides/vacation-pay"]').count() === 1, 'the vacation pay calculator does not link back to its guide');

  const rule = await open(visitor, '/fr/obligations/job-postings');
  check(await rule.locator('#related-tools a[href="/fr/tools/job-posting-checker"]').count() === 1, 'the job postings rule does not link to the checker');
  check(await rule.locator('#related-guides a[href="/fr/guides/regles-offres-emploi-ontario"]').count() === 1,
    'the job postings rule does not link to the Ontario job posting guide');
  const checker = await open(visitor, '/fr/tools/job-posting-checker');
  check(await checker.locator('#related-rules a[href="/fr/obligations/job-postings"]').count() === 1, 'the job posting checker does not link to its rule');
  check(await checker.locator('#related-guides a').count() >= 4, 'the job posting checker does not link to the job posting guides');

  // The quiz's result leads to the free trial, with the answers.
  const quiz = await open(visitor, '/en/tools/which-rules-apply');
  const picks = { all_in_province: 'yes', headcount: 'n1_5', sector: 'office', unionized: 'no', ai_hiring: 'no', vehicles_equipment: 'no', subcontractors: 'no' };
  for (const [question, answer] of Object.entries(picks)) await quiz.check(`input[name="Answers[${question}]"][value="${answer}"]`);
  await submit(quiz, 'main form button[type=submit]');
  check(await quiz.locator('#result a[href*="/en/account/signin?returnUrl="]').count() === 1, 'the quiz result does not lead to the free trial');
});

step('Pay calculators', async () => {
  const vacation = await open(visitor, '/en/tools/vacation-pay-calculator');
  await vacation.check('input[name=Service][value="5plus"]');
  await vacation.fill('input[name=Wages]', '1000');
  await submit(vacation, 'main form button[type=submit]');
  check((await vacation.locator('#result').innerText()).includes('60'), 'vacation pay on $1,000 after 5 years is not $60');
  const termination = await open(visitor, '/fr/tools/termination-pay-calculator');
  await termination.fill('input[name=Start]', '2020-01-06');
  await termination.fill('input[name=End]', daysAgo(1));
  await termination.fill('input[name=Wages]', '900');
  await termination.check('input[name=Payroll][value="No"]');
  await submit(termination, 'main form button[type=submit]');
  check(await termination.locator('#result').count() > 0, 'the termination pay calculator shows no result');
  // The day the notice is given sets the weeks: 2 years 11 months that day is 2 weeks, although 3 years are complete at the end.
  const given = await open(visitor, '/en/tools/termination-pay-calculator?Start=2023-06-01&End=2026-06-01&NoticeGiven=2026-05-18&Wages=1000&Payroll=No');
  const text = await given.locator('#result').innerText();
  check(text.includes('2 weeks') && text.includes('covers these weeks'), `the notice date is not used: ${text}`);
});

step('Job posting checker', async () => {
  const page = await open(visitor, '/en/tools/job-posting-checker');
  await page.fill('textarea[name=Posting]', 'Cook wanted for our café in Kingston. Canadian experience required. Apply by email with your resume.');
  await page.check('input[name=TwentyFiveOrMore][value="Yes"]');
  await page.check('input[name=UsesAi][value="No"]');
  await submit(page, 'form#check button[type=submit]');
  const result = await page.locator('#result').innerText();
  check(result.includes("can't require Canadian experience"), 'the checker did not flag "Canadian experience required"');
  check(result.includes('We found no pay'), 'the checker did not flag the missing pay');
});

step('Newsletter sign-up and confirmation', async () => {
  const before = Date.now();
  const page = await open(visitor, '/en/news/subscribe');
  await page.fill('#nl-email', reader);
  await submit(page, 'main form button[type=submit]');
  check(/sent=true/i.test(page.url()), `the sign-up went to ${page.url()}`);
  const confirm = linkIn(await mailTo(reader, before, /news\/confirm/), 'news/confirm/');
  await open(visitor, confirm);
  await submit(page, 'main form button[type=submit]');
  await expectAlert(page);
});

step('Contact form', async () => {
  const page = await open(visitor, '/en/help');
  await page.fill('form:has(textarea[name=Message]) input[name=Email]', `e2e-check-contact-${suffix}@example.com`);
  await page.fill('textarea[name=Message]', 'E2E check: this message comes from the release check and can be ignored.');
  await submit(page, 'form:has(textarea[name=Message]) button[type=submit]');
  await expectAlert(page);
});

// Roadmap #43: the footer's "Report a problem" link opens the contact form with the page filled in, and on a rule
// page with the "rule looks wrong" topic; a reference code from the error page travels with the message.
step('Report a problem from any page', async () => {
  const page = await open(visitor, '/en/obligations');
  await Promise.all([page.waitForURL(/\/en\/help/), page.click('footer a[href*="topic=rule"]')]);
  check(new URL(page.url()).pathname === '/en/help', `the report link went to ${page.url()}`);
  check(await page.locator('select[name=Topic]').inputValue() === 'rule', 'the topic is not "rule"');
  check(await page.locator('input[name=PagePath]').inputValue() === '/en/obligations', 'the page was not kept');
  await open(visitor, '/en/help?topic=bug&from=%2Fen%2Ftools&reference=e-7f3a2c#contact');
  check(await page.locator('input[name=Reference]').inputValue() === 'E-7F3A2C', 'the reference was not kept');
  await page.fill('form:has(textarea[name=Message]) input[name=Email]', `e2e-check-report-${suffix}@example.com`);
  await page.fill('textarea[name=Message]', 'E2E check: a reported problem from the release check; it can be ignored.');
  await submit(page, 'form:has(textarea[name=Message]) button[type=submit]');
  await expectAlert(page);
});

// Roadmap #73: the help page links to the free public services of the site's own province, never the other's.
step('Where to get a person, per province', async () => {
  const help = await open(visitor, '/en/help');
  await Promise.all([help.waitForURL(/\/en\/help\/where-to-get-a-person/), help.click('#people a')]);
  const ontario = await help.locator('main').innerText();
  check(ontario.includes('1-800-531-5551') && ontario.includes('Law Society Referral Service'), 'the Ontario page does not list the Employment Standards line and the referral service');
  check(!ontario.includes('CNESST'), 'the Ontario page shows Québec services');
  const quebec = await (await open(quebecOwner.context, '/fr/help/where-to-get-a-person')).locator('main').innerText();
  check(quebec.includes('CNESST') && quebec.includes('Info Justice'), 'the Québec page does not list the CNESST and Info Justice');
  check(!/1\s800\s531-5551/.test(quebec), 'the Québec page shows Ontario services');
  // Quality round 1: "Need a lawyer?" leads to the site's own law society referral services, never the other province's.
  // Québec: the Barreau du Québec (read 2026-12-16); Ontario: no footer link (the LSO page refused automated reading).
  const quebecPage = quebecOwner.context.pages()[0];
  check(await quebecPage.locator('[data-lawyer-referral] a[href^="https://www.barreau.qc.ca/fr/"]').count() === 1, 'the Québec page does not link the Barreau du Québec referral services');
  const quebecHome = await open(quebecOwner.context, '/fr');
  const lawyer = quebecHome.locator('footer [data-lawyer-link]');
  check(await lawyer.count() === 1 && squash(await lawyer.innerText()) === 'Besoin d\'une avocate ou d\'un avocat?', 'the Québec footer has no "Besoin d\'une avocate ou d\'un avocat?" link');
  check((await lawyer.getAttribute('href')).startsWith('https://www.barreau.qc.ca/fr/'), 'the Québec footer lawyer link does not go to the Barreau du Québec');
  check(await quebecHome.locator('a[href*="lso.ca"]').count() === 0, 'the Québec site links the Law Society of Ontario');
  const ontarioHome = await open(visitor, '/en');
  check(await ontarioHome.locator('[data-lawyer-link], a[href*="barreau.qc.ca"]').count() === 0, 'the Ontario site links the Barreau du Québec');
});

step('Suggest a question', async () => {
  const page = await open(visitor, '/fr/suggest-a-question');
  await page.fill('#suggest-question', `${business}: est-ce que la vérification fonctionne de bout en bout ?`);
  await submit(page, 'form:has(#suggest-question) button[type=submit]');
  check(/sent=true/i.test(page.url()), `the suggestion went to ${page.url()}`);
});

// Roadmap #58: the pilot programme. The banner on public pages leads to the pilot page of the site's own province
// and language; closing it is remembered; the application needs the consent box and lands on the admin page.
step('Pilot programme: banner, page and application', async () => {
  const fresh = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: quebecBase });
  try {
    const page = await open(fresh, '/fr/tools');
    const banner = page.locator('#pilot-banner');
    check(await banner.isVisible(), 'the pilot banner is not shown on a public page');
    check((await banner.innerText()).includes('Québec'), 'the Québec banner does not name Québec');
    await Promise.all([page.waitForURL(/\/fr\/pilot$/), banner.locator('a').click()]);
    const quebec = squash(await page.locator('main').innerText());
    check(quebec.includes('4 semaines') && quebec.includes('au Québec') && !quebec.includes('Ontario'), 'the Québec pilot page is not about Québec only');
    check(await page.locator('#pilot-banner').count() === 0, 'the pilot page shows its own banner');
    // Quality round 3: the thank-you certificate, as the pilot terms say it (docs/marketing/pilot-terms.md).
    check(quebec.includes('Certificat de remerciement : après notre appel de fin du programme pilote, 3 mois de plus gratuits') && quebec.includes('il ne peut pas être échangé contre de l\'argent'),
      'the Québec pilot page does not name the thank-you certificate as the terms do');
    // Pilot ads review 2026-12-25: the page says what the ads sell, and the apply button under the intro jumps to the form.
    check(quebec.includes('sur son téléphone') && quebec.includes('trousse d\'accueil') && quebec.includes('Aucune carte de crédit. Il y a 3 places.'),
      'the Québec pilot page does not say what the ads sell');
    await page.locator('[data-pilot-apply-top]').click();
    check(/#apply$/.test(page.url()), 'the apply button under the intro does not jump to the form');

    // The consent box is required: the browser refuses to send without it, and so does the server.
    await page.fill('input[name=BusinessName]', `${business} Pilote`);
    await page.fill('input[name=ContactName]', 'Dana Tremblay');
    await page.fill('input[name=Email]', `e2e-check-pilot-${suffix}@example.com`);
    await page.selectOption('select[name=EmployeeBand]', 'n20_49');
    await page.selectOption('select[name=Sector]', 'food');
    await page.fill('textarea[name=Hope]', 'E2E check : nos politiques et la formation du personnel. Peut être ignoré.');
    check(!(await page.locator('main form').evaluate(f => f.checkValidity())), 'the form can be sent without the consent box');
    await page.check('input[name=Consent]');
    await submit(page, 'main form button[type=submit]');
    check(/sent=true/i.test(page.url()), `the application went to ${page.url()}`);
    await expectAlert(page);

    // Closing the banner is remembered in this browser.
    const tools = await open(fresh, '/fr/tools');
    await tools.locator('#pilot-banner [data-dismiss-banner]').click();
    check(!(await tools.locator('#pilot-banner').isVisible()), 'the banner did not close');
    await open(fresh, '/fr/guides');
    check(!(await tools.locator('#pilot-banner').isVisible()), 'the closed banner came back on the next page');
  } finally {
    await fresh.close();
  }

  // The Ontario site has its own page, in English, with no Québec content; the signed-in app has no banner.
  const ontario = squash(await (await open(visitor, '/en/pilot')).locator('main').innerText());
  check(ontario.includes('in Ontario') && !ontario.includes('Québec'), 'the Ontario pilot page is not about Ontario only');
  // QA2-010: the page says what the pilot terms say.
  for (const words of ['Your reports and suggestions are read first', 'counted from our first call', 'without your name', 'No automatic charge', 'free plan',
    'Thank-you certificate: after our end-of-pilot call, 3 more months free', 'it cannot be exchanged for money'])
    check(ontario.includes(words), `the Ontario pilot page does not say "${words}" as the pilot terms do`);
  check(await (await open(visitor, '/en')).locator('#pilot-banner').count() === 1, 'the Ontario home page has no pilot banner');
});

// Roadmap #91: the home and pilot pages link the sample documents the app made for a made-up business, the province's
// own only, each opening as a PDF; the other province's samples are not served from this domain.
step('Sample documents for a made-up business, per province', async () => {
  const quebecVisitor = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: quebecBase });
  try {
    for (const [context, own, other, business] of [[visitor, 'on', '/samples/qc/cahier-de-preuves-exemple.pdf', 'Sample Hardware Ltd.'], [quebecVisitor, 'qc', '/samples/on/proof-binder-sample.pdf', 'Boulangerie Exemple inc.']]) {
      for (const language of ['en', 'fr']) {
        for (const [url, box] of [[`/${language}`, '#home-samples'], [`/${language}/pilot`, '#pilot-samples']]) {
          const page = await open(context, url);
          const links = page.locator(`${box} a[data-sample]`);
          const hrefs = await links.evaluateAll(as => as.map(a => a.getAttribute('href')));
          check(hrefs.length >= 2 && hrefs.every(h => h.startsWith(`/samples/${own}/`)), `${url} on the ${own} site links ${hrefs.join(', ') || 'no sample'}`);
          const text = squash(await page.locator(box).innerText());
          check(text.includes(business), `${url} on the ${own} site does not name the made-up business ${business}`);
          check(text.includes(language === 'en' ? 'not legal advice' : 'pas des conseils juridiques'), `${url} on the ${own} site does not say the samples are not legal advice`);
          // Opens the first link as the browser would, and a sample of the other province, which this domain does not serve.
          const opened = await page.evaluate(async ([href, otherHref]) => {
            const mine = await fetch(href);
            const bytes = new Uint8Array(await mine.arrayBuffer()).subarray(0, 5);
            return { status: mine.status, type: mine.headers.get('content-type'), head: String.fromCharCode(...bytes), other: (await fetch(otherHref)).status };
          }, [hrefs[0], other]);
          check(opened.status === 200 && opened.type?.includes('application/pdf') && opened.head === '%PDF-', `${hrefs[0]} does not open as a PDF (${opened.status} ${opened.type})`);
          check(opened.other === 404, `the ${own} site serves ${other} (${opened.other})`);
        }
      }
    }
  } finally {
    await quebecVisitor.close();
  }
});

// Fills the business set-up questions and submits; lands on the dashboard. "How did you hear about Complice?" is
// asked after the first policy instead (simplify review 2026-12-16, change 9). Quality round 3: a new business with
// its staff in the province lands on the "Start here" policy's form, whose note links to the dashboard; the helper
// follows that link, so the paths that check the dashboard go on from there.
async function setUpBusiness(page, legalName, language = 'en') {
  await page.fill('input[name=LegalName]', legalName);
  const picks = { all_in_province: 'yes', headcount: 'n25_49', sector: 'food', unionized: 'no', ai_hiring: 'yes', vehicles_equipment: 'no', payroll_2m: 'no', subcontractors: 'no' };
  const questions = [...new Set(await page.$$eval('form input[type=radio][name^="Answers["]', inputs => inputs.map(i => i.name)))];
  check(questions.length >= 5, `the set-up asks ${questions.length} questions`);
  for (const name of questions) {
    const code = name.match(/\[(.+)\]/)[1];
    const preferred = page.locator(`input[name="${name}"][value="${picks[code]}"]`);
    await (await preferred.count() ? preferred : page.locator(`input[name="${name}"]`).first()).check();
  }
  check(await page.locator('#heard-from').count() === 0, 'the set-up still asks how the business heard about Complice');
  check(await page.locator('details[data-why] p').first().isHidden(), 'the reasons under the set-up questions are not folded behind "Why?"');
  await submit(page, 'main form button[type=submit]');
  if (/\/app\/policy\/[a-z_]+$/.test(new URL(page.url()).pathname)) {
    const note = page.locator('[data-just-set-up]');
    check(await note.count() === 1 && await note.locator(`a[href="/${language}/app"]`).count() === 1, 'the first policy form does not say the business is set up with a link to the dashboard');
    await submit(page, '[data-just-set-up] a');
  }
  check(new URL(page.url()).pathname === `/${language}/app`, `set-up went to ${page.url()}`);
}

// Roadmap #28: the Québec site is the same app on another host. It opens in French even for an English browser,
// lists Québec's rules, and a Québec business is set up with Québec's questions.
step('Québec site: French first, Québec rules and sign-up', async () => {
  const home = await open(quebecOwner.context, '/');
  check(new URL(home.url()).pathname.replace(/\/$/, '') === '/fr', `/ on the Québec site went to ${home.url()}`);
  check((await home.locator('body').innerText()).includes('Québec'), 'the Québec home page does not name Québec');
  const rules = await open(quebecOwner.context, '/fr/obligations');
  const count = await rules.locator('main a[href*="/obligations/"]').count();
  check(count >= 10, `the Québec rules page lists ${count} rules`);
  check(/équité salariale/i.test(await rules.locator('main').innerText()), 'the Québec rules page does not list pay equity');
  const before = Date.now();
  const page = await signIn(quebecOwner, 'fr');
  await mailTo(quebecOwner.email, before, /^From: Complice <no-reply@quebec\.complice\.local>\s*$/m);   // AD-34: sent from the Québec domain, named "Complice" to owners
  check(page.url().includes('/app/business'), `a new Québec user landed on ${page.url()}`);
  check(await page.locator('input[name="Answers[payroll_2m]"]').count() > 0, 'the Québec set-up does not ask about the $2M payroll');
  await setUpBusiness(page, quebecBusiness, 'fr');
  const dashboard = await page.locator('main').innerText();
  check(dashboard.includes(quebecBusiness), 'the Québec dashboard does not show the business name');
  check(await page.locator('main a[href*="/app/obligation/francization"]').count() > 0, 'the Québec dashboard (25-49 employees) does not list francization');
  // Simplify review 2026-12-16 (change 4): during set-up the dashboard lists the titles to do, with the reasons and
  // sources folded one tap below; no binder, complaint kit, Law 25 or reminder card yet.
  check(await page.locator('[data-obligations-to-do] a[href*="/app/obligation/francization"]').count() === 1, 'the set-up dashboard does not list francization among the titles to do');
  check(await page.locator('main a[href*="/app/binder"], main [data-reminders-card]').count() === 0, 'the set-up dashboard still shows the binder or the reminder card');
  await page.locator('[data-obligations-all] summary').click();
  // Roadmap #94: each item says why it is listed (the answer that triggered it) and links to its official source.
  const why = page.locator('main [data-why]');
  check(await why.count() >= 5, 'the Québec dashboard items do not say why they are listed');
  const francizationWhy = squash(await page.locator('main .list-group-item', { has: page.locator('a[href*="/app/obligation/francization"]') }).locator('[data-why]').innerText());
  check(/^Pourquoi elle est dans la liste\s: vous avez répondu «\s25 à 49\s»/.test(francizationWhy), `the francization why line reads "${francizationWhy}"`);
  check(await page.locator('main [data-why] a[href^="https://"]').count() >= 5, 'the why lines do not link to official sources');
});

// Roadmap #94 (Charter of the French language s. 55): on the Québec site the English terms page gives the French text
// first, the English one only when asked; the purchase box is in French first. The Ontario page is unchanged.
step('Québec: the terms are given in French first', async () => {
  const terms = await open(quebecOwner.context, '/en/terms');
  check(await terms.locator('[data-french-first]').count() === 1, 'the Québec English terms page does not say the French version comes first');
  const french = squash(await terms.locator('main div[lang="fr"]').first().innerText());
  check(french.includes('Droit applicable'), 'the Québec English terms page does not show the French terms first');
  const english = terms.locator('details[data-english-version]');
  check(await english.count() === 1 && !(await english.evaluate(d => d.open)), 'the English terms are not folded on the Québec site');
  check(await terms.locator('[id="liability"]').count() === 1, 'the liability anchor appears twice');
  const disclaimer = await open(quebecOwner.context, '/en/disclaimer');
  check(await disclaimer.locator('main div[lang="fr"]').count() === 1, 'the Québec English disclaimer does not show the French text first');
  const ontario = await open(visitor, '/en/terms');
  check(await ontario.locator('[data-french-first]').count() === 0 && (await ontario.locator('main').innerText()).includes('Governing law'), 'the Ontario terms changed');
  const billing = lastPage = quebecOwner.context.pages()[0];
  await billing.goto('/en/app/billing', { waitUntil: 'domcontentloaded' });
  const box = billing.locator('label [data-french-first]').first();
  if (await box.count()) {
    check((await box.innerText()).startsWith('Je comprends'), 'the Québec purchase box is not in French first');
    check(await box.locator('a[href="/fr/terms"]').count() === 1, 'the Québec purchase box does not link to the French terms');
  }
}, ['Québec site: French first, Québec rules and sign-up']);

// Roadmap #29: a Québec business adopts Québec's harassment policy and, at 25-49 employees, the prevention program.
// A list typed one item a line in a big box prints one item a line.
step('Québec: adopt the harassment policy and the prevention program', async () => {
  // Roadmap #87 (slice C): one box per answer in the page's language, the other language folded. The action plan's
  // language boxes (each answer to translate in two languages) show one per answer, and nothing in the folded boxes is lost.
  const plan = await open(quebecOwner.context, '/fr/app/policy/prevention_action_plan');
  const translatable = await plan.locator('#policy-form details[data-other-language]').count();
  const shown = await plan.locator('#policy-form input[lang], #policy-form textarea[lang]').filter({ visible: true }).count();
  check(translatable >= 6 && shown === translatable, `the action plan shows ${shown} language boxes for ${translatable} answers to translate`);
  check(await plan.locator('#policy-form details[data-other-language][open]').count() === 0, 'an empty other-language box is open');
  check((await plan.locator('#policy-form details[data-other-language] summary').first().innerText()).includes('Ajouter le texte en anglais'),
    'the folded box does not offer to add the English wording');
  for (const code of ['harassment_policy', 'prevention_program']) {
    const page = await open(quebecOwner.context, `/fr/app/policy/${code}`);
    check((await page.locator('main').innerText()).includes(code === 'harassment_policy' ? 'conduites à caractère sexuel' : 'Programme de prévention'),
      `the Québec ${code} form does not show the Québec text`);
    for (const box of await page.locator('#policy-form input:not([type]), #policy-form input[type=text], #policy-form textarea').all()) {
      if (!(await box.isVisible())) continue;   // the other language, folded
      if (await box.inputValue()) continue;
      const french = (await box.getAttribute('lang')) === 'fr';
      const multi = await box.evaluate(b => b.tagName === 'TEXTAREA');
      if ((await box.getAttribute('id')) === 'field-alternate_name') { await box.fill('Deuxième personne'); continue; }   // never the first person (m-02)
      await box.fill(multi ? (french ? '- Plancher glissant\n- Charges lourdes' : '- Wet floor\n- Heavy boxes') : (french ? 'Valeur de test' : 'Test value'));
    }
    await submit(page, '#policy-form button[formaction*="handler=Adopt"]');
    check(page.url().includes(`/app/policydocument/${code}`), `adopting ${code} went to ${page.url()}`);
    await expectAlert(page);
    if (code === 'harassment_policy') {
      // Quality loop round 2 (LR2-04): Annexe 2's "Signature : ____ Date : ____" lines read "à venir" on screen, keep
      // their lines when printed, and the policy never names Complice.
      const doc = page.locator('.policy-document');
      const shownText = await doc.innerText();
      check(!shownText.includes('____'), 'the adopted harassment policy shows empty signature lines on screen');
      check((await page.locator('[data-signature-to-come]').filter({ visible: true }).count()) === 2,
        'the two designated persons do not read "signature à venir"');
      check(shownText.includes('Signature : à venir (signature électronique ou copie imprimée)'), 'the "à venir" wording is missing');
      check(!/Complice/.test(shownText), 'the adopted policy text names Complice');
      check(await page.locator('[data-program-to-do]').count() === 0, 'the Québec policy speaks of an Ontario program');
      await page.emulateMedia({ media: 'print' });
      check((await page.locator('[data-signature-paper]').filter({ visible: true }).count()) === 2
        && (await page.locator('[data-signature-to-come]').filter({ visible: true }).count()) === 0,
        'the printed policy does not keep the signature lines');
      await page.emulateMedia({ media: 'screen' });
    }
    if (code === 'prevention_program') {
      const items = await page.locator('main li').allInnerTexts();
      check(items.some(t => t.trim() === 'Plancher glissant') && items.some(t => t.trim() === 'Charges lourdes'),
        'the risks typed one a line do not print one a line');
    }
  }
}, ['Québec site: French first, Québec rules and sign-up']);

// Pre-pilot fixes C (legal review 2026-12-17, m-03): where the text comes from is said to the owner, above the form,
// not inside the policy; the Québec second designated person is optional and an empty one leaves no sentence behind.
step('Pre-pilot fixes C: source on the owner\'s screen, second person optional (Québec, French)', async () => {
  const page = await open(quebecOwner.context, '/fr/app/policy/harassment_policy');
  const provenance = page.locator('[data-template-notice] [data-template-provenance="model"]');
  check(await provenance.count() === 1 && (await provenance.innerText()).includes('Ce modèle suit la structure du modèle officiel')
    && await provenance.locator('a[href*="modele-politique-en-matiere-harcelement"]').count() === 1,
    'the Québec harassment form does not name and link the official model to the owner');
  check((await provenance.innerText()).includes('Vous pouvez aussi utiliser ce modèle directement.'), 'the owner is not told the model can be used directly');
  for (const id of ['#field-alternate_name', '#field-alternate_title-fr', '#field-alternate_title-en']) {
    const box = page.locator(id);
    if (await box.count()) await box.evaluate(b => { b.value = ''; });   // the other language's box may be folded
  }
  check(!(await page.locator('#field-alternate_name').evaluate(b => b.required)), 'the second designated person is still required');
  await submit(page, '#policy-form button[formaction*="handler=Preview"]');
  const preview = await page.locator('.policy-preview').innerText();
  check(!preview.includes('Texte fondé sur la structure') && !preview.includes('Notre texte, rédigé'), 'the policy text still has the source note');
  check(!preview.includes("n'est pas disponible") && !preview.includes('[Deuxième personne'), 'the policy text names an empty second person');
  check(preview.includes('Les plaintes et les signalements sont reçus et pris en charge par'), 'the designated person sentence is missing');
}, ['Québec: adopt the harassment policy and the prevention program']);

// Roadmap #30: Québec posters and training, and a Québec new hire: no Ontario poster, the CNESST rights page instead.
step('Québec: posters, first aid training and a new hire', async () => {
  const posters = await (await open(quebecOwner.context, '/fr/app/posters')).locator('main').innerText();
  check(posters.includes('Nom des secouristes') && posters.includes('équité salariale'), 'the Québec posters page does not list the Québec posters');
  check(!posters.includes('CSPAAT') && !posters.includes('Loi sur la santé et la sécurité au travail'), 'the Québec posters page lists Ontario posters');
  const training = await (await open(quebecOwner.context, '/fr/app/training')).locator('main').innerText();
  check(training.includes('Certificat de secourisme en milieu de travail'), 'the Québec training page does not list the first aid certificate');

  const hire = { name: `Léa ${suffix}`, email: `e2e-check-qc-lea-${suffix}@example.com` };
  const page = await open(quebecOwner.context, '/fr/app/employees');
  const form = 'form[action*="handler=Add"]';
  await page.fill(`${form} #FullName`, hire.name);
  await page.fill(`${form} #Email`, hire.email);
  await page.selectOption(`${form} #Language`, 'fr');
  await page.fill(`${form} #StartedOn`, daysAgo(1));   // change 2: the first day alone makes a new hire
  await submit(page, `${form} button[type=submit]`);
  const leaId = await addedId(page, hire.name);
  check(await page.locator(`[data-added="${leaId}"] [data-added-send]`).count() === 1, 'after adding a new hire, the next step is not "Send for signature"');
  await page.goto(`/fr/app/employee/${leaId}`, { waitUntil: 'load' });
  const text = await page.locator('main').innerText();
  check(text.includes('Information en santé et en sécurité') && !text.includes("normes d'emploi"), 'the Québec new-hire steps are not the Québec ones');

  const before = Date.now();
  await sendForSignature(quebecOwner.context, 'fr', leaId);
  const mail = await mailTo(hire.email, before, /cnesst\.gouv\.qc\.ca\/fr\/droits-obligations-travailleuses-travailleurs/);
  check(!mail.includes('ontario.ca'), 'the Québec pack links to Ontario');
  check(!mail.includes('#0f6e6a') && mail.includes('#a4461f'), 'the Québec pack email does not use the Québec colour');
  quebecHire = { id: leaId, signLink: linkIn(mail, '/fr/sign/') };
}, ['Québec: adopt the harassment policy and the prevention program']);

step('Québec: no Ontario law or source in the app, the signing page and the emails', async () => {
  check(quebecHire, 'the Québec new hire was not added');
  const problems = [];
  for (const language of ['en', 'fr'])
    problems.push(...await ontarioOnPages(quebecOwner.context, [
      `/${language}/app`, `/${language}/app/obligation/harassment_policy`, `/${language}/app/policies`, `/${language}/app/policy/harassment_policy`,
      `/${language}/app/policydocument/harassment_policy`, `/${language}/app/employees`, `/${language}/app/employee/${quebecHire.id}`,
      `/${language}/app/training`, `/${language}/app/posters`, `/${language}/app/signatures`, `/${language}/help`,
    ]));
  // The page the employee opens from the new-hire email, in a browser of their own, in French and in English.
  const employee = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: quebecBase });
  try {
    for (const link of [quebecHire.signLink, quebecHire.signLink.replace('/fr/sign/', '/en/sign/')])
      problems.push(...await ontarioOnPages(employee, [link]));
  } finally {
    await employee.close();
  }
  // Every email this run sent to a Québec address (the owner's sign-in codes, the new-hire pack).
  const mails = fs.readdirSync(mailFolder).filter(f => f.endsWith('.eml')).map(f => path.join(mailFolder, f))
    .map(f => [f, fs.readFileSync(f, 'utf8')])
    .filter(([, text]) => new RegExp(`^To: e2e-check-qc-[^\\s]*${suffix}@example\\.com\\s*$`, 'mi').test(text));
  check(mails.length >= 2, `only ${mails.length} emails to Québec addresses found`);
  for (const [file, text] of mails) {
    problems.push(...ontarioIn(text, `email ${path.basename(file)}`));
    if (ontarioLinks.test(text)) problems.push(`email ${path.basename(file)}: links to ${text.match(ontarioLinks)[0]}`);
  }
  check(problems.length === 0, `Ontario content for a Québec business:\n${problems.join('\n')}`);
}, ['Québec: posters, first aid training and a new hire']);

// Roadmap #31: the Québec site has its own calculators and guides; Ontario's calculators are not there.
step('Québec: free calculators and guides', async () => {
  const tools = await (await open(quebecOwner.context, '/fr/tools')).locator('main').innerText();
  check(tools.includes("avis de cessation d'emploi") && tools.includes('jour férié') && !tools.includes('affichage de poste'),
    'the Québec tools page does not list the Québec calculators only');
  const notice = await open(quebecOwner.context, '/fr/tools/quebec-termination-notice-calculator');
  await notice.fill('input[name=Start]', '2020-03-01');
  await notice.fill('input[name=End]', '2026-03-01');
  await notice.fill('input[name=Wages]', '800');
  await submit(notice, 'main form button[type=submit]');
  const result = squash(await notice.locator('#result').innerText());
  check(result.includes('4 semaines') && /3\s?200,00/.test(result), `the Québec notice for 6 years at $800 is not 4 weeks and $3,200: ${result}`);
  const holiday = await open(quebecOwner.context, '/en/tools/quebec-statutory-holiday-pay-calculator');
  check(await holiday.locator('#holiday option', { hasText: 'National Patriots' }).count() > 0, 'the Québec holiday list has no National Patriots’ Day');
  const ontario = await holiday.goto('/fr/tools/vacation-pay-calculator');   // through the browser: Node does not resolve *.localhost
  check(ontario?.status() === 404, `the Ontario vacation calculator answered ${ontario?.status()} on the Québec site`);

  const guides = await open(quebecOwner.context, '/fr/guides');
  check(await guides.locator('main a[href*="/fr/guides/"]').count() >= 25, 'the Québec guides page lists fewer than 25 Québec guides');
  const guidePage = await open(quebecOwner.context, '/fr/guides/jours-feries-quebec');
  const guide = await guidePage.locator('main').innerText();
  check(guide.includes('1/20'), 'the Québec holiday guide does not give the 1/20 rule');
  check(await guidePage.locator('main a[href*="cnesst.gouv.qc.ca"]').count() > 0, 'the Québec holiday guide does not link to the CNESST');

  // Roadmaps #60 and #62 on the Québec site: the quiz first, and related links to Québec pages only.
  check(await guidePage.locator('#quiz-cta a.bg-brand[href="/fr/tools/which-rules-apply"]').count() === 1, 'the Québec holiday guide does not lead to the quiz first');
  check(await guidePage.locator('#related-tools a[href="/fr/tools/quebec-statutory-holiday-pay-calculator"]').count() === 1,
    'the Québec holiday guide does not link to the Québec holiday pay calculator');
  await noLinksTo(guidePage, 'fr', ontarioTools, 'the Québec holiday guide');
  const quebecCalculator = await open(quebecOwner.context, '/fr/tools/quebec-vacation-pay-calculator');
  check(await quebecCalculator.locator('#related-guides a[href="/fr/guides/indemnite-de-vacances-quebec"]').count() === 1,
    'the Québec vacation pay calculator does not link back to its guide');
  check(await quebecCalculator.locator('#related-guides a[href="/fr/guides/paie-de-vacances"]').count() === 0, 'the Québec vacation pay calculator links to the Ontario guide');
  const quebecRule = await open(quebecOwner.context, '/fr/obligations/harassment-policy');
  check(await quebecRule.locator('#related-guides a[href="/fr/guides/politique-harcelement-quebec"]').count() === 1
    && await quebecRule.locator('#related-guides a[href="/fr/guides/politique-harcelement-travail"]').count() === 0,
    'the Québec harassment rule does not link to the Québec harassment guide only');
  await noLinksTo(quebecRule, 'fr', ontarioTools, 'the Québec harassment rule');

  // Roadmap #77: "oui" to subcontractors in the Québec quiz points to the CNESST attestation guide, not to the WSIB one.
  const quiz = await open(quebecOwner.context, '/fr/tools/which-rules-apply');
  const picks = { all_in_province: 'yes', headcount: 'n6_9', sector: 'office', unionized: 'no', payroll_2m: 'no', subcontractors: 'yes' };
  for (const [question, answer] of Object.entries(picks)) await quiz.check(`input[name="Answers[${question}]"][value="${answer}"]`);
  await submit(quiz, 'main form button[type=submit]');
  check(await quiz.locator('#result a[href*="wsib"]').count() === 0, 'the Québec quiz points to an Ontario guide');
  const attestationLink = quiz.locator('#result a[href="/fr/guides/sous-traitance-attestation-conformite-cnesst"]');
  check(await attestationLink.count() === 1, 'a "oui" to subcontractors does not point to the CNESST attestation guide');
  await attestationLink.click();
  await quiz.waitForLoadState();
  const attestation = await quiz.locator('main').innerText();
  check(attestation.includes('attestation de conformité') && attestation.includes('14 jours') && !attestation.includes('CSPAAT'),
    'the Québec subcontractor guide does not explain the attestation de conformité');
  check(await quiz.locator('main a[href*="cnesst.gouv.qc.ca"]').count() > 0 && await quiz.locator('main a[href*="rbq.gouv.qc.ca"]').count() > 0,
    'the Québec subcontractor guide does not link to the CNESST and the RBQ');
  const ontarioGuide = await quiz.goto('/en/guides/wsib-clearance-certificate');
  check(ontarioGuide?.status() === 404, `the WSIB clearance guide answered ${ontarioGuide?.status()} on the Québec site`);
}, ['Québec site: French first, Québec rules and sign-up']);

// Québec content never comes from the Ontario domain (CLAUDE.md): on the Québec site, in English and in French, no page
// names Ontario or an Ontario law or source, or links to one (Director decision 2026-12-16: no exception, not even a
// comparison). The public pages, the help and the user guide; then the app of a Québec business, the page an employee
// signs on and the emails sent to Québec addresses.
const ontarioWords = [
  /Employment Standards Act/i, /Occupational Health and Safety Act/, /\bESA\b/, /\bWSIB\b/, /\bCSPAAT\b/, /e-Laws/i,
  /Lois-en-ligne/i, /ontario\.ca/i, /normes d['’]emploi/i, /\bOntario\b/,
];
const ontarioLinks = /ontario\.ca|e-laws|wsib\.ca|wsib\.on\.ca|labour\.gov\.on\.ca/i;
function ontarioIn(text, where) {
  const problems = [];
  for (const word of ontarioWords) {
    const found = text.match(word);
    if (found) problems.push(`${where}: "${text.slice(Math.max(0, found.index - 60), found.index + 60)}"`);
  }
  return problems;
}
// Visits each page (and, with `follow`, the pages its main part links to under that path) and lists what names Ontario.
async function ontarioOnPages(context, urls, follow = []) {
  const problems = [];
  const visit = async url => {
    const page = await open(context, url);
    problems.push(...ontarioIn(squash(await page.locator('main').innerText()), url));
    for (const href of await page.locator('main a[href]').evaluateAll(links => links.map(a => a.href)))
      if (ontarioLinks.test(href)) problems.push(`${url}: links to ${href}`);
    return page;
  };
  for (const url of urls) await visit(url);
  for (const url of follow) {
    const prefix = new URL(url, quebecBase).pathname.replace(/\/$/, '');
    const page = await visit(url);
    const pages = [...new Set(await page.locator(`main a[href^="${prefix}/"]`).evaluateAll(links => links.map(a => new URL(a.href).pathname)))];
    check(pages.length > 0, `the Québec page ${url} links to no page under it`);
    for (const linked of pages) await visit(linked);
  }
  return problems;
}

step('Québec site: no Ontario law or source on the public pages', async () => {
  const context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: quebecBase });
  try {
    const problems = [];
    for (const language of ['en', 'fr'])
      problems.push(...await ontarioOnPages(context, [`/${language}`, `/${language}/pricing`, `/${language}/help`],
        ['guides', 'tools', 'obligations', language === 'en' ? 'user-guide' : 'guide-utilisation'].map(list => `/${language}/${list}`)));
    check(problems.length === 0, `Ontario content on the Québec site:\n${problems.join('\n')}`);
  } finally {
    await context.close();
  }
});

// QA-001, QA-004, QA-015: "Email me this result" on the Québec site, on a phone: the box offers Québec law updates,
// the page comes back to the box with "Sent" in view, and the result email does not say "no other emails".
step('Québec: email me this result, on a phone', async () => {
  const phone = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: quebecBase, viewport: { width: 390, height: 844 } });
  await useWideFont(phone);
  try {
    const quiz = await open(phone, '/fr/tools/which-rules-apply');
    await checkWideFont(quiz);
    const picks = { all_in_province: 'yes', headcount: 'n6_9', sector: 'office', unionized: 'no', payroll_2m: 'no', subcontractors: 'no' };
    for (const [question, answer] of Object.entries(picks)) await quiz.check(`input[name="Answers[${question}]"][value="${answer}"]`);
    await submit(quiz, 'main form button[type=submit]');
    check((await quiz.locator('#result [data-quiz-limits]').innerText()).includes("Ce n'est pas une analyse de votre entreprise"), 'the Québec result does not say what the list is not');
    const box = quiz.locator('#email-result');
    if (await box.count() === 0) return;   // no mailing address configured: the box is not offered
    const label = await quiz.locator('label[for=result-newsletter]').innerText();
    check(label.includes('droit québécois') && !label.includes('ontarien'), `the Québec newsletter box reads "${label}"`);
    const address = `e2e-check-qcresult-${suffix}@example.com`;
    const before = Date.now();
    await quiz.fill('#result-email', address);
    await quiz.check('#result-newsletter');
    await submit(quiz, '#email-result button[type=submit]');
    const sent = quiz.locator('#email-result .alert-success');
    check(await sent.count() === 1, 'the result email was not sent');
    // On screen and not under the sticky header (with the pilot banner, about 170 px on a phone), and focused.
    const shown = await sent.evaluate(e => {
      const r = e.getBoundingClientRect(), header = document.querySelector('body > header').getBoundingClientRect();
      return { y: Math.round(scrollY), top: Math.round(r.top), bottom: Math.round(r.bottom), header: Math.round(header.bottom), focused: document.activeElement === e };
    });
    check(shown.y > 0 && await sent.isVisible() && shown.top >= shown.header && shown.bottom <= 844,
      `after sending, the "Sent" message is not on screen (${JSON.stringify(shown)})`);
    check(shown.focused, 'after sending, the "Sent" message does not have the focus');
    const mail = await mailTo(address, before, /demandé sur notre site/);
    check(!mail.includes("Vous ne recevrez pas d'autres courriels") && mail.includes('confirmez'), 'the result email says "no other emails" after the box was ticked');
    // Legal review 2026-12-22 (A1): the email carries the limits of the list too.
    check(mail.includes('data-quiz-limits') && mail.includes('pas une analyse de votre entreprise'), 'the result email does not say what the list is not');
    // QA-013: the French example in "Suggest a question" fits in its box on a phone.
    const suggest = (await open(phone, '/fr/tools')).locator('#suggest-question');
    check(await suggest.evaluate(t => { t.value = t.placeholder; const fits = t.scrollHeight <= t.clientHeight; t.value = ''; return fits; }),
      'the "Suggest a question" example is cut off on a phone');
  } finally { await phone.close(); }
});

// Roadmap #64: video 01 on the Québec guide pages, French on /fr and English on /en, loaded from youtube-nocookie.com
// only after a click; never on the Ontario site. YouTube itself is not reached: the run blocks its requests and counts them.
step('Québec guides: the video loads only after a click', async () => {
  const page = await quebecOwner.context.newPage();
  lastPage = page;
  const youtube = [];
  await page.route(/youtube|ytimg|googlevideo/, route => { youtube.push(route.request().url()); return route.abort(); });
  try {
    for (const [url, id] of [['/fr/guides', 'OA6iy1bn8rs'], ['/fr/guides/jours-feries-quebec', 'OA6iy1bn8rs'], ['/en/guides/quebec-statutory-holidays', 'pVp08VS7SMw']]) {
      youtube.length = 0;
      const response = await page.goto(url, { waitUntil: 'load' });
      check(response && response.status() < 400, `${url} answered ${response?.status()} on the Québec site`);
      const link = page.locator('#guide-video a[data-video]');
      check(await link.count() === 1, `${url} shows no video`);
      check((await link.getAttribute('href')) === `https://www.youtube.com/watch?v=${id}`, `${url} does not link to video ${id}`);
      check(await page.locator('iframe').count() === 0, `${url} has a frame before any click`);
      check(youtube.length === 0, `${url} asked YouTube for ${youtube.join(', ')} before any click`);
      await link.click();
      const frame = page.locator('#guide-video iframe');
      await frame.waitFor();
      check((await frame.getAttribute('src')).startsWith(`https://www.youtube-nocookie.com/embed/${id}?`), `${url}: the player is not video ${id} from youtube-nocookie.com`);
      check(page.url().endsWith(url), `${url}: the click left the page for ${page.url()}`);
    }
    // QA pre-pilot (videos 02 and 03): the harassment policy guide shows video 02, then video 03, instead of video 01;
    // a click starts only the video clicked.
    for (const [url, first, second] of [['/fr/guides/politique-harcelement-quebec', '9S_S3SkYZH0', '1BpKmQstEPU'], ['/en/guides/quebec-harassment-policy', '5vqbOF5VMBU', 'mShUhvZQXIU']]) {
      youtube.length = 0;
      const response = await page.goto(url, { waitUntil: 'load' });
      check(response && response.status() < 400, `${url} answered ${response?.status()} on the Québec site`);
      const links = page.locator('#guide-video a[data-video]');
      const hrefs = await links.evaluateAll(all => all.map(a => a.getAttribute('href')));
      check(hrefs.join(' ') === `https://www.youtube.com/watch?v=${first} https://www.youtube.com/watch?v=${second}`, `${url} shows the videos ${hrefs.join(', ')}`);
      check(await page.locator('iframe').count() === 0 && youtube.length === 0, `${url} loads something from YouTube before any click`);
      await links.nth(1).click();
      const frame = page.locator('#guide-video iframe');
      await frame.waitFor();
      check(await frame.count() === 1 && (await frame.getAttribute('src')).startsWith(`https://www.youtube-nocookie.com/embed/${second}?`), `${url}: the click did not start video ${second} alone`);
      check(await page.locator('#guide-video a[data-video]').count() === 1, `${url}: the first video changed after a click on the second`);
    }
  } finally {
    await page.close();
  }
  const ontario = await open(visitor, '/en/guides/vacation-pay');
  check(await ontario.locator('#guide-video').count() === 0 && !(await ontario.content()).includes('youtube'), 'an Ontario guide shows a video');
  const ontarioList = await open(visitor, '/fr/guides');
  check(await ontarioList.locator('#guide-video').count() === 0, 'the Ontario guides page shows a video');
}, ['Québec site: French first, Québec rules and sign-up']);

// Search engines (docs/seo/technical-audit-2026-12.md): a guide on each province's site names its canonical address
// and its language alternates on its own domain only, says what it is in JSON-LD, and private pages say noindex.
// The test app is a public site on its province hosts (no Seo:NoIndex), so robots.txt and sitemap.xml are open.
step('Search engine head tags on a guide, per province', async () => {
  const quebecVisitor = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: quebecBase });
  const sites = [
    { context: visitor, origin: new URL(base).origin, other: quebecBase, path: '/en/guides/vacation-pay', alternate: '/fr/guides/paie-de-vacances', xDefault: 'en' },
    { context: quebecVisitor, origin: quebecBase, other: new URL(base).origin, path: '/fr/guides/indemnite-de-vacances-quebec', alternate: '/en/guides/quebec-vacation-pay', xDefault: 'fr' },
  ];
  try {
    for (const site of sites) {
      const page = await open(site.context, site.path);
      const head = await page.evaluate(() => ({
        title: document.title,
        description: document.querySelector('meta[name=description]')?.content ?? '',
        robots: document.querySelector('meta[name=robots]')?.content ?? '',
        canonical: document.querySelector('link[rel=canonical]')?.href ?? '',
        alternates: Object.fromEntries([...document.querySelectorAll('link[rel=alternate][hreflang]')].map(l => [l.hreflang, l.href])),
        ogUrl: document.querySelector('meta[property="og:url"]')?.content ?? '',
        jsonLd: [...document.querySelectorAll('script[type="application/ld+json"]')].map(s => s.textContent),
      }));
      const where = `${site.origin}${site.path}`;
      check(head.title.length > 10 && head.description.length >= 50 && head.description.length <= 160, `${where}: no proper title or description`);
      check(!head.robots.includes('noindex'), `${where}: a public guide says noindex`);
      check(head.canonical === where && head.ogUrl === where, `${where}: canonical is ${head.canonical}`);
      const expected = { 'en-CA': site.path.startsWith('/en') ? where : site.origin + site.alternate,
        'fr-CA': site.path.startsWith('/fr') ? where : site.origin + site.alternate };
      expected['x-default'] = expected[`${site.xDefault}-CA`];
      check(JSON.stringify(head.alternates) === JSON.stringify(expected), `${where}: hreflang ${JSON.stringify(head.alternates)}`);
      const types = head.jsonLd.map(text => { try { return JSON.parse(text)['@type']; } catch { return 'invalid JSON'; } });
      check(types.includes('Article') && types.includes('BreadcrumbList') && !types.includes('invalid JSON'), `${where}: JSON-LD is ${types.join(', ')}`);
      check(!head.jsonLd.join(' ').includes(site.other) && !Object.values(head.alternates).some(h => h.startsWith(site.other)),
        `${where}: names the other province's site`);

      const robots = await page.goto('/robots.txt');
      const robotsText = await robots.text();
      check(robotsText.includes(`Sitemap: ${site.origin}/sitemap.xml`) && robotsText.includes('Disallow: /en/app'), `${site.origin}/robots.txt: ${robotsText}`);
      const sitemap = await (await page.goto('/sitemap.xml')).text();
      check(sitemap.includes(`<loc>${where}</loc>`) && !sitemap.includes(`${site.other}/`), `${site.origin}/sitemap.xml does not list only its own pages`);
      check(!sitemap.includes('/account/') && !sitemap.includes('/app') && !sitemap.includes('/sign/'), `${site.origin}/sitemap.xml lists a private page`);

      const signIn = await page.goto(`/${site.xDefault}/account/signin`);
      check((signIn.headers()['x-robots-tag'] ?? '').includes('noindex')
        && (await page.locator('meta[name=robots][content*=noindex]').count()) === 1
        && (await page.locator('link[rel=canonical]').count()) === 0, `${site.origin}: the sign-in page can be listed`);
    }
  } finally { await quebecVisitor.close(); }
});

// Roadmaps #59, #63 and #65: the pages for support organizations and accountants, and the Québec law updates, each
// with its own province's content: no Ontario on the Québec site, no Québec on the Ontario site.
step('Partner pages, pricing and Québec law updates', async () => {
  for (const [context, site, other] of [[quebecOwner.context, 'Québec', 'Ontario'], [visitor, 'Ontario', 'Québec']]) {
    for (const language of ['fr', 'en']) {
      const support = await (await open(context, `/${language}/for-business-support`)).locator('main').innerText();
      check(support.includes(site) && !support.includes(other), `the ${site} support page (${language}) does not name ${site} only`);
      const blurbs = await lastPage.locator('main textarea[readonly]').count();
      check(blurbs === 2, `the ${site} support page (${language}) has ${blurbs} descriptions to copy, not 2 (FR and EN)`);
      const accountants = await (await open(context, `/${language}/for-accountants`)).locator('main').innerText();
      check(/149/.test(accountants) && accountants.includes('25'), `the ${site} accountants page (${language}) does not give the $149 plan for 25 clients`);
      check(!accountants.includes(other), `the ${site} accountants page (${language}) names ${other}`);
      check(await lastPage.locator('main a[href*="/account/signin?returnUrl="]').count() === 1, `the ${site} accountants page has no start link`);
    }
  }
  // Roadmap #71: the pricing page says "no contract" and compares kinds of tools, naming no product; each province
  // links its own government models; at 360 px the table scrolls in its box instead of widening the page.
  for (const [context, site, other, official] of [[quebecOwner.context, 'Québec', 'Ontario', 'cnesst.gouv.qc.ca'], [visitor, 'Ontario', 'Québec', 'ontario.ca']]) {
    for (const [language, noContract, cancel] of [['fr', 'Aucun contrat', 'Annulez en tout temps'], ['en', 'No contract', 'Cancel any time']]) {
      const pricing = await open(context, `/${language}/pricing`);
      const text = await pricing.locator('main').innerText();
      check(text.includes(noContract) && text.includes(cancel), `the ${site} pricing page (${language}) does not say "${noContract}"`);
      check(/29/.test(text) && /59/.test(text), `the ${site} pricing page (${language}) does not give the $29 and $59 plans`);
      const notLawFirm = (await pricing.locator('#not-law-firm').innerText()).replace(/ /g, ' ');
      check(notLawFirm.includes(language === 'en' ? 'not a law firm' : "pas un cabinet d'avocats") && notLawFirm.includes(language === 'en' ? 'No guarantee of compliance' : 'Aucune garantie de conformité'),
        `the ${site} pricing page (${language}) does not say Complice is not a law firm next to the plans`);
      check(!text.includes(other), `the ${site} pricing page (${language}) names ${other}`);
      // Roadmap #111: slogan 3 and "Why a monthly price?", whose last sentence names the CNESST templates on the Québec site only.
      const slogan = squash(await pricing.locator('#pr-slogan').innerText());
      check(slogan === (language === 'en' ? 'The templates are the start. The proof is every month.' : "Les modèles, c'est le début. La preuve, c'est tous les mois."), `the ${site} pricing page (${language}) slogan is "${slogan}"`);
      const why = squash(await pricing.locator('#why-monthly').innerText());
      check(why.includes(language === 'en' ? 'Why a monthly price?' : 'Pourquoi un prix par mois?') && why.includes(language === 'en' ? 'making it known to each person and keeping a record' : 'le faire connaître à chaque personne et en garder la trace') && /(\$\d+|\d+ \$)/.test(why),
        `the ${site} pricing page (${language}) does not say why a monthly price`);
      check(why.includes('CNESST') === (site === 'Québec'), `the ${site} pricing page (${language}) ${site === 'Québec' ? "does not name" : "names"} the CNESST templates`);
      check(!/(proofs? of compliance|preuves? de conformité|getting each person to sign|faire signer chaque personne|others give you|d'autres vous les donnent)/i.test(text), `the ${site} pricing page (${language}) uses wording the legal checker removed`);
      check(!/Peninsula|BrightHR|Citation|PolicyPro|Employment Hero|Humi|Folks|Nethris|DocuSign|CFIB|FCEI/i.test(text), `the ${site} pricing page (${language}) names a product`);
      check(await pricing.locator('#compare table thead th').count() === 5, `the ${site} pricing table (${language}) does not have 5 kinds of tools`);
      check(await pricing.locator('#compare table tbody tr').count() >= 6, `the ${site} pricing table (${language}) has fewer than 6 rows`);
      check(await pricing.locator(`#better-choice a[href*="${official}"]`).count() >= 1, `the ${site} pricing page (${language}) does not link to ${official}`);
      // Roadmap #91: the free CCOHS portal (through the WSIB), Ontario only, with its official pages and our angle.
      check(await pricing.locator('#ccohs-portal').count() === (site === 'Ontario' ? 1 : 0), `the ${site} pricing page (${language}) shows the CCOHS portal ${site === 'Ontario' ? 'not' : 'too'}`);
      if (site === 'Ontario') {
        check(await pricing.locator('#ccohs-portal a[href^="https://www.ccohs.ca/"]').count() === 1, `the Ontario pricing page (${language}) does not link to the CCOHS portal page`);
        check(await pricing.locator('#ccohs-portal a[href^="https://www.wsib.ca/"]').count() === 1, `the Ontario pricing page (${language}) does not link to the WSIB sign-up page`);
        const guide = language === 'en' ? '/en/user-guide/adopt-a-policy' : '/fr/guide-utilisation/adopter-une-politique';
        check(await pricing.locator(`#ccohs-portal a[href="${guide}"]`).count() === 1, `the Ontario pricing page (${language}) does not link to the own policy help`);
        check(/2026/.test(await pricing.locator('#ccohs-portal').innerText()), `the Ontario pricing page (${language}) does not date the CCOHS portal text`);
      }
      check(await pricing.locator('main a[href*="/account/signin?returnUrl="]').count() === 1, `the ${site} pricing page has no start link`);
    }
  }
  const narrow = await browser.newPage({ viewport: { width: 360, height: 800 }, ignoreHTTPSErrors: true });
  await narrow.goto(`${base}/en/pricing`, { waitUntil: 'load' });
  const width = await narrow.evaluate(() => document.documentElement.scrollWidth);
  // QA2-008: Complice is the first kind of tool, in view at 360 px without swiping.
  const first = narrow.locator('#compare table thead th').first();
  const firstText = await first.innerText();
  check(/complice/i.test(firstText), `Complice is not the first column of the comparison (it is "${firstText}")`);  // headings show in capitals
  const box = await first.boundingBox();
  check(box && box.x + box.width <= 360, 'the Complice column is off-screen at 360 px');
  await narrow.close();
  check(width <= 360, `the pricing page is ${width} px wide at 360 px`);
  check(await (await open(visitor, '/en')).locator('main a[href="/en/pricing"]').count() === 1, 'the home page has no link to the pricing page');

  const news = await open(quebecOwner.context, '/fr/news');
  const list = await news.locator('main').innerText();
  check(list.includes('droit québécois') && !list.includes('Ontario'), 'the Québec news page is not about Québec law');
  check(await news.locator('main a[href*="/fr/news/"]').count() >= 3, 'the Québec news page lists fewer than 3 items');
  const item = await open(quebecOwner.context, '/fr/news/salaire-minimum-quebec-1er-mai-2026');
  check((await item.locator('main').innerText()).includes('16,60'), 'the Québec minimum wage item does not give $16.60');
  check(await item.locator('main a[href*="cnesst.gouv.qc.ca"]').count() > 0, 'the Québec minimum wage item does not link to the CNESST');
  const ontarioItem = await item.goto('/fr/news/renseignements-nouveaux-employes-2025');   // an Ontario item, through the browser
  check(ontarioItem?.status() === 404, `an Ontario news item answered ${ontarioItem?.status()} on the Québec site`);
});

// Roadmap #32: Law 25 and the French language. The Québec site's terms follow Québec law with French prevailing; a
// Québec owner keeps the confidentiality incident register, sees a serious incident still to notify, and finds the
// privacy policy template and the Law 25 guide.
step('Québec: Law 25 register, privacy policy and legal pages', async () => {
  const terms = await (await open(quebecOwner.context, '/en/terms')).locator('main').innerText();
  // Roadmap #94: the English page shows the French text first (the English one folded).
  check(terms.includes('tribunaux du Québec') && terms.includes('French version prevails'), 'the Québec terms do not follow Québec law with French prevailing');
  const privacy = await (await open(quebecOwner.context, '/fr/privacy')).locator('main').innerText();
  check(privacy.includes('Commission d’accès à l’information') || privacy.includes("Commission d'accès à l'information"), 'the Québec privacy page does not name the CAI');

  const page = await open(quebecOwner.context, '/fr/app/incidents');
  const form = 'form[action*="handler=Save"]:has(#incident0-ref)';
  await page.fill(`${form} #incident0-ref`, `Portable perdu ${suffix}`);
  await page.fill(`${form} #incident0-what`, 'Portable oublié dans l’autobus');
  await page.fill(`${form} #incident0-kinds`, 'Noms et adresses du personnel');
  await page.check(`${form} #incident0-risk-yes`);
  await page.fill(`${form} #incident0-reasons`, 'Numéros d’assurance sociale, vol d’identité possible');
  await page.fill(`${form} #incident0-public`, 'Aucun');
  await submit(page, `${form} button[type=submit]`);
  await expectAlert(page, 'info');
  check(/Risque sérieux\s: date d.avis manquante/.test(await page.locator('main').innerText()), 'a serious incident without notices is not flagged');
  const saved = page.locator('li[id^="incident-"]').filter({ hasText: `Portable perdu ${suffix}` });
  check((await saved.locator('[name=RiskReasons]').inputValue()).includes('vol d’identité'), 'the reasons for the risk are not shown in the register');
  check(await saved.locator('[name=PublicNotice]').inputValue() === 'Aucun', 'the public notices are not shown in the register');
  // QA 2026-12-26: a refused correction keeps what was typed, and deleting takes two steps.
  await saved.locator('details > summary').first().click();
  await saved.locator('[name=Measures]').fill('Mots de passe changés');
  await saved.locator('[name=CaiNotifiedOn]').fill('2020-01-01');
  await submit(page, `#${await saved.getAttribute('id')} form[action*="handler=Save"] button[type=submit]`);
  await expectAlert(page, 'danger');
  check(await saved.locator('[name=Measures]').inputValue() === 'Mots de passe changés', 'a refused correction loses what was typed');
  check(await saved.locator('[name=Measures]').isVisible(), 'a refused correction comes back closed');
  check(!await saved.locator('form[action*="handler=Delete"] button').isVisible(), 'an incident can be deleted in one tap');
  const rule = await open(quebecOwner.context, '/fr/app/obligation/privacy_officer');
  check(await rule.locator('[data-incident-register-link]').count() === 1, 'the privacy rule does not lead to the register');
  const dashboard = await (await open(quebecOwner.context, '/fr/app')).locator('main').innerText();
  check(/Incidents à évaluer ou à signaler\s: 1/.test(dashboard), 'the Québec dashboard does not count the incident to notify');

  const template = await (await open(quebecOwner.context, '/fr/app/policy/privacy_policy')).locator('main').innerText();
  check(template.includes('Politique de gouvernance en matière de protection des renseignements personnels'), 'the Québec privacy policy template does not open');
  const guide = await (await open(quebecOwner.context, '/fr/guides/loi-25-renseignements-personnels-quebec')).locator('main').innerText();
  check(guide.includes('registre des incidents'), 'the Law 25 guide does not mention the incident register');
}, ['Québec site: French first, Québec rules and sign-up']);

// Roadmap #92: a Québec owner records a request to see personal information from the dashboard (four fields), sees the
// 30th day, finds a late one on the dashboard and in the weekly reminder, then records the answer. Not in Ontario.
step('Québec: requests about personal information', async () => {
  const page = await open(quebecOwner.context, '/fr/app/privacyrequests');
  const day = offset => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Toronto' }).format(new Date(Date.now() + offset * 86400000));
  const form = 'form[action*="handler=Save"]:has(#request0-ref)';
  const record = async (reference, received) => {
    await page.fill(`${form} #request0-ref`, reference);
    await page.selectOption(`${form} #request0-who`, 'staff');
    await page.selectOption(`${form} #request0-kind`, 'see');
    await page.fill(`${form} #request0-received`, received);
    await submit(page, `${form} button[type=submit]`);
    await expectAlert(page, 'info');
  };
  const entry = reference => page.locator('li[id^="request-"]').filter({ hasText: reference });
  await record(`Demande A ${suffix}`, day(0));
  check(await entry('Demande A').getAttribute('data-request-status') === 'Open', 'a new request is not open');
  await record(`Demande B ${suffix}`, day(-31));
  check(await entry('Demande B').getAttribute('data-request-status') === 'Late', 'a request is not late on day 31');

  const home = await open(quebecOwner.context, '/fr/app');
  check(/en retard, sans réponse notée\s: 1/.test(await home.locator('[data-privacy-requests-card]').innerText()), 'the dashboard does not show the late request');
  const before = Date.now();
  // The set-up dashboard has no reminder card: the test button's request is sent with the token of another form.
  await Promise.all([home.waitForNavigation({ waitUntil: 'load' }), home.evaluate(() => {
    const form = document.createElement('form');
    form.method = 'post';
    form.action = '/fr/app?handler=TestReminder';
    form.append(document.querySelector('input[name=__RequestVerificationToken]').cloneNode());
    document.body.append(form);
    form.submit();
  })]);
  // The reminder is written in the owner's language.
  const mail = await mailTo(quebecOwner.email, before, /Demande B|Demande=20B/);
  const words = mail.replace(/=\r?\n/g, '').replace(/\s+/g, ' ');
  check(/Demande B \S+ ?: (en retard|late)/.test(words), 'the weekly reminder does not list the late request');
  check(/Demande A \S+ ?: (répondre au plus tard le|answer by)/.test(words), 'the weekly reminder does not list the open request');

  await open(quebecOwner.context, '/fr/app/privacyrequests');
  await entry('Demande B').locator('summary').first().click();
  await entry('Demande B').locator('[name=Answer]').selectOption('refused');
  await entry('Demande B').locator('[name=Notes]').fill('Motif noté');
  await submit(page, `li[data-request-status=Late] form[action*="handler=Answer"] button[type=submit]`);   // no date: refused, what was typed stays
  await expectAlert(page, 'danger');
  check(await entry('Demande B').locator('[name=Notes]').inputValue() === 'Motif noté', 'a refused answer loses the note');
  await entry('Demande B').locator('[name=AnsweredOn]').fill(day(0));
  await submit(page, `li[data-request-status=Late] form[action*="handler=Answer"] button[type=submit]`);
  await expectAlert(page, 'info');
  check(/Réponse donnée le .*\s: refusée/.test(await entry('Demande B').innerText()), 'the answer is not shown');
  await open(quebecOwner.context, '/fr/app/privacyrequests');
  check(await entry('Demande B').locator('[data-answered-late]').count() === 1, 'an answer after the 30th day does not show it was late');
  await record(`Jour trente ${suffix}`, day(-30));
  check((await entry('Jour trente').innerText()).includes('Réponse à donner aujourd'), 'the 30th day does not say the answer is due today');
  await entry('Demande A').locator('summary').nth(1).click();
  check(!await entry('Demande A').locator('form[action*="handler=Delete"] button').isVisible(), 'a request can be deleted in one tap');
  await entry('Demande A').locator('form[action*="handler=Delete"] summary').click();
  await submit(page, 'li[data-request-status=Open] form[action*="handler=Delete"] button[type=submit]');
  check(await entry('Demande A').count() === 0, 'a deleted request is still listed');
  const rule = await open(quebecOwner.context, '/fr/app/obligation/privacy_officer');
  check(await rule.locator('[data-privacy-requests-link]').count() === 1, 'the rule page does not link to the list of requests');
  await open(quebecOwner.context, '/fr/app/privacyrequests');

  const guide = await page.goto(await page.locator('main a[href*="/guides/"]').first().getAttribute('href'));
  check(guide?.status() === 200, `the guide linked from the list answered ${guide?.status()}`);
}, ['Québec site: French first, Québec rules and sign-up']);

// Director decision 2026-12-16: trust pages like a Canadian SaaS. The information security and the data retention and
// disposal policies on both sites and in both languages, linked from the footer; the legal pages name the brand and
// where it is based, never a street address, and show no "to be completed" marker for the operator or an address.
step('Legal pages: security and retention policies, no address', async () => {
  const sites = [
    [visitor, 'Complice, a Canadian service', 'Complice, un service canadien'],
    [quebecOwner.context, 'Complice, a Canadian service based in Québec', 'Complice, un service canadien établi au Québec'],
  ];
  for (const [context, identityEn, identityFr] of sites) {
    for (const [language, identity, security, retention] of [
      ['en', identityEn, 'Information security policy', 'Data retention and disposal policy'],
      ['fr', identityFr, 'Politique de sécurité de l’information', 'Politique de conservation et de destruction des données'],
    ]) {
      for (const [path, title] of [['/information-security', security], ['/data-retention', retention]]) {
        const page = await open(context, `/${language}${path}`);
        const h1 = squash(await page.locator('main h1').innerText()).replace(/'/g, '’');
        check(h1 === title, `${language}${path} has the title "${h1}"`);
        check(await page.locator(`footer a[href="/${language}${path}"]`).count() === 1, `the footer does not link to /${language}${path}`);
      }
      for (const path of ['/privacy', '/terms', '/information-security']) {
        // textContent: on the Québec site the English terms are folded under the French text (#94).
        const text = squash(await (await open(context, `/${language}${path}`)).locator('main').textContent());
        check(!/legal name of the operator|nom légal de l.exploitant|mailing address|adresse postale/i.test(text), `/${language}${path} shows an operator or address marker`);
        check(!/by mail at|par la poste/i.test(text), `/${language}${path} still gives a mailing address`);
        if (path !== '/information-security') check(text.includes(identity), `/${language}${path} does not say "${identity}"`);
      }
    }
  }
});

// Roadmap #70: the Québec site's complaint kit follows Québec law (LNT, CNESST), French first, with its own letters;
// the Ontario Code of Practice never shows there.
step('Québec: harassment complaint kit', async () => {
  const page = await open(quebecOwner.context, '/fr/app/complaints');
  const main = await page.locator('main').innerText();
  check(main.includes('2 ans suivant la dernière manifestation'), 'the Québec kit does not give the 2-year CNESST limit');
  check(!main.includes('32.0.7') && !main.includes('Code de pratique'), 'the Québec kit shows Ontario guidance');
  check(await page.locator('#sources-title').count() > 0 && await page.locator('main a[href*="cnesst.gouv.qc.ca"]').count() > 0, 'the Québec kit does not link to the CNESST');
  await page.fill('#case0-ref', 'QC-01');
  await page.fill('#case0-received', today);
  await submit(page, 'form[action*="handler=Save"]:has(#case0-ref) button[type=submit]');
  await expectAlert(page, 'info');
  const item = page.locator('li[id^="case-"]', { hasText: 'QC-01' });
  check(await item.count() === 1, 'the new Québec case is not listed');
  const caseId = (await item.getAttribute('id')).slice('case-'.length);
  const letter = await (await open(quebecOwner.context, `/fr/app/complaintform/acknowledgement?caseId=${caseId}`)).locator('article.complaint-form').innerText();
  check(letter.includes('Accusé de réception') && letter.includes('QC-01'), 'the acknowledgement letter does not carry the case reference');
  const english = await (await open(quebecOwner.context, '/en/app/complaintform/results-complainant')).locator('article.complaint-form').innerText();
  check(english.includes('Conclusions') && english.includes('CNESST'), 'the English Québec conclusions letter is missing');
}, ['Québec site: French first, Québec rules and sign-up']);

step('Sign up and set up the business', async () => {
  const page = await signIn(owner);
  check(page.url().includes('/app/business'), `a new user landed on ${page.url()}, not the business set-up`);
  await setUpBusiness(page, business, 'en');
  check((await page.locator('main').innerText()).includes(business), 'the dashboard does not show the business name');
  check(await page.locator('main a[href*="/app/obligation/"]').count() >= 5, 'the dashboard lists fewer than 5 obligations');
  // Quality round 1: during set-up, no tiles and no poster warning under the checklist (they repeat its steps).
  check(await page.locator('#checklist').count() === 1 && await page.locator('[data-dashboard-tiles], main a.btn[href*="/app/posters"]').count() === 0,
    'the set-up dashboard still shows the tiles or the poster warning');
  // The list has no summary paragraph: titles, status, dates, and why each is listed with its source.
  await page.locator('[data-obligations-all] summary').click();
  check(await page.locator('[data-obligations-all] .list-group-item [data-why] a[href^="https://"]').count() >= 5, 'the folded obligation list lost its official sources');
  // Policies: no "Not adopted" badge on the cards (the button says "Fill in and adopt").
  const policies = await open(owner.context, '/en/app/policies');
  check(await policies.locator('main .list-group-item .badge.text-bg-secondary').count() === 0, 'the policies list still shows "Not adopted" badges');
});

// QA-010, QA-012, QA-009: on a phone the first-step buttons sit under their text on one line, and Escape closes the
// open menu. Roadmap #97: on the phone every menu row is at least 44 px tall and starts at the same place (Sign out
// included) with its icon off the edge; from a 1280 px laptop the French signed-in menu is one row, the account pages
// and Sign out under one "Account" menu.
step('Phone and desktop layout of the signed-in pages', async () => {
  const page = await owner.context.newPage();
  await useWideFont(page);
  try {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/fr/app');
    await checkWideFont(page);
    for (const button of await page.locator('#checklist .checklist-go').all()) {
      const lines = await button.evaluate(b => { const r = document.createRange(); r.selectNodeContents(b); return new Set([...r.getClientRects()].map(x => Math.round(x.top))).size; });
      check(lines === 1, `the first-step button "${squash(await button.innerText())}" wraps on ${lines} lines`);
    }
    await page.focus('.navbar-toggler');
    await page.keyboard.press('Enter');
    await page.locator('#site-menu.show').waitFor();
    check(await page.locator('#account-menu').isHidden() && await page.locator('[data-nav-sign-out]').isVisible(), 'the folded menu does not list the account links');
    const rows = await page.$$eval('#site-menu .nav-link', links => links.filter(a => a.offsetParent !== null).map(a => {
      const box = a.getBoundingClientRect(), icon = a.querySelector('.bi')?.getBoundingClientRect();
      return { text: a.innerText.trim(), left: Math.round(box.left), height: Math.round(box.height), inset: icon ? Math.round(icon.left - box.left) : 0 };
    }));
    for (const row of rows) {
      check(row.height >= 44, `the menu row "${row.text}" is ${row.height} px tall on the phone`);
      check(row.left === rows[0].left, `the menu row "${row.text}" starts at ${row.left} px, the others at ${rows[0].left} px`);
      check(row.inset >= 8, `the icon of "${row.text}" is ${row.inset} px from the edge of its row`);
    }
    await page.keyboard.press('Escape');
    await page.locator('#site-menu:not(.show):not(.collapsing)').waitFor({ state: 'attached' });
    check(await page.evaluate(() => document.activeElement?.classList.contains('navbar-toggler')), 'Escape did not put the focus back on "Menu"');
    for (const width of [1280, 1440]) {
      await page.setViewportSize({ width, height: 900 });
      await page.goto('/fr/app');
      check(await page.locator('#site-menu').isVisible() && await page.locator('.navbar-toggler').isHidden(), `the signed-in menu is not open at ${width} px`);
      const tops = await page.$$eval('#site-menu > .navbar-nav > .nav-item', items => [...new Set(items.filter(i => i.offsetParent !== null).map(i => Math.round(i.getBoundingClientRect().top)))]);   // the binder entry is only in the folded menu
      check(tops.length === 1, `the French signed-in menu is on ${tops.length} rows at ${width} px`);
      check(await page.locator('[data-nav-sign-out]').isHidden(), `Sign out is not under the account menu at ${width} px`);
    }
    await page.click('#account-menu');
    const account = squash(await page.locator('.account-menu .dropdown-menu.show').innerText());
    for (const label of ['Mon compte', 'Équipe', 'Abonnement', 'Se déconnecter'])
      check(account.includes(label), `the account menu does not offer "${label}": ${account}`);
    // Roadmap #102: policies and contracts under one Documents menu on the row.
    await page.keyboard.press('Escape');
    await page.click('#documents-menu');
    const documents = squash(await page.locator('.documents-menu .dropdown-menu.show').innerText());
    for (const label of ['Politiques', 'Contrats', 'Sous-traitance'])
      check(documents.includes(label), `the Documents menu does not offer "${label}": ${documents}`);
  } finally { await page.close(); }
}, ['Sign up and set up the business']);

step('Adopt the harassment policy', async () => {
  // Pre-pilot fixes C (m-03): a template with no government model says so to the owner, with its official sources.
  const monitoring = await open(owner.context, '/en/app/policy/monitoring_policy');
  const written = monitoring.locator('[data-template-notice] [data-template-provenance="sources"]');
  check(await written.count() === 1 && /^No government model existed when this template was written \(December \d+, 2026\): it is written from the official sources below\./.test(squash(await written.innerText()))
    && await written.locator('a[href="https://www.ontario.ca/laws/statute/00e41"]').count() === 1,
    'a template with no government model does not say so with its official sources');
  check((await monitoring.locator('.policy-preview').innerText()).includes('Reference: Employment Standards Act, 2000, s. 41.1.1.'), 'the monitoring policy does not end with its reference');
  const page = await open(owner.context, '/en/app/policy/harassment_policy');
  // Owner decision 2026-12-15 (no lawyer): the template says it is a model, not legal advice, with no guarantee, next to its official sources.
  const notice = page.locator('[data-template-notice]');
  check(await notice.count() === 1 && (await notice.innerText()).includes('no guarantee of compliance') && await notice.locator('a[href^="http"]').count() > 0,
    'the template page does not say "no guarantee of compliance" next to its official sources');
  // Pre-pilot fixes C (m-03): the official model is named to the owner here, not inside the policy text.
  check(await notice.locator('[data-template-provenance="model"] a[href="https://www.ontario.ca/page/code-practice-address-workplace-harassment"]').count() === 1,
    'the template page does not link the official model it follows');
  check(!(await page.locator('.policy-preview').innerText()).includes('Based on the structure of the official model'), 'the policy text still has the source note');
  // QA pre-pilot PP-11: both job titles follow the same rule (required in one language at least).
  check(await page.locator('.one-of #field-report_to_title-en').count() === 1 && await page.locator('.one-of #field-alternate_title-en').count() === 1,
    'the two job titles of the harassment form do not follow the same rule');
  check(squash(await page.locator('footer').innerText()).includes('No guarantee of compliance'), 'the footer does not say "No guarantee of compliance"');
  const boxes = '#policy-form input:not([type]), #policy-form input[type=text], #policy-form textarea';
  // QA-006: a job title with one box per language is required in one of them: the browser asks before sending.
  for (const box of await page.locator(boxes).all())
    if (await box.isVisible() && !(await box.getAttribute('lang')) && !(await box.inputValue())) await box.fill('Test value');
  const oneOf = page.locator('.one-of input').first();
  check(await oneOf.count() === 1 && await oneOf.evaluate(b => b.required && !b.checkValidity()), 'an empty job title (both languages) is not marked required');
  // QT-12: the hint about the EN and FR boxes is said once above the form, not under each box.
  check(await page.locator('[data-translate-hint]').count() === 1 && (await page.locator('[data-translate-hint]').innerText()).includes('one is enough'), 'the form does not say once that one language is enough');
  check(!(await page.locator('#policy-form').innerText()).includes('Required in at least one language'), 'the hint is still repeated under each box');
  await page.click('#policy-form button[formaction*="handler=Adopt"]');
  check(page.url().includes('/app/policy/harassment_policy'), `the form was sent without a job title: ${page.url()}`);
  for (const box of await page.locator(boxes).all())
    if (await box.isVisible() && !(await box.inputValue())) await box.fill((await box.getAttribute('lang')) === 'fr' ? 'Valeur de test' : 'Test value');
  // QA 2026-12-20 (m-02): the same name as the first and the second person is refused, with a message.
  await submit(page, '#policy-form button[formaction*="handler=Adopt"], #policy-form button:has-text("Adopt")');
  check(page.url().includes('/app/policy/harassment_policy') && (await page.locator('main').innerText()).includes('Name someone other than the first person'),
    'the same person was accepted as the first and the second person');
  await page.fill('#field-alternate_name', 'Second Person');
  await submit(page, '#policy-form button[formaction*="handler=Adopt"], #policy-form button:has-text("Adopt")');
  check(page.url().includes('/app/policydocument/harassment_policy'), `adopting went to ${page.url()}`);
  await expectAlert(page);
  // Legal review 2026-12-19 (A1): the policy is done, its program is not, and Complice does not provide it.
  const program = page.locator('[data-just-adopted] [data-program-to-do="harassment_program"]');
  check(await program.count() === 1 && (await program.innerText()).includes('Complice does not provide it')
    && await program.locator('a[href="/en/app/obligation/harassment_program"]').count() === 1, 'after adopting, the page does not say that the program is still to do');
  // QT-13: no "#form-errors" left in the address. QT-05: the next step is the main button, above the text; Print is secondary.
  check(!page.url().includes('form-errors'), `the address after adopting is ${page.url()}`);
  check(await page.locator('[data-template-notice]').count() === 1, 'the adopted policy page does not say it is a model with no guarantee');
  // Quality loop round 2 (UI): with no staff, the first person is added right here (name, email, language), and the
  // staff page stays one link away.
  const next = page.locator('[data-just-adopted] form[data-quick-add][action*="/app/employees"] button[data-next-step]');
  check(await next.count() === 1 && (await next.getAttribute('class')).includes('bg-brand'),
    'after adopting with no staff, the next step is not "add your first person" as the main button');
  check(await page.locator('[data-just-adopted] [data-quick-add] #FullName').count() === 1 && await page.locator('[data-just-adopted] [data-quick-add] #Email').count() === 1
    && await page.locator('[data-just-adopted] [data-add-more][href*="/app/employees"]').count() === 1, 'the adopted page does not offer the short add form and the staff page');
  check(!(await page.locator('[data-print]').getAttribute('class')).includes('bg-brand'), 'Print is still the main button');
  // QA-005: "adopted on ... by" names the person typed in the form, not the login email.
  const adoptedLine = squash(await page.locator('[data-adopted-by]').innerText());
  check(adoptedLine.endsWith('by Test value') && !adoptedLine.includes('@'), `the adopted-by line reads "${adoptedLine}"`);
  const pdfLink = page.locator('a[href*="handler=Pdf"], a[href*=".pdf"], a[href*="/download"]').first();
  if (await pdfLink.count()) await fetchAs(owner.context, await pdfLink.getAttribute('href'), 'application/pdf');
  // Change 9: "How did you hear about Complice?" is asked here once, after the first policy, not during set-up.
  check(await page.locator('#heard-from select[name=heardFrom] option').count() >= 6, 'the first adopted policy does not ask how the business heard about Complice');
  await page.selectOption('#heard-from select[name=heardFrom]', 'search');
  await submit(page, '#heard-from button[type=submit]');
  check((await page.locator('main').innerText()).includes('Thank you for telling us.'), 'the answer is not thanked');
  const toDo = await open(owner.context, '/en/app');
  check(await toDo.locator('[data-obligations-to-do] a[href*="/app/obligation/harassment_program"]').count() === 1
    && await toDo.locator('[data-obligations-to-do] a[href*="/app/obligation/harassment_policy"]').count() === 0, 'the dashboard does not list the program, without the policy, as still to do');
}, ['Sign up and set up the business']);

// Roadmap #72: each adopted policy shows the template version it is on, with its date; the home page says what
// happens when the law changes, without promising compliance.
// Each province has its own site: a business's pages open only on its own. Signed in on the other province's site, the
// owner sees where to continue (the same address there) and none of the business's pages or policies.
step('An Ontario owner on the Québec site, and a Québec owner on the Ontario site', async () => {
  for (const [person, wrongBase, rightBase, province, policyWord] of [
    [owner, quebecBase, base, 'ON', /harassment|harcèlement/i],
    [quebecOwner, base, quebecBase, 'QC', /harcèlement|harassment|prévention/i]]) {
    const wrong = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: wrongBase });
    try {
      // The province message comes first: no terms to accept on a site where the business's pages do not open.
      const page = await signIn({ email: person.email, context: wrong, termsAccepted: true });
      check(new URL(page.url()).pathname.endsWith('/other-province'), `signed in on the other province's site, ${person.email} landed on ${page.url()}`);
      check(await page.locator(`[data-other-province="${province}"]`).count() === 1, 'the page does not name the business\'s province');
      const main = squash(await page.locator('main').innerText());
      check(!policyWord.test(main), `the other province's site shows the business's policies: "${main}"`);
      const target = await page.locator('[data-other-province-continue]').getAttribute('href');
      check(target?.startsWith(`${new URL(rightBase).origin}/`) && /\/app\/?$/.test(new URL(target).pathname), `"Continue" leads to ${target}`);
      // The session on the wrong site was closed: the business's pages ask to sign in again there.
      const again = await open(wrong, '/en/app/policies');
      check(/\/account\/signin|\/other-province/.test(new URL(again.url()).pathname), `the policies page opened on the other province's site (${again.url()})`);
    } finally {
      await wrong.close();
    }
  }
}, ['Adopt the harassment policy', 'Québec: adopt the harassment policy and the prevention program']);

step('Policies list shows the adopted version', async () => {
  const list = await open(owner.context, '/en/app/policies');
  const line = list.locator('[data-policy-version="harassment_policy"]');
  check(await line.count() === 1, 'the adopted harassment policy shows no version line');
  check(/^Version \S+, published /.test(squash(await line.innerText())), `the version line reads "${squash(await line.innerText())}"`);
  check(await list.locator('[data-policy-changed="harassment_policy"]').count() === 0, 'a policy on the current version says it was updated');
  const french = await open(owner.context, '/fr/app/policies');
  check(/^Version \S+, publiée le /.test(squash(await french.locator('[data-policy-version="harassment_policy"]').innerText())), 'the French version line is missing');
  const home = await open(visitor, '/en');
  // Legal check 2026-12-17: the promise no longer repeats "not legal advice"; the hero notice right below says it.
  check((await home.locator('#home-not-law-firm').innerText()).includes('not legal advice'), 'the home page notice does not say it is not legal advice');
}, ['Adopt the harassment policy']);

// Roadmap #87 (slice B): key people asked once. Before saving, the page suggests the names typed in the adopted policy;
// a position from the list fills both languages, free text asks for the other language. Then the harassment policy
// form opens with its six key people fields filled in, the French position folded, and the list says names changed.
step('Key people fill in every policy form', async () => {
  // 2026-12-26: the incident register gives an Ontario business the federal rule, never the Québec Commission or its 5 years.
  for (const language of ['en', 'fr']) {
    const incidents = await (await open(owner.context, `/${language}/app/incidents`)).locator('main').innerText();
    check(/PIPEDA|LPRPDE/.test(incidents) && !/Commission|5 (years|ans)/.test(incidents), `the Ontario incident register (${language}) shows a Québec rule`);
  }
  const page = await open(owner.context, '/en/app/key-people');
  check(await page.locator('[data-key-people-suggested]').count() === 1, 'key people are not suggested from the adopted policy');
  check(await page.inputValue('#name-signer') === 'Test value', 'the signer is not suggested from the adopted policy');
  check(await page.locator('#positions option[value="Owner · Personne propriétaire"]').count() === 1, 'the positions list does not show both languages');
  await page.fill('#name-signer', 'Nadia Côté');
  await page.fill('#position-signer', 'Owner · Personne propriétaire');
  check(!(await page.locator('#other-signer').isVisible()), 'a position from the list asks for the other language');
  await page.check('#same-complaints');
  check(!(await page.locator('#own-complaints').isVisible()), '"same person as above" still shows the name box');
  await page.fill('#name-alternate', 'Luc Roy');
  await page.fill('#position-alternate', 'Shift supervisor');
  check(await page.locator('#other-alternate').isVisible(), 'a position typed outside the list does not ask for the other language');
  await page.fill('#position-other-alternate', 'Responsable de quart');
  await submit(page, 'main form button[type=submit]');
  await expectAlert(page);
  check(await page.inputValue('#position-signer') === 'Owner · Personne propriétaire', 'the saved position does not read back from the list');

  const form = await open(owner.context, '/en/app/policy/harassment_policy');
  const expected = {
    'field-signed_by_name': 'Nadia Côté', 'field-signed_by_title-en': 'Owner', 'field-signed_by_title-fr': 'Personne propriétaire',
    'field-report_to_name': 'Nadia Côté', 'field-report_to_title-en': 'Owner',
    'field-alternate_name': 'Luc Roy', 'field-alternate_title-en': 'Shift supervisor', 'field-alternate_title-fr': 'Responsable de quart',
  };
  for (const [id, value] of Object.entries(expected))
    check(await form.inputValue(`#${id}`) === value, `#${id} reads "${await form.inputValue(`#${id}`)}", not "${value}"`);
  check(await form.locator('[data-from-key-people]').count() === 6, `${await form.locator('[data-from-key-people]').count()} fields say "From key people", not 6`);
  check(!(await form.locator('#field-signed_by_title-fr').isVisible()), 'the French position from the list is not folded');
  check((await form.locator('.from-list summary').first().innerText()).includes('Personne propriétaire'), 'the folded French position is not shown in its summary');
  check(await form.locator('#field-alternate_title-fr').isVisible(), 'a French position typed by the owner is folded away');

  const list = await open(owner.context, '/en/app/policies');
  check(await list.locator('[data-names-changed="harassment_policy"]').count() === 1, 'the policies list does not say the names changed');
  const french = await open(owner.context, '/fr/app/key-people');
  check((await french.locator('main').innerText()).includes('Personnes clés'), 'the key people page is not in French');
  check(await french.inputValue('#position-signer') === 'Personne propriétaire · Owner', 'the French page does not show the French position first');
}, ['Adopt the harassment policy']);

// The user guide: the "?" Help button of a signed-in page opens the guide page about it, in the page's language, with
// its steps and screenshots; the guide's contents is public, and the Québec site shows its own pictures and wording.
step('User guide from the Help button on the policies page', async () => {
  const guides = { en: '/en/user-guide/adopt-a-policy', fr: '/fr/guide-utilisation/adopter-une-politique' };
  for (const language of ['en', 'fr']) {
    const page = await open(owner.context, `/${language}/app/policies`);
    const help = page.locator('#page-help');
    check(await help.count() === 1 && await help.isVisible(), `/${language}/app/policies has no visible Help button`);
    check(await help.getAttribute('href') === guides[language], `the Help button on /${language}/app/policies goes to ${await help.getAttribute('href')}`);
    await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), help.click()]);
    check(new URL(page.url()).pathname === guides[language], `the Help button opened ${page.url()}`);
    check(await page.locator('main #steps ol li').count() >= 4, `${guides[language]} shows fewer than 4 steps`);
    check(await page.locator('main #steps strong.ui-label').count() > 0, `${guides[language]} names no button of the app`);
    for (const img of await page.locator('main img.user-guide-shot').all()) {
      check((await img.getAttribute('src')).startsWith(`/img/guide/on/${language}/`), `${guides[language]} shows a picture from another site or language`);
      await img.scrollIntoViewIfNeeded();   // the pictures load lazily
      check(await img.evaluate(async i => { await i.decode().catch(() => {}); return i.complete && i.naturalWidth > 0; }), `${guides[language]}: the picture ${await img.getAttribute('src')} does not load`);
    }
    check(await page.locator(`link[rel=alternate][hreflang="${language === 'en' ? 'fr' : 'en'}-CA"][href$="${guides[language === 'en' ? 'fr' : 'en']}"]`).count() === 1,
      `${guides[language]} does not name its other language`);
    await page.locator('main #next a').first().click();
    await page.waitForLoadState();
    check(new URL(page.url()).pathname.startsWith(language === 'en' ? '/en/user-guide/' : '/fr/guide-utilisation/'), `the next-page button went to ${page.url()}`);
  }
  // Roadmap #87: the key people page has its own guide page.
  const keyPeople = await open(owner.context, '/en/app/key-people');
  check(await keyPeople.locator('#page-help').getAttribute('href') === '/en/user-guide/name-your-key-people', 'the Help button on the key people page does not open its guide page');
  // Round 6 (user guide): the posters page has its own guide page.
  const posters = await open(owner.context, '/en/app/posters');
  check(await posters.locator('#page-help').getAttribute('href') === '/en/user-guide/record-your-posters', 'the Help button on the posters page does not open its guide page');
  const contents = await open(visitor, '/fr/guide-utilisation');
  check(await contents.locator('main ol a[href^="/fr/guide-utilisation/"]').count() >= 12, 'the French user guide contents lists fewer than 12 pages');
  const wrong = await contents.goto('/fr/user-guide/add-your-staff');
  check(new URL(contents.url()).pathname === '/fr/guide-utilisation/ajouter-votre-personnel' && wrong?.status() < 400, `/fr/user-guide/add-your-staff went to ${contents.url()}`);
  const quebec = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: quebecBase });
  try {
    const page = await open(quebec, '/fr/guide-utilisation/ajouter-votre-personnel');
    const text = await page.locator('main').innerText();
    check(text.includes('CNESST') && !text.includes('Ontario') && !text.includes("normes d'emploi"), 'the Québec staff guide page has Ontario wording');
    check((await page.locator('main img.user-guide-shot').first().getAttribute('src')).startsWith('/img/guide/qc/fr/'), 'the Québec guide shows Ontario pictures');
  } finally { await quebec.close(); }
}, ['Adopt the harassment policy']);

// Roadmap #33: the owner uploads a logo; it shows on the policy and is refused when it is not an image.
step('Business logo on the policy', async () => {
  const page = await open(owner.context, '/en/app/business');
  await page.setInputFiles('#Logo', { name: 'notes.txt', mimeType: 'image/png', buffer: Buffer.from('not an image') });
  await submit(page, 'form[action*="handler=Logo"] button[type=submit]');
  check((await page.locator('#logo .alert-danger').count()) > 0, 'a text file renamed as a PNG was accepted as a logo');
  const png = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==', 'base64');
  await page.setInputFiles('#Logo', { name: 'logo.png', mimeType: 'image/png', buffer: png });
  await submit(page, 'form[action*="handler=Logo"] button[type=submit]');
  check((await page.locator('#logo img.business-logo').count()) === 1, 'the saved logo is not shown on the business page');
  const policy = await open(owner.context, '/en/app/policydocument/harassment_policy');
  const src = await policy.locator('img.business-logo').getAttribute('src');
  check(src?.startsWith('data:image/png;base64,'), `the policy does not show the logo: ${src?.slice(0, 40)}`);
}, ['Adopt the harassment policy']);

step('Add employees', async () => {
  // QA2-001: the first day is asked for, never filled in with today (which made everyone a late new hire).
  // Simplify review 2026-12-16 (change 2): no "already working here / new hire" question; the first day decides, and
  // stays optional.
  const empty = await open(owner.context, '/en/app/employees');
  const addForm = 'form[action*="handler=Add"]';
  check(await empty.inputValue(`${addForm} #StartedOn`) === '', 'the first day is filled in before the owner types it');
  check(await empty.locator(`${addForm} input[name=Hire]`).count() === 0, 'the add form still asks "already working here / a new hire"');
  check(await empty.locator(`${addForm} #StartedOn[required]`).count() === 0, 'the first day is required');
  // QT-01: no browser bubble only: the form is sent, and the error is written next to the name, which gets the focus.
  await empty.fill(`${addForm} #Email`, `e2e-check-noname-${suffix}@example.com`);
  await submit(empty, `${addForm} button[type=submit]`);
  check(await empty.locator('[data-added]').count() === 0 && await empty.locator(`${addForm} #FullName-error`).isVisible(),
    `adding someone without a name was not refused next to the name: ${empty.url()}`);
  check(await empty.evaluate(() => document.activeElement?.id === 'FullName' && document.activeElement.getAttribute('aria-invalid') === 'true'),
    'the missing name does not get the focus');
  // Dana already works here and gives an approximate date two months ago; Sam is a new hire who started 3 days ago.
  for (const [person, language, started, isNew] of [[dana, 'fr', daysAgo(60), false], [sam, 'en', daysAgo(3), true]]) {
    const page = await open(owner.context, '/en/app/employees');
    const form = 'form[action*="handler=Add"]';
    await page.fill(`${form} #FullName`, person.name);
    await page.fill(`${form} #Email`, person.email);
    await page.fill(`${form} #JobTitle`, 'Cook');
    await page.selectOption(`${form} #Language`, language);
    await page.fill(`${form} #StartedOn`, started);
    await submit(page, `${form} button[type=submit]`);
    person.id = await addedId(page, person.name);
    if (isNew)
      check(await page.locator(`[data-added="${person.id}"] [data-added-send]`).count() === 1 && await page.locator('[data-send-all]').count() === 0,
        `after adding the new hire ${person.name}, the main button is not "Send for signature"`);
    else
      check(!(await page.locator(`[data-added="${person.id}"]`).innerText()).includes('new hire'), `${person.name}, already working here, is called a new hire`);
  }
  const list = await open(owner.context, '/en/app/employees');
  const text = await list.locator('main').innerText();
  check(text.includes(dana.name) && text.includes(sam.name), 'the employee list does not show both employees');
  // Dana started two months before being added, so not a new hire. Sam is a new hire.
  const danaPage = await open(owner.context, `/en/app/employee/${dana.id}`);
  check((await danaPage.locator('#new-hire').count()) === 0, 'an employee already working here is shown as a new hire');
  const samPage = await open(owner.context, `/en/app/employee/${sam.id}`);
  check((await samPage.locator('#new-hire').count()) === 1, 'an employee who started 3 days ago is not shown as a new hire');
  // NH-11: the page is headed with the person's name, and a new hire's first day under it.
  check(squash(await samPage.locator('h1[data-person-name]').innerText()) === sam.name, "Sam's page is not headed with his name");
  check(squash(await samPage.locator('[data-person-subtitle]').innerText()).startsWith('New hire · first day'), "Sam's page does not say he is a new hire with his first day");
  check(/^0 of \d+ done$/.test(squash(await samPage.locator('#new-hire [data-pack-progress]').innerText())), "Sam's page does not show his pack as 0 done");
  const newHires = await (await open(owner.context, '/en/app')).locator('#new-hires').innerText();
  check(newHires.includes(sam.name) && !newHires.includes(dana.name), `the dashboard new hires are not only Sam: ${newHires}`);
  check(/0 of \d+ done/.test(newHires), `the dashboard line does not show Sam's pack: ${newHires}`);
}, ['Sign up and set up the business']);

step('Your own policy: add, sign list, binder, edit, remove', async () => {
  const list = await open(owner.context, '/en/app/policies');
  await list.click('#own a.btn');
  await list.waitForURL(/\/app\/ownpolicy/);
  await list.fill('#TitleEn', 'Dress code');
  await submit(list, '#own-policy-form button[type=submit]');
  check((await list.locator('.validation-summary-errors li').count()) > 0, 'a title without a text was saved');
  await list.fill('#BodyEn', '## Rules\n- Closed shoes in the kitchen');
  await submit(list, '#own-policy-form button[type=submit]');
  const code = list.url().match(/\/app\/policydocument\/(own-\d+)/)?.[1];
  check(code, `saving the own policy went to ${list.url()}`);
  const shown = await list.locator('main').innerText();
  check(shown.includes('Your own policy') && shown.includes('Closed shoes in the kitchen'), 'the own policy page does not show its text');
  check((await list.locator('form[action*="handler=RequestSignatures"]').count()) === 1, 'the own policy offers no signing links');
  const french = await open(owner.context, `/fr/app/policydocument/${code}`);
  check((await french.locator('main').innerText()).includes('Closed shoes in the kitchen'), 'the French page does not fall back to the English text');
  const binder = await (await fetchAs(owner.context, '/en/app/binder', 'application/pdf')).body();
  check(binder.subarray(0, 5).toString() === '%PDF-', 'the binder with an own policy is not a PDF');
  const edit = await open(owner.context, `/en/app/ownpolicy/${code.slice(4)}`);
  check((await edit.inputValue('#TitleEn')) === 'Dress code', 'the edit page is not filled in');
  await edit.fill('#TitleFr', 'Code vestimentaire');
  await edit.fill('#BodyFr', '- Souliers fermés en cuisine');
  await submit(edit, '#own-policy-form button[type=submit]');
  const frenchAgain = await open(owner.context, `/fr/app/policydocument/${code}`);
  check((await frenchAgain.locator('main').innerText()).includes('Souliers fermés en cuisine'), 'the French text was not saved');
  const remove = await open(owner.context, `/en/app/ownpolicy/${code.slice(4)}`);
  await submit(remove, 'form[action*="handler=Remove"] button[type=submit]');
  await expectAlert(remove);
  check(!(await remove.locator('#own').innerText()).includes('Dress code'), 'the removed policy is still listed');
}, ['Add employees']);

// Roadmap #87: the owner adopts two more policies and emails from one policy's page; each person gets one email with
// one link for everything they have to sign. Dana signs all three from that link, in French, on a 390 px phone:
// "Politique 1 sur 3", the quiz, "Signer et continuer" with her name already typed, then the summary.
step('Ask for signatures; the employee signs three policies from one link on a phone, in French', async () => {
  for (const code of ['ohs_policy', 'violence_policy']) {
    const form = await open(owner.context, `/en/app/policy/${code}`);
    for (const box of await form.locator('#policy-form input:not([type]), #policy-form input[type=text], #policy-form textarea').all())
      if (!(await box.inputValue())) await box.fill((await box.getAttribute('id')) === 'field-alternate_name' ? 'Second Person'
        : (await box.getAttribute('lang')) === 'fr' ? 'Valeur de test' : 'Test value');
    await submit(form, '#policy-form button[formaction*="handler=Adopt"]');
    check(form.url().includes(`/app/policydocument/${code}`), `adopting ${code} went to ${form.url()}`);
  }
  // The owner's pages list each quiz question with its right answer; read them in French, the employee's language.
  const answers = [];
  for (const code of ['harassment_policy', 'ohs_policy', 'violence_policy']) {
    const french = await open(owner.context, `/fr/app/policydocument/${code}`);
    answers.push(...await french.$$eval('details ol li', items => items.map(li => {
      const span = li.querySelector('span');
      return { prompt: li.textContent.replace(span?.textContent ?? '', '').trim(), answer: (span?.textContent ?? '').replace(/^\(|\)$/g, '').split(/:\s*/).slice(1).join(': ').trim() };
    })));
  }
  const before = Date.now();
  const page = await open(owner.context, '/en/app/policydocument/harassment_policy');
  await submit(page, 'form[action*="handler=RequestSignatures"] button[type=submit]');
  check((await expectAlert(page)).startsWith('2 '), 'the page does not say 2 signing links were sent');
  // QA 2026-12-20 (M-01): the page opens on the confirmation, and the "send all" button above the text is gone.
  check(new URL(page.url()).hash === '#signatures', 'after sending, the page does not open on the signatures');
  check(await page.locator('[data-just-requested]').isVisible(), 'the confirmation is not shown');
  check((await page.locator('[data-send-all]').count()) === 0, 'the send-all button still shows right after sending');

  const mail = await mailTo(dana.email, before, /\/fr\/sign\//);
  check(/3 politiques/.test(mail), 'the email does not say there are 3 policies to sign');
  const links = new Set(mail.match(/https?:\/\/[^\s"<>']*\/fr\/sign\/[^\s"<>']*/g));
  check(links.size === 1, `the email has ${links.size} different signing links, not one`);
  const link = [...links][0];

  const phone = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base, viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
  try {
    const sign = await phone.newPage();
    lastPage = sign;
    await sign.goto(link, { waitUntil: 'load' });
    check(await sign.getAttribute('html', 'lang') === 'fr-CA', 'the signing page is not in French');
    // Quality round 1: the person reads a finished document: the filled-in blanks are not tinted.
    check(await sign.locator('[data-signed-document] .policy-field').first().evaluate(e => getComputedStyle(e).backgroundColor) === 'rgba(0, 0, 0, 0)',
      'the filled-in blanks are tinted on the signing page');
    const signingStarted = Date.now();
    for (let n = 1; n <= 3; n++) {
      check(squash(await sign.locator('[data-progress] [data-position]').first().innerText()) === `Politique ${n} sur 3`, `policy ${n}: no "Politique ${n} sur 3"`);
      check(await sign.evaluate(() => document.documentElement.scrollWidth) <= 390, `policy ${n}: the page is wider than the phone`);
      if (n === 1) {
        check(await sign.inputValue('input[name=TypedName]') === '', 'policy 1: the name box is filled in before the person types');
        // NH-01: one wrong answer; the page comes back on the quiz, with the message read first.
        let wrong = false;
        for (const question of await sign.locator('form [id^="q-"]:has(input[type=radio])').all()) {
          const prompt = squash((await question.locator('.fw-semibold').innerText()).replace(/^\d+\.\s*/, ''));
          const right = answers.find(a => squash(a.prompt) === prompt);
          check(right, `no right answer found for "${prompt}"`);
          if (wrong) { await question.getByLabel(right.answer, { exact: true }).check(); continue; }
          for (const radio of await question.locator('input[type=radio]').all()) {
            const label = squash(await sign.locator(`label[for="${await radio.getAttribute('id')}"]`).innerText());
            if (label !== squash(right.answer)) { await radio.check(); wrong = true; break; }
          }
        }
        await sign.check('input[type=checkbox][name=Confirmed]');
        await sign.fill('input[name=TypedName]', dana.name);
        await submit(sign, 'main form button[type=submit]');
        await sign.waitForTimeout(300);
        check(await sign.locator('[data-quiz-error]').isVisible(), 'a wrong answer shows no message on the quiz');
        check(await sign.evaluate(() => !!document.activeElement?.closest('[data-quiz-error], #quiz')), 'a wrong answer does not move the focus to the quiz');
        check(await sign.evaluate(() => { const r = document.getElementById('quiz').getBoundingClientRect(); return r.top < innerHeight && r.bottom > 0; }),
          'a wrong answer does not show the quiz on the phone');
      }
      if (n > 1) {
        check(await sign.locator('[data-just-signed]').count() === 1, `policy ${n}: the policy just signed is not named`);
        check(await sign.inputValue('input[name=TypedName]') === dana.name, `policy ${n}: the name typed before is not filled in`);
        // Roadmap #93: after each signature, the receipt of what was signed so far.
        check(await sign.locator('[data-receipt-so-far] a').count() === 1, `policy ${n}: no receipt to download after the last signature`);
      }
      for (const question of await sign.locator('form [id^="q-"]:has(input[type=radio])').all()) {
        const prompt = squash((await question.locator('.fw-semibold').innerText()).replace(/^\d+\.\s*/, ''));
        const right = answers.find(a => squash(a.prompt) === prompt);
        check(right, `no right answer found for "${prompt}"`);
        await question.getByLabel(right.answer, { exact: true }).check();
      }
      await sign.check('input[type=checkbox][name=Confirmed]');
      await sign.fill('input[name=TypedName]', dana.name);
      const button = squash(await sign.locator('main form button[type=submit]').innerText());
      check(button === (n < 3 ? 'Signer et continuer' : 'Signer'), `policy ${n}: the button reads "${button}"`);
      await submit(sign, 'main form button[type=submit]');
    }
    const done = squash(await sign.locator('[data-all-signed]').innerText());
    check(done.includes('3 politiques') && done.includes(dana.name), `the summary after the third policy reads "${done}"`);
    // Roadmap #93: "Télécharger votre reçu", only this link's signatures, without the IP address; and each exact text.
    const receiptLink = sign.locator('[data-receipt-download]');
    check(await receiptLink.count() === 1 && squash(await receiptLink.innerText()) === 'Télécharger votre reçu (PDF)', 'the last screen offers no receipt');
    const receipt = await fetchAs(phone, new URL(await receiptLink.getAttribute('href'), base).href, 'application/pdf');
    check((await receipt.body()).subarray(0, 5).toString() === '%PDF-', 'the receipt is not a PDF');
    check(/recu-dana-tremblay-\d{8}\.pdf/.test(receipt.headers()['content-disposition'] ?? ''), `the receipt is named "${receipt.headers()['content-disposition']}"`);
    // Roadmap #93, slice 3: each signature also sends the person their receipt by email, the PDF attached ("JVBERi0" is "%PDF-").
    const mailed = await mailTo(dana.email, signingStarted, /filename="recu-dana-tremblay-[a-z0-9-]+-\d{8}\.pdf"[\s\S]*JVBERi0/);
    check(mailed.includes('Gardez ce courriel') && !/\/sign\//.test(mailed), 'the receipt email does not say to keep it, or holds a signing link');
    const texts = sign.locator('[data-receipt-text]');
    check(await texts.count() === 3, `the last screen offers ${await texts.count()} exact texts, not 3`);
    const text = await fetchAs(phone, new URL(await texts.first().getAttribute('href'), base).href, 'text/plain');
    const sha = crypto.createHash('sha256').update(await text.body()).digest('hex');
    check((text.headers()['content-disposition'] ?? '').includes(`signed-text-${sha.slice(0, 8)}.txt`), 'the text file name is not the start of its SHA-256');
    check((await phone.request.get(link.replace(/\/sign\/[^/?#]+/, '/sign/not-a-real-token') + '?handler=Receipt')).status() === 404, 'an unknown link gives a receipt');
  } finally { await phone.close(); }

  await page.reload({ waitUntil: 'load' });
  check(await page.locator(`li:has-text("${dana.name}") .badge.text-bg-success`).count() === 1, 'the owner does not see the signature');
  // QT-06: the count above the text links down to the list; each signature shows the date, the time and how.
  check(await page.locator('[data-signatures-glance] a[href="#signatures"]').count() === 1, 'the policy has no signatures summary above its text');
  const proof = squash(await page.locator(`#employee-${dana.id} [data-proof]`).innerText());
  check(/\d{1,2}:\d{2}/.test(proof) && proof.includes('through the link emailed to'), `Dana's signature on the policy page reads "${proof}"`);

  // QT-02: from the staff list, "3 of 3 policies signed" opens Dana's page at her signatures, each with its proof.
  const staff = await open(owner.context, '/en/app/employees');
  const count = staff.locator(`a[data-signed-count][href*="/app/employee/${dana.id}#signatures"]`);
  check(await count.count() === 1 && squash(await count.innerText()) === '3 of 3 policies signed', 'the staff list does not link "3 of 3 policies signed" to her signatures');
  const person = await open(owner.context, `/en/app/employee/${dana.id}`);
  const rows = person.locator('#signatures [data-policy]');
  check(await rows.count() === 3, `Dana's page lists ${await rows.count()} policies, not 3`);
  for (const row of await rows.all()) {
    check(/\d{1,2}:\d{2}/.test(await row.locator('[data-proof]').innerText()), "a line on Dana's page has no time of signature");
    check((await row.locator('a').first().getAttribute('href')).includes(`#employee-${dana.id}`), "a line on Dana's page does not link to the proof");
  }
  // Roadmap #93: each signed line leads to its certificate, the exact text and the receipt to give the person.
  const firstRow = rows.first();
  for (const kind of ['certificate', 'receipt']) {
    const pdf = await fetchAs(owner.context, await firstRow.locator(`[data-${kind}]`).getAttribute('href'), 'application/pdf');
    check((await pdf.body()).subarray(0, 5).toString() === '%PDF-', `the ${kind} is not a PDF`);
  }
  const signedText = await fetchAs(owner.context, await firstRow.locator('[data-signed-text]').getAttribute('href'), 'text/plain');
  check((await signedText.body())[0] !== 0xEF, 'the signed text starts with a byte order mark');
  const policyPage = await open(owner.context, '/en/app/policydocument/harassment_policy');
  const certificateHref = await policyPage.locator(`#employee-${dana.id} [data-certificate]`).getAttribute('href');
  check(certificateHref?.includes('handler=Certificate'), 'the policy page has no certificate link on the signed line');
  await fetchAs(owner.context, certificateHref, 'application/pdf');
  const forged = certificateHref.replace(/ack=\d+/, 'ack=999999999');
  check((await owner.context.request.get(forged)).status() === 404, 'a signature id of no business of ours gives a certificate');
  const samPage = await open(owner.context, `/en/app/employee/${sam.id}`);
  check((await samPage.locator('#signatures').innerText()).includes('Not signed'), "Sam's page does not say what he has not signed");

  // QT-03: one tap from the dashboard, and in the menu, to a read-only "Who has not signed": Sam with his 3 policies, not Dana.
  const dashboard = await open(owner.context, '/en/app');
  check(squash(await dashboard.locator('[data-signatures-progress]').innerText()).includes('person still to sign'), 'the dashboard does not say how many people still have to sign');
  // QT18-03: the dashboard opens the plain list directly; the Signatures page still links to it.
  await Promise.all([dashboard.waitForURL(/\/app\/unsigned/), dashboard.locator('[data-see-unsigned]').click()]);
  await dashboard.waitForLoadState('load');
  check(await dashboard.locator(`[data-person="${sam.id}"]`).count() === 1 && await dashboard.locator(`[data-person="${dana.id}"]`).count() === 0,
    'Who has not signed does not list only Sam');
  check(await dashboard.locator(`[data-person="${sam.id}"] li`).count() === 3 && await dashboard.locator(`[data-person="${sam.id}"] li`).first().isVisible(),
    "Sam's 3 policies are not shown open");
  check(await dashboard.locator('main input, main button[type=submit]').count() === 0, 'Who has not signed has sending controls');
  check(await dashboard.locator('a[data-send-link][href*="/app/signatures"]').count() === 1, 'Who has not signed does not lead to the sending page');
  check(await dashboard.locator('[data-nav-signatures][href*="/app/signatures"]').count() === 1, 'the menu has no Signatures entry');
  const signaturesPage = await open(owner.context, '/en/app/signatures');
  check(await signaturesPage.locator('[data-print-unsigned][href*="/app/unsigned"]').count() === 1, 'the Signatures page no longer links to Who has not signed');
}, ['Adopt the harassment policy', 'Add employees']);

step('Send the new-hire information', async () => {
  const before = Date.now();
  const page = await open(owner.context, `/en/app/employee/${sam.id}`);
  // Change 3: his page has the one send, "Send for signature". QA pre-pilot m-05: it sends to him in one click (it used
  // to open the signatures page), with the double-click guard, and says so on his page.
  check(await page.locator('button[data-send-for-signature]').count() === 1, "Sam's page has no Send for signature button");
  check(await page.locator('form[action*="handler=SendPack"]').count() === 0, "Sam's page still has a second send");
  await doubleSubmit(page, 'button[data-send-for-signature]');
  check(new URL(page.url()).pathname === `/en/app/employee/${sam.id}`, `Send for signature on Sam's page went to ${page.url()}`);
  const sent = squash(await page.locator('[data-send-result]').innerText());
  check(sent.startsWith(`Sent to ${sam.name}`), `Sam's page says "${sent}" after Send for signature`);
  const mail = await mailTo(sam.email, before, /\/en\/sign\//);
  await sleep(1500);   // the outbox worker has written every email it was given
  check(mailsTo(sam.email, before) === 1, `Sam got ${mailsTo(sam.email, before)} emails for one double click on Send for signature`);
  const firstLink = linkIn(mail, '/en/sign/');
  check(/mlitsd-employment-standards-poster-en/.test(mail.replace(/=\r?\n/g, '')), 'the pack email does not link the poster PDF itself');
  // NH-04: sending the email is not giving the poster; the owner records how, with one tap.
  check(await page.locator('[data-poster-emailed]').count() === 1, 'the page does not say the poster link was emailed');
  check(await page.locator('[data-poster-given]').count() === 1, 'the poster is counted as given because the pack was emailed');

  // Roadmap #103: the link opens Sam's checklist; its first step, his rights, shows the poster through our link,
  // which records the first open.
  const home = await open(owner.context, firstLink);
  check(squash(await home.locator('[data-pack-business]').innerText()) === business, 'the checklist is not titled with the business name');
  check(await home.locator('[data-pack-step="rights"][aria-current="step"] [data-pack-start]').count() === 1, 'the first step of the checklist is not his rights');
  const signPage = await open(owner.context, new URL(await home.locator('[data-pack-start]').getAttribute('href'), base).href);
  const poster = signPage.locator('[data-rights-link]').first();
  check(await poster.count() === 1, 'the new hire\'s signing page does not show the poster');
  const posterHref = new URL(await poster.getAttribute('href'), base).href;
  const opened = await owner.context.request.get(posterHref, { maxRedirects: 0 });
  check(opened.status() === 302 && (opened.headers()['location'] ?? '').includes('ontario.ca'), `the poster link ${posterHref} does not lead to the poster on ontario.ca`);
  await open(owner.context, `/en/app/employee/${sam.id}`);   // open() reuses the tab: back to Sam's page
  check(await page.locator('[data-poster-opened]').count() === 1, `the first open of the poster through ${posterHref} is not shown`);

  // B6: the owner's side says the poster was opened and asks how it was given, not "pack not sent".
  check(await page.locator('[data-step="esa_poster"] [data-poster-to-record]').count() === 1, 'the opened poster still reads as due on the owner side');
  const dashLine = squash(await (await open(owner.context, '/en/app')).locator(`#new-hires [data-new-hire="${sam.id}"]`).innerText());
  check(!dashLine.includes('pack not sent') && dashLine.includes('poster opened on'), `the dashboard line for Sam reads "${dashLine}"`);

  // NH-02: Sam was emailed minutes ago, so he starts unchecked on the signatures page; sent anyway, the old link then
  // names the business and the newer email.
  const signatures = await open(owner.context, '/en/app/signatures');
  check(!(await signatures.isChecked(`#send-${sam.id}`)), 'Sam, emailed minutes ago, starts checked');
  // On a fast machine "minutes ago" can be under a second, inside the double-click guard: wait as a person would.
  await new Promise(resolve => setTimeout(resolve, 2000));
  const again = Date.now();
  await sendForSignature(owner.context, 'en', sam.id);
  await mailTo(sam.email, again, /\/en\/sign\//);
  const old = await open(owner.context, firstLink);
  const replaced = old.locator('[data-link-replaced]');
  check(await replaced.count() === 1 && (await replaced.innerText()).includes(business), 'the replaced link does not say a newer one was emailed by the business');

  await open(owner.context, `/en/app/employee/${sam.id}`);
  await submit(page, '[data-poster-method="email"]');
  check(await page.locator('[data-step="esa_poster"] [data-step-done]').count() === 1, 'recording how the poster was given does not mark it given');
}, ['Adopt the harassment policy', 'Add employees']);

// Roadmap #87, slice D: "Send all unsigned policies to your staff" from the policies list opens "Signatures by person".
// Sam got the new-hire pack minutes ago, so he starts unchecked with the date shown; Kim, just added, is checked.
// The owner checks Sam too: one click sends each of them one email with one link for the three policies.
const kim = { name: 'Kim Nadeau', email: `e2e-check-kim-${suffix}@example.com` };
step('Send all unsigned policies to everyone from Signatures by person', async () => {
  const add = await open(owner.context, '/en/app/employees');
  const form = 'form[action*="handler=Add"]';
  await add.fill(`${form} #FullName`, kim.name);
  await add.fill(`${form} #Email`, kim.email);
  await submit(add, `${form} button[type=submit]`);
  kim.id = await addedId(add, kim.name);

  for (const from of ['/en/app/policies', '/en/app/employees', '/en/app/policydocument/harassment_policy'])
    check(await (await open(owner.context, from)).locator('[data-send-all] a[href*="/app/signatures"]').count() === 1, `${from} has no "Send all unsigned policies" button`);
  // The double-click guard skips links stored (whole seconds) up to about a second before the page was shown; on a fast
  // machine Sam's new-hire email can fall in that second. An owner who checks Sam again does so seconds later at least.
  await new Promise(resolve => setTimeout(resolve, 2000));
  const list = await open(owner.context, '/en/app/policies');
  await Promise.all([list.waitForURL(/\/app\/signatures/), list.locator('[data-send-all] a').click()]);
  await list.waitForLoadState('load');
  check(await list.locator(`#person-${dana.id}`).count() === 0, 'Dana, who signed everything, is listed');
  check(await list.isChecked(`#send-${kim.id}`), 'Kim, never emailed, is not checked');
  check(!(await list.isChecked(`#send-${sam.id}`)), 'Sam, emailed minutes ago, is checked');
  check(await list.locator(`#person-${sam.id} [data-last-emailed]`).count() === 1, "Sam's last email is not shown");
  await list.check(`#send-${sam.id}`);
  const before = Date.now();
  await submit(list, '#send-form button[type=submit]');
  const sentMessage = await expectAlert(list);
  check(sentMessage.startsWith('Sent to 2 people'), 'the page does not say 2 people were sent the policies');
  // Quality round 1: what happens next, and the way back is the dashboard (this page was opened from the policies list).
  check(sentMessage.includes('Each signature will show here and on the dashboard'), `the message after sending reads "${sentMessage}"`);
  check(await list.locator('main a[data-back-dashboard]').count() === 1, 'the signatures page does not lead back to the dashboard');
  for (const person of [kim, sam]) {
    const mail = await mailTo(person.email, before, /\/en\/sign\//);
    // Change 3: Sam is a new hire, so "Send for signature" sends him the new-hire pack (the poster, then his policies).
    if (person === sam) check(/Our policies to read and sign/.test(mail), "the email to Sam, a new hire, is not the new-hire pack");
    else check(/3 policies/.test(mail), `the email to ${person.name} does not list 3 policies`);
    check(new Set(mail.match(/https?:\/\/[^\s"<>']*\/en\/sign\/[^\s"<>']*/g)).size === 1, `the email to ${person.name} has more than one link`);
  }
  // Right after sending, both start unchecked: a second click does not send them the same email again.
  check(!(await list.isChecked(`#send-${kim.id}`)) && !(await list.isChecked(`#send-${sam.id}`)), 'people just emailed are checked again');
}, ['Ask for signatures; the employee signs three policies from one link on a phone, in French', 'Send the new-hire information']);

// Roadmap #87, slice G: reminders. "Signatures by person" says automatic reminders are on (3 and 7 days, tested in
// StaffReminderTests); "Remind" on Kim emails her a reminder with a new link, which ends the link sent before. Kim
// opens that old link: it has expired and offers "Ask for a new link", which emails a new one to her address and
// says the same thing as for anyone. The owner turns automatic reminders off on the business page, then on again.
step('Remind one person, and an expired link asks for a new one', async () => {
  const firstLink = linkIn(await mailTo(kim.email, 0, /\/en\/sign\//), '/en/sign/');
  let page = await open(owner.context, '/en/app/signatures');
  check((await page.locator('[data-staff-reminders]').innerText()).includes('3 days and 7 days'), 'the page does not say automatic reminders are on');
  let before = Date.now();
  await submit(page, `#person-${kim.id} [data-remind]`);
  check((await expectAlert(page)).includes(`Reminder sent to ${kim.name}`), 'the page does not say the reminder was sent');
  const reminder = await mailTo(kim.email, before, /you still have 3 policies to read and sign/);
  check(reminder.includes('asked Complice to send you this reminder'), 'the reminder does not say who asked for it');
  linkIn(reminder, '/en/sign/');

  const expired = await open(employeeBrowser, firstLink);
  check(await expired.locator('[data-renew]').count() === 1, 'the expired link does not offer to ask for a new one');
  before = Date.now();
  await submit(expired, '[data-renew] button[type=submit]');
  const answer = squash(await expired.locator('[data-renewed]').innerText());
  check(answer.startsWith('If we have your email address, a new link is on its way.'), `the answer reads "${answer}"`);
  check(await expired.locator('[data-renew]').count() === 0, 'the page still offers to ask again');
  const renewed = linkIn(await mailTo(kim.email, before, /Here is the new link you asked for/), '/en/sign/');
  check(renewed !== firstLink, 'the new link is the old one');
  kim.lastLink = renewed;   // quality loop round 1: opened again once the business is closed
  const sign = await open(employeeBrowser, renewed);
  check(squash(await sign.locator('[data-progress] [data-position]').first().innerText()) === 'Policy 1 of 3', 'the new link does not open the first of the 3 policies');

  const settings = await open(owner.context, '/en/app/business');
  await submit(settings, '[data-staff-reminders-toggle]');
  check((await expectAlert(settings)).includes('off'), 'turning automatic reminders off is not confirmed');
  page = await open(owner.context, '/en/app/signatures');
  check((await page.locator('[data-staff-reminders]').innerText()).includes('are off'), 'the page does not say automatic reminders are off');
  await submit(await open(owner.context, '/en/app/business'), '[data-staff-reminders-toggle]');
}, ['Send all unsigned policies to everyone from Signatures by person']);

// QA-002: staff without an email address. The owner shows one person's link (to text, or as a QR code), records a
// signature on paper with and without the signed sheet, and prints a sign-off sheet.
step('Staff without email: copy link, QR code, paper signature', async () => {
  const noEmail = [{ name: 'Marc-André Gagné', language: 'fr' }, { name: 'Lina Roy', language: 'en' }];
  for (const person of noEmail) {
    const page = await open(owner.context, '/en/app/employees');
    const form = 'form[action*="handler=Add"]';
    await page.fill(`${form} #FullName`, person.name);
    await page.selectOption(`${form} #Language`, person.language);
    await page.fill(`${form} #StartedOn`, '2024-05-01');
    await submit(page, `${form} button[type=submit]`);
    person.id = await addedId(page, person.name);
  }
  const [marc, lina] = noEmail;
  const policyUrl = '/en/app/policydocument/harassment_policy';

  // The employee page points to each policy to sign, instead of a dead end.
  const employee = await open(owner.context, `/en/app/employee/${marc.id}`);
  check(await employee.locator(`[data-no-email-ways] a[href*="/app/policydocument/harassment_policy#employee-${marc.id}"]`).count() === 1,
    'the employee page without an email does not lead to the policy to sign');

  // A link to copy, with its QR code; it opens the signing page in French, Marc's language.
  let page = await open(owner.context, policyUrl);
  await page.locator(`#employee-${marc.id} summary`).click();
  await submit(page, `#employee-${marc.id} form[action*="handler=Link"] button[type=submit]`);
  const box = page.locator(`#employee-${marc.id} [data-signing-link]`);
  check(await box.count() === 1, 'no signing link shown after "Show the link and QR code"');
  check((await box.locator('img.signing-qr').getAttribute('src'))?.startsWith('data:image/png;base64,'), 'the QR code is not rendered');
  check(await box.locator('button[data-copy]').count() === 1, 'no copy button next to the link');
  const link = await box.locator('#signing-link-url').inputValue();
  check(link.includes('/fr/sign/'), `the link to copy is ${link}`);
  // QA2-009: nothing was sent, so the line says the link was created, not that a request went out.
  page = await open(owner.context, policyUrl);
  const marcLine = await page.locator(`#employee-${marc.id}`).innerText();
  check(marcLine.includes('link created on') && !marcLine.includes('asked on'), `Marc's line after showing his link: ${marcLine}`);
  const sign = await open(employeeBrowser, link);
  check(await sign.locator('input[name=TypedName]').count() === 1, 'the copied link does not open the signing form');

  // QA2-017: the employee page's link to the policy opens Marc's "Other ways to sign" at once.
  const fromEmployee = await open(owner.context, `/en/app/employee/${marc.id}`);
  await Promise.all([fromEmployee.waitForURL(/policydocument/), fromEmployee.locator(`[data-no-email-ways] a[href*="#employee-${marc.id}"]`).first().click()]);
  await fromEmployee.waitForLoadState('load');
  check(await fromEmployee.locator(`#employee-${marc.id} details[open]`).count() === 1, 'the link from the employee page leaves "Other ways to sign" closed');

  // Paper, with the photographed sheet (Marc) and without (Lina).
  for (const [person, sheet] of [[marc, png], [lina, null]]) {
    page = await open(owner.context, policyUrl);
    const item = page.locator(`#employee-${person.id}`);
    await item.locator('summary').click();
    check((await item.locator(`#signed-on-hint-${person.id}`).innerText()).includes('the day this version was adopted'), 'the paper date does not say which dates it takes');   // QT-15
    await item.locator('input[name=SignedOn]').fill(today);
    if (sheet) await item.locator('input[name=SignedSheet]').setInputFiles({ name: 'sheet.png', mimeType: 'image/png', buffer: sheet });
    await submit(page, `#employee-${person.id} form[data-paper-form] button[type=submit]`);
    const paperSaved = await expectAlert(page);
    check(paperSaved.includes(person.name), `no confirmation for ${person.name}'s paper signature`);
    check(paperSaved.includes('a copy of the signed sheet'), `the confirmation does not say to give ${person.name} a copy: ${paperSaved}`);   // roadmap #93
    const after = page.locator(`#employee-${person.id}`);
    check(await after.locator('[data-paper-signature]').count() === 1, `${person.name} is not shown as signed on paper`);
    // QA2-003: "recorded on" the date; a name only when the account has one, never the sign-in email.
    const recorded = await after.innerText();
    check(/recorded (by .+ )?on /.test(recorded) && !recorded.includes('@'), `${person.name}'s paper signature does not say when it was recorded, or shows an email: ${recorded}`);
    const sheetLink = after.locator('a[href*="handler=Sheet"]');
    check(await sheetLink.count() === (sheet ? 1 : 0), `${person.name}: the signed sheet link is ${sheet ? 'missing' : 'shown without a file'}`);
    if (sheet) await fetchAs(owner.context, await sheetLink.getAttribute('href'), 'image/png');
    // Roadmap #93: a paper signature has its certificate too.
    await fetchAs(owner.context, await after.locator('[data-certificate]').getAttribute('href'), 'application/pdf');
  }
  // Staff without email: the person's page offers to print their receipt or show it on screen.
  const marcPage = await open(owner.context, `/en/app/employee/${marc.id}`);
  check(await marcPage.locator('[data-receipt-hint]').count() === 1, "Marc's page does not offer his receipt");
  await fetchAs(owner.context, await marcPage.locator('[data-receipt]').first().getAttribute('href'), 'application/pdf');

  // A printable sign-off sheet: the policy, and a line for those who have not signed yet.
  const sheet = await open(owner.context, '/en/app/signoffsheet/harassment_policy');
  const text = await sheet.locator('[data-sign-off-sheet]').innerText();
  check(text.includes('By signing below') && text.includes(sam.name), 'the sign-off sheet misses its statement or the unsigned employee');
  check(text.includes('read the document'), 'the sign-off sheet does not say "the document" (QA2-005)');
  check(!text.includes(marc.name), 'the sign-off sheet lists someone who already signed');
  const binder = await (await fetchAs(owner.context, '/en/app/binder', 'application/pdf')).body();
  check(binder.subarray(0, 5).toString() === '%PDF-', 'the binder with paper signatures is not a PDF');
}, ['Adopt the harassment policy', 'Add employees']);

// Roadmap #87, slice F: an employee without email gets one link and QR code for all three policies, one printed
// sheet (the three policies, then one page to initial and sign, in French, his language), recorded in one action.
step('Staff without email, per person: one QR code, one sheet, recorded once', async () => {
  const noah = { name: 'Noah Côté', language: 'fr' };
  const add = await open(owner.context, '/en/app/employees');
  const form = 'form[action*="handler=Add"]';
  await add.fill(`${form} #FullName`, noah.name);
  await add.selectOption(`${form} #Language`, noah.language);
  await submit(add, `${form} button[type=submit]`);
  noah.id = await addedId(add, noah.name);

  // From his own page: one link for every policy, with its QR code, never kept in a cache.
  const employee = await open(owner.context, `/en/app/employee/${noah.id}`);
  check((await employee.locator('[data-no-email-ways] [data-show-link]').innerText()).includes('3 policies'), 'the employee page does not offer one link for the 3 policies');
  const shown = await submit(employee, '[data-no-email-ways] [data-show-link]');
  check((shown.headers()['cache-control'] ?? '').includes('no-store'), 'the page with the link can be cached');
  check((await employee.locator('[data-signing-link] img.signing-qr').getAttribute('src'))?.startsWith('data:image/png;base64,'), 'no QR code on the employee page');
  const link = await employee.locator('#signing-link-url').inputValue();
  check(link.includes('/fr/sign/'), `the link is ${link}`);
  const sign = await open(employeeBrowser, link);
  check(squash(await sign.locator('[data-progress] [data-position]').first().innerText()) === 'Politique 1 sur 3', 'the link does not open the first of the 3 policies');

  // The same from Signatures by person.
  let page = await open(owner.context, '/en/app/signatures');
  const row = `#person-${noah.id}`;
  await submit(page, `${row} [data-show-link]`);
  check(await page.locator(`${row} [data-signing-link] img.signing-qr`).count() === 1, 'no QR code on Signatures by person');

  // One printed document: the three policies in French, then one sheet with a line and a fingerprint per policy.
  page = await open(owner.context, '/en/app/signatures');
  const sheetUrl = await page.locator(`${row} [data-print-sheet]`).getAttribute('href');
  check(sheetUrl === `/fr/app/signoffsheet/person/${noah.id}`, `the sheet is ${sheetUrl}, not in Noah's language`);
  const sheet = await open(owner.context, sheetUrl);
  check(await sheet.locator('[data-sheet-policy]').count() === 3, 'the sheet does not print the 3 policies');
  const sheetText = await sheet.locator('[data-sign-off-sheet]').innerText();
  check(sheetText.includes('En inscrivant mes initiales') && sheetText.includes(noah.name), 'the sheet misses its statement or the name');
  const fingerprints = await sheet.locator('[data-sign-off-sheet] code').allInnerTexts();
  check(fingerprints.length === 3 && fingerprints.every(f => /^[0-9a-f]{8}$/.test(f.trim())), `the fingerprints are ${fingerprints}`);
  const printed = await sheet.pdf({ format: 'Letter' });
  check(printed.subarray(0, 5).toString() === '%PDF-', 'the sheet does not print to PDF');

  // Recorded once: three ticks, the date, the photo of the signed sheet.
  page = await open(owner.context, '/en/app/signatures');
  await page.locator(`${row} [data-record-sheet] summary`).click();
  const boxes = page.locator(`${row} [data-sheet-form] input[name=Initialled]`);
  check(await boxes.count() === 3, 'the record form does not list the 3 policies');
  for (const box of await boxes.all()) check(await box.isChecked(), 'a policy is not ticked by default');
  check((await page.locator(`${row} [data-sheet-form]`).innerText()).includes(fingerprints[0].trim()),
    'the record form does not show the fingerprint printed on the sheet');
  await page.locator(`${row} [data-sheet-form] input[name=SignedSheet]`).setInputFiles({ name: 'sheet.png', mimeType: 'image/png', buffer: png });
  await submit(page, `${row} [data-sheet-form] button[type=submit]`);
  const saved = await expectAlert(page);
  check(saved.includes(noah.name) && saved.includes('3 policies') && saved.includes('a copy of the signed sheet'), `the confirmation reads "${saved}"`);
  check(await page.locator(row).count() === 0, 'Noah is still listed after his sheet was recorded');
  const policy = await open(owner.context, '/en/app/policydocument/ohs_policy');
  check(await policy.locator(`#employee-${noah.id} [data-paper-signature]`).count() === 1, 'the policy does not show the paper signature');
  check(await policy.locator(`#employee-${noah.id} [data-remove-sheet]`).count() === 1, 'the policy does not offer to remove the whole sheet');
}, ['Ask for signatures; the employee signs three policies from one link on a phone, in French']);

// Roadmap #102: contracts signed like policies. A small PDF made here (two pages, Helvetica, so the viewer also needs
// the bundled standard fonts), uploaded by the owner for Dana and Sam; refusals for a Word file and a file that is not
// a PDF; Dana initials every page and signs with a drawn signature on a phone, in French; the owner countersigns on a
// desktop; the final signed copy has one more page than the original, whose fingerprint never changes; both parties
// get it by email. Sam signs with typed initials and a typed name from a link shown to the owner.
function contractPdf(pages) {
  const objects = [];
  const add = body => { objects.push(body); return objects.length; };
  const catalog = add(null), tree = add(null), font = add('<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>');
  const kids = [];
  for (let i = 1; i <= pages; i++) {
    const text = `BT /F1 18 Tf 72 700 Td (E2E contract page ${i} of ${pages}) Tj 0 -30 Td /F1 11 Tf (Terms for the check only.) Tj ET`;
    const content = add(`<</Length ${text.length}>>\nstream\n${text}\nendstream`);
    kids.push(add(`<</Type/Page/Parent ${tree} 0 R/MediaBox[0 0 612 792]/Resources<</Font<</F1 ${font} 0 R>>>>/Contents ${content} 0 R>>`));
  }
  objects[catalog - 1] = `<</Type/Catalog/Pages ${tree} 0 R>>`;
  objects[tree - 1] = `<</Type/Pages/Kids[${kids.map(k => `${k} 0 R`).join(' ')}]/Count ${pages}>>`;
  let out = '%PDF-1.4\n';
  const offsets = objects.map((body, i) => { const at = out.length; out += `${i + 1} 0 obj\n${body}\nendobj\n`; return at; });
  const xref = out.length;
  out += `xref\n0 ${objects.length + 1}\n0000000000 65535 f \n` + offsets.map(o => `${String(o).padStart(10, '0')} 00000 n \n`).join('');
  out += `trailer\n<</Size ${objects.length + 1}/Root ${catalog} 0 R>>\nstartxref\n${xref}\n%%EOF\n`;
  return Buffer.from(out, 'latin1');
}
const contractFile = contractPdf(2);
const contractHash = crypto.createHash('sha256').update(contractFile).digest('hex');
const contract = { title: `E2E contract ${suffix}` };

// Draws on a canvas with the mouse: points are fractions of its width and height.
async function drawOn(page, canvas, strokes) {
  const target = page.locator(canvas);
  await target.scrollIntoViewIfNeeded();
  const box = await target.boundingBox();
  for (const stroke of strokes) {
    await page.mouse.move(box.x + stroke[0][0] * box.width, box.y + stroke[0][1] * box.height);
    await page.mouse.down();
    for (const [x, y] of stroke.slice(1)) await page.mouse.move(box.x + x * box.width, box.y + y * box.height, { steps: 6 });
    await page.mouse.up();
  }
}
const initialsStroke = [[[0.2, 0.7], [0.3, 0.2], [0.4, 0.7]], [[0.55, 0.2], [0.6, 0.7], [0.8, 0.3]]];
const signatureStroke = [[[0.08, 0.7], [0.2, 0.3], [0.3, 0.75], [0.45, 0.25], [0.6, 0.7], [0.75, 0.3], [0.9, 0.6]]];

// The pages, fingerprint and text of a PDF, read in the page with the site's own PDF.js.
async function pdfFacts(page, url) {
  return page.evaluate(async url => {
    const pdfjs = await import('/lib/pdfjs/pdf.min.mjs');
    pdfjs.GlobalWorkerOptions.workerSrc = '/lib/pdfjs/pdf.worker.min.mjs';
    const response = await fetch(url, { credentials: 'same-origin' });
    const data = new Uint8Array(await response.arrayBuffer());
    const hash = [...new Uint8Array(await crypto.subtle.digest('SHA-256', data))].map(b => b.toString(16).padStart(2, '0')).join('');
    const pdf = await pdfjs.getDocument({ data: data.slice(), isEvalSupported: false }).promise;
    const texts = [];
    for (let i = 1; i <= pdf.numPages; i++) texts.push((await (await pdf.getPage(i)).getTextContent()).items.map(x => x.str).join(' '));
    const images = (await (await pdf.getPage(pdf.numPages)).getOperatorList()).fnArray.filter(f => f === pdfjs.OPS.paintImageXObject).length;
    return { status: response.status, type: response.headers.get('content-type'), pages: pdf.numPages, hash, texts, images };
  }, url);
}

// Initials every page and signs: drawn or typed. Returns the page after the form was sent.
async function initialAndSign(page, { typed = false, name, confirmLabel }) {
  await page.locator('[data-page="1"][data-rendered="1"] canvas').waitFor({ timeout: 20000 });
  if (typed) {
    await page.check('#initials-typed');
    await page.fill('#initials-text', 'S.L.');
  } else {
    // An empty pad is refused at once, with a message.
    await page.click('[data-initials-ready]');
    check((await page.locator('[data-initials-error]').innerText()).trim().length > 0, 'empty initials were not refused');
    await drawOn(page, 'canvas[data-pad=initials]', initialsStroke);
  }
  await page.click('[data-initials-ready]');
  await page.locator('[data-initials-preview]:not([hidden])').waitFor();
  const count = await page.locator('[data-page]').count();
  for (let i = 1; i <= count; i++) {
    const foot = page.locator(`[data-page="${i}"] [data-page-foot]`);
    await foot.scrollIntoViewIfNeeded();
    const button = page.locator(`[data-initial-page="${i}"]`);
    await button.waitFor({ state: 'visible' });
    await page.waitForFunction(i => !document.querySelector(`[data-initial-page="${i}"]`).disabled, i);
    await button.click();
    await page.locator(`[data-page="${i}"] [data-initialled-note]:not([hidden])`).waitFor();
  }
  const form = page.locator('[data-sign-form]');
  check(await form.locator('[data-sign-submit]').isEnabled(), 'signing is not offered once every page has initials');
  if (typed) await page.check('#signature-typed');
  else {
    // A dot is not a signature: refused by the server with a message, the pages keep their initials.
    await drawOn(page, 'canvas[data-pad=signature]', [[[0.5, 0.5], [0.51, 0.51]]]);
    await page.check('#contract-confirm');
    await page.fill('#contract-name', name);
    await submit(page, '[data-sign-submit]');
    check((await page.locator('[data-signature-error]').innerText()).trim().length > 0, `a dot was accepted as a signature on ${page.url()}`);
    check(await page.locator('[data-initialled-note]:not([hidden])').count() === count, 'the initials were lost after a refused signature');
    await drawOn(page, 'canvas[data-pad=signature]', signatureStroke);
    // Roadmap #115: the site restarts just as the person signs: nothing is sent, the drawing and the name stay.
    await page.check('#contract-confirm');
    await page.fill('#contract-name', name);
    const drawing = () => page.locator('canvas[data-pad=signature]').evaluate(c => c.toDataURL());
    const before = await drawing();
    await whileRestarting(page, '[data-sign-submit]');
    check(await drawing() === before, 'the drawn signature changed while the site was restarting');
    check(await page.inputValue('#contract-name') === name, 'the typed name was lost while the site was restarting');
    await page.click('[data-deploy-close]');
  }
  check(squash(await page.locator('label[for=contract-confirm]').innerText()) === confirmLabel, `the confirmation reads "${await page.locator('label[for=contract-confirm]').innerText()}"`);
  await page.check('#contract-confirm');
  await page.fill('#contract-name', name);
  await submit(page, '[data-sign-submit]');
  return page;
}

step('Contracts: upload refusals, then a contract for two people', async () => {
  const page = await open(owner.context, '/en/app/contracts');
  check((await page.locator('[data-own-document]').innerText()).includes('Complice does not review or comment on its content'), 'the contracts page does not say Complice does not review the content');
  const form = '[data-contract-upload]';
  const tries = [
    [{ name: 'contract.docx', mimeType: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', buffer: Buffer.from('PK\u0003\u0004word/document.xml') }, 'Save it as PDF in Word (File, Save as, PDF) and import the PDF'],
    [{ name: 'contract.pdf', mimeType: 'application/pdf', buffer: Buffer.from('Not a PDF at all, just text.') }, 'not a PDF'],
  ];
  for (const [file, message] of tries) {
    await page.fill(`${form} #Title`, contract.title);
    await page.setInputFiles(`${form} #Pdf`, file);
    await page.check(`${form} input[name=EmployeeIds][value="${dana.id}"]`);
    await submit(page, `${form} button[type=submit]`);
    const error = await page.locator('[data-upload-error]').innerText();
    check(error.includes(message), `${file.name} was not refused with "${message}": ${error}`);
  }
  // Quality loop round 1: a file over 10 MB is refused in the page before it is sent (above about 28 MB the server
  // could not even read the form and answered "Something went wrong").
  await page.setInputFiles(`${form} #Pdf`, { name: 'scan.pdf', mimeType: 'application/pdf', buffer: Buffer.alloc(10 * 1024 * 1024 + 1, 0x20) });
  await page.locator(`${form} button[type=submit]`).click();
  await sleep(300);
  check(new URL(page.url()).pathname === '/en/app/contracts', `a file over 10 MB was sent (now on ${page.url()})`);
  const tooLarge = page.locator(`${form} [data-file-too-large]`);
  check(await tooLarge.isVisible() && (await tooLarge.innerText()).includes('over 10 MB'), 'a file over 10 MB is not refused in the page');
  await page.fill(`${form} #Title`, contract.title);
  await page.fill(`${form} #Description`, 'Employment contract, check only.');
  await page.setInputFiles(`${form} #Pdf`, { name: 'contract.pdf', mimeType: 'application/pdf', buffer: contractFile });
  for (const person of [dana, sam]) await page.check(`${form} input[name=EmployeeIds][value="${person.id}"]`);
  await submit(page, `${form} button[type=submit]`);
  check(/\/app\/contract\/\d+$/.test(new URL(page.url()).pathname), `the upload went to ${page.url()}`);
  contract.url = new URL(page.url()).pathname;
  check((await page.locator('[data-original-hash]').innerText()).trim() === contractHash, 'the fingerprint shown is not the SHA-256 of the file uploaded');
  const original = await fetchAs(owner.context, `${contract.url}?handler=File`, 'application/pdf');
  check(crypto.createHash('sha256').update(await original.body()).digest('hex') === contractHash, 'the original downloaded is not the file uploaded');
  check(squash(await page.locator('[data-contract-copies]').innerText()).includes(`Waiting for ${dana.name}`), 'the copies do not say they wait for Dana');
  // The list says 0 of 2, and Contracts is in the Documents menu.
  const list = await open(owner.context, '/en/app/contracts');
  check(squash(await list.locator('[data-contract-list]').innerText()).includes('0 of 2 signed by all parties'), 'the list does not say 0 of 2 signed');
}, ['Add employees']);

step('Contracts: Dana initials every page and signs on a phone, in French', async () => {
  const before = Date.now();
  const page = await open(owner.context, contract.url);
  await submit(page, '[data-send-links] button[type=submit]');
  check((await expectAlert(page)).includes('Links sent by email: 2'), 'the links were not sent to Dana and Sam');
  const mail = await mailTo(dana.email, before, /\/contract/);
  check(mail.includes('vous demande de lire et de signer') && mail.includes(contract.title), 'the email to Dana is not the French contract email');
  dana.contractLink = linkIn(mail, '/fr/sign/').replace(/&amp;/g, '&');
  check(dana.contractLink.endsWith('/contract'), `the link in the email is ${dana.contractLink}`);

  const phone = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base, viewport: { width: 390, height: 844 }, hasTouch: true });
  try {
    const sign = await phone.newPage();
    lastPage = sign;
    await sign.goto(dana.contractLink);
    check((await sign.locator('h1').innerText()).includes('Lire et signer un contrat'), 'the signing page is not in French');
    await sign.locator('[data-page="2"][data-rendered="1"] canvas').waitFor({ timeout: 20000 });
    check(await sign.evaluate(() => document.documentElement.scrollWidth <= 392), 'the contract page scrolls sideways at 390 px');
    const canvasWidth = await sign.locator('[data-page="1"] canvas').evaluate(c => c.getBoundingClientRect().width);
    check(canvasWidth >= 300, `the PDF page is ${canvasWidth} px wide on the phone`);
    check(squash(await sign.locator('[data-initial-page="1"]').innerText()) === "J'appose mes initiales sur cette page", 'the initial button is not in French');
    await initialAndSign(sign, { name: dana.name, confirmLabel: "J'ai lu ce document et je le signe." });
    check(await sign.locator('[data-contract-signed]').count() === 1, `Dana's signature was not recorded: ${sign.url()}`);
    // Her copy so far: the original's pages with her initials, and the certificate page; the original is unchanged.
    const copy = await pdfFacts(sign, `${new URL(dana.contractLink).pathname}?handler=Copy`);
    check(copy.status === 200 && copy.pages === 3, `Dana's copy has ${copy.pages} pages (status ${copy.status})`);
    check(copy.texts[2].includes(contractHash) && copy.texts[2].includes(dana.name), 'the certificate page does not cite the original fingerprint and Dana');
    check(copy.texts[0].includes('E2E contract page 1 of 2'), 'the first page of the copy is not the original page');
    check(copy.images >= 1, 'the certificate page has no drawn signature');
  } finally { await phone.close(); }

  const list = await open(owner.context, contract.url);
  check(squash(await list.locator(`[data-copy-status="WaitingForEmployer"]`).innerText()).includes('Waiting for your countersignature'), 'the owner does not see "waiting for your countersignature"');
  check(await list.locator('[data-person-mark]').count() === 1, "the owner does not see Dana's drawn signature");
}, ['Contracts: upload refusals, then a contract for two people']);

step('Contracts: the owner countersigns; the final copy goes to both parties', async () => {
  const before = Date.now();
  let page = await open(owner.context, contract.url);
  await submit(page, '[data-copy-status="WaitingForEmployer"] [data-countersign]');
  check(page.url().includes('/app/contractsign/'), `Countersign went to ${page.url()}`);
  page = await initialAndSign(page, { name: 'Owner Check', confirmLabel: 'I have read this document and I sign it.' });
  check((await expectAlert(page)).includes('Countersigned'), 'no confirmation after the countersignature');
  const done = page.locator('[data-copy-status="Signed"]');
  check(await done.count() === 1 && squash(await done.innerText()).includes('Signed by all'), 'the copy is not "signed by all"');
  const signedHash = (await done.locator('[data-signed-hash]').innerText()).trim();
  const href = await done.locator('[data-download-copy]').getAttribute('href');
  const final = await pdfFacts(page, href);
  check(final.pages === 3 && final.hash === signedHash, `the final copy has ${final.pages} pages, fingerprint ${final.hash} (shown ${signedHash})`);
  check(final.texts[2].includes(contractHash) && final.texts[2].includes('Owner Check') && final.texts[2].includes(dana.name), 'the certificate does not name both parties and the original');
  const original = await fetchAs(owner.context, `${contract.url}?handler=File`, 'application/pdf');
  check(crypto.createHash('sha256').update(await original.body()).digest('hex') === contractHash, 'the original changed after signing');
  // The signed copy, attached, to Dana (French) and the owner, and to nobody else.
  const danaMail = await mailTo(dana.email, before, /Gardez cette copie/);
  check(/Content-Disposition: attachment/i.test(danaMail) && danaMail.includes('.pdf'), 'the signed copy is not attached to the email to Dana');
  const ownerMail = await mailTo(owner.email, before, /Keep this copy: it is your signed contract\./);
  check(/Content-Disposition: attachment/i.test(ownerMail), 'the signed copy is not attached to the email to the owner');
  const copies = fs.readdirSync(mailFolder).filter(f => f.endsWith('.eml')).map(f => path.join(mailFolder, f))
    .filter(f => fs.statSync(f).mtimeMs >= before - 1000).map(f => fs.readFileSync(f, 'utf8'))
    .filter(m => /Keep this copy|Gardez cette copie/.test(m)).map(m => m.match(/^To: (.*)$/mi)?.[1].trim());
  check(copies.length === 2 && copies.includes(dana.email) && copies.includes(owner.email), `the signed copy went to: ${copies.join(', ')}`);
  // Dana's link still downloads her final copy.
  const phone = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base });
  try {
    const sign = await phone.newPage();
    await sign.goto(dana.contractLink);
    check((await sign.locator('[data-contract-status]').innerText()).includes('Toutes les parties ont signé'), 'Dana\'s page does not say every party signed');
    const hers = await pdfFacts(sign, await sign.locator('[data-download-copy]').getAttribute('href'));
    check(hers.hash === signedHash, 'Dana does not download the same final copy');
  } finally { await phone.close(); }
}, ['Contracts: Dana initials every page and signs on a phone, in French']);

step('Contracts: typed initials and name from a shown link; binder section', async () => {
  let page = await open(owner.context, contract.url);
  await submit(page, `[data-copy] form[action*="handler=Link"] button[type=submit]`);
  const link = await page.locator('#signing-link-url').inputValue();
  check(/\/en\/sign\/[^/]+\/contract$/.test(link), `the link shown is ${link}`);
  const other = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base });
  try {
    const sign = await other.newPage();
    lastPage = sign;
    await sign.goto(link);
    await initialAndSign(sign, { typed: true, name: sam.name, confirmLabel: 'I have read this document and I sign it.' });
    check(await sign.locator('[data-contract-signed]').count() === 1, 'Sam\'s typed signature was not recorded');
  } finally { await other.close(); }
  page = await open(owner.context, contract.url);
  check(await page.locator('[data-copy-status="WaitingForEmployer"]').count() === 1, 'Sam\'s copy does not wait for the countersignature');
  const binder = await fetchAs(owner.context, '/en/app/binder', 'application/pdf');
  check((await binder.body()).length > 1000, 'the binder did not download');
  const person = await open(owner.context, `/en/app/employee/${dana.id}`);
  check(squash(await person.locator('[data-person-contracts]').innerText()).includes(contract.title), 'Dana\'s page does not list the contract');
}, ['Contracts: the owner countersigns; the final copy goes to both parties']);

step('Québec: contracts in French on the Québec site', async () => {
  const page = await open(quebecOwner.context, '/fr/app/contracts');
  check((await page.locator('h1').innerText()).includes('Contrats'), 'the Québec contracts page is not in French');
  check((await page.locator('[data-own-document]').innerText()).includes("Complice n'en examine pas le contenu"), 'the Québec page does not say Complice does not review the content');
  check(new URL(page.url()).hostname === 'quebec.dev.localhost', `the Québec contracts page is on ${page.url()}`);
  await page.click('#documents-menu').catch(() => {});   // the folded menu on narrow windows
  check(await page.locator('[data-nav-contracts]').count() === 1, 'Contracts is not in the menu');
}, ['Québec site: French first, Québec rules and sign-up']);

step('Mark an obligation done, and a program Complice does not provide', async () => {
  const page = await open(owner.context, '/en/app/obligation/wsib_registration');
  await page.fill('input[name=CompletedOn]', today);
  await page.fill('textarea[name=Note]', 'Account 1234567');
  await submit(page, 'form[action*="handler=Done"] button[type=submit]');
  await expectAlert(page);

  // Legal review 2026-12-19 (A1): a program line says Complice does not provide it, offers no template, and is marked by hand.
  for (const language of ['fr', 'en']) {
    await page.goto(`/${language}/app/obligation/violence_program`);
    check(await page.locator('[data-program-not-provided]').count() === 1, `the ${language} program page does not say that Complice does not provide it`);
    check(await page.locator('main a[href*="/app/policy/"]').count() === 0, 'the program page offers a policy template');
    check(await page.locator('form[action*="handler=Undo"]').count() === 0, 'the program is done before the owner marked it');
  }
  await page.fill('input[name=CompletedOn]', today);
  await submit(page, 'form[action*="handler=Done"] button[type=submit]');
  await expectAlert(page);
  check(await page.locator('form[action*="handler=Undo"]').count() === 1, 'the program was not marked done');
}, ['Sign up and set up the business']);

// Roadmap #95: pick the course once, tick everyone who attended, save. The date is today and the expiry comes from the
// course; provider and certificate wait under "Add details (optional)". Opened from an employee's page, they are ticked.
step('Record training with a certificate', async () => {
  const fromEmployee = await open(owner.context, `/en/app/employee/${dana.id}`);
  await Promise.all([fromEmployee.waitForNavigation({ waitUntil: 'load' }), fromEmployee.locator('a[href*="/app/training"][href*="employeeIds="]').click()]);
  const form = '#add-training';
  const ticked = await fromEmployee.locator(`${form} input[name=EmployeeIds]:checked`).evaluateAll(boxes => boxes.map(b => b.value));
  check(ticked.length === 1 && ticked[0] === String(dana.id), `opened from Dana's page, the form ticks ${ticked.join(', ') || 'nobody'}`);

  const page = await open(owner.context, '/en/app/training');
  check(await page.inputValue(`${form} input[name=CompletedOn]`) === today, 'the date done is not today by default');
  check(!(await page.locator(`${form} details`).evaluate(d => d.open)), 'the optional details are open before they are asked for');
  const withValidity = page.locator(`${form} input[name=TrainingCode][data-valid-months]:not([data-valid-months=""])`);
  const expires = await withValidity.count() > 0;
  await (expires ? withValidity : page.locator(`${form} input[name=TrainingCode]`)).first().check();
  if (expires) {
    const preview = page.locator(`${form} [data-expiry-preview]`);
    check(await preview.isVisible() && (await preview.innerText()).includes('Expires on'), 'the expiry does not fill itself from the course');
  }

  const all = page.locator(`${form} [data-check-all]`);
  const boxes = page.locator(`${form} input[name=EmployeeIds]`);
  await all.check();
  check(await boxes.evaluateAll(b => b.every(x => x.checked)), '"Select all" did not tick everyone');
  await all.uncheck();
  check(await boxes.evaluateAll(b => b.every(x => !x.checked)), 'unticking "Select all" left people ticked');
  await page.check(`${form} input[name=EmployeeIds][value="${dana.id}"]`);
  await page.check(`${form} input[name=EmployeeIds][value="${sam.id}"]`);
  check(await all.evaluate(a => a.indeterminate) || await boxes.count() === 2, '"Select all" does not show that only some are ticked');

  await page.locator(`${form} details summary`).click();
  await page.fill(`${form} input[name=Provider]`, 'Red Cross');
  await page.setInputFiles(`${form} input[name=Certificate]`, { name: 'certificate.pdf', mimeType: 'application/pdf', buffer: pdf });
  await submit(page, `${form} button[type=submit]`);
  const saved = await expectAlert(page);
  check(saved.includes('for 2 people'), `the saved message does not count the two people: ${saved}`);
  const listed = squash(await page.locator('main').innerText());
  check(listed.includes(dana.name) && listed.includes(sam.name), 'the two people trained are not both listed');
  const certificate = page.locator('a[href*="handler=Certificate"]').first();
  check(await certificate.count(), 'no link to the certificate');
  const body = await (await fetchAs(owner.context, await certificate.getAttribute('href'))).body();
  check(body.subarray(0, 5).toString() === '%PDF-', 'the certificate that comes back is not the PDF that was sent');
}, ['Add employees']);

// QA-008: on a phone the training table shows one card per person, nothing past the right edge.
step('Training on a phone', async () => {
  const page = await owner.context.newPage();
  try {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/fr/app/training');
    const table = page.locator('table.table-stack').first();
    check(await table.count() === 1, 'the training table is not stacked');
    const right = await table.evaluate(t => Math.max(...[...t.querySelectorAll('td')].map(td => td.getBoundingClientRect().right)));
    check(right <= 390, `the training table goes past the right edge (${right} px)`);
    const labels = await table.locator('td[data-label]').evaluateAll(cells => cells.map(c => getComputedStyle(c, '::before').content));
    check(labels.some(l => l.includes('Expire le')), `the stacked training rows do not name the expiry column: ${labels.slice(0, 4)}`);
    // Roadmap #95: the recording form fits, and each course and person is a row at least 44 px tall to tap.
    const form = page.locator('#add-training');
    const formRight = await form.evaluate(f => f.getBoundingClientRect().right);
    check(formRight <= 390, `the training form goes past the right edge (${formRight} px)`);
    const rows = await form.locator('label.list-group-item').evaluateAll(labels => labels.map(l => l.getBoundingClientRect().height));
    check(rows.length > 0 && rows.every(h => h >= 44), `a course or person row is less than 44 px tall: ${rows.join(', ')}`);
    const button = await form.locator('button[type=submit]').evaluate(b => b.getBoundingClientRect().height);
    check(button >= 44, `the record button is less than 44 px tall (${button} px)`);
  } finally { await page.close(); }
}, ['Record training with a certificate']);

// Roadmap #39 phase 1: training the owner imports. The owner adds a one-page PDF with one question and a 12-month
// validity, sends it to Dana; Dana opens the emailed link on a 390 px phone in French ("contenu en anglais"), must open
// the PDF first, answers wrongly then rightly, confirms with her name; the owner sees "1 of 1 done" and the record.
// Then a YouTube link: no player (and nothing from YouTube) before the click, the youtube-nocookie player after it.
step('Imported training taken through the person\'s link on a phone', async () => {
  const list = await open(owner.context, '/en/app/training');
  await Promise.all([list.waitForNavigation({ waitUntil: 'load' }), list.click('[data-own-training-add]')]);
  const form = '#training-form';
  await list.fill(`${form} input[name=Title]`, `Forklift safety ${suffix}`);
  await list.check('#kind-pdf');
  await list.locator(`${form} input[name=File]`).setInputFiles({ name: 'forklift.pdf', mimeType: 'application/pdf', buffer: pdf });
  await list.check('#lang-en');
  await list.fill(`${form} input[name=ValidMonths]`, '12');
  await list.locator('[data-own-training-quiz]').evaluate(d => { d.open = true; });
  await list.fill(`${form} input[name="Questions[0].Text"]`, 'Who may drive the forklift?');
  await list.fill(`${form} input[name="Questions[0].Choices[0]"]`, 'Anyone');
  await list.fill(`${form} input[name="Questions[0].Choices[1]"]`, 'Trained people');
  await list.check(`${form} input[name="Questions[0].Right"][value="1"]`);
  check(await list.locator('[data-own-training-responsibility]').count() === 1, 'the form does not say the content is the owner\'s responsibility');
  await submit(list, `${form} button[type=submit]`);
  const id = new URL(list.url()).pathname.match(/\/owntraining\/(\d+)$/i)?.[1];
  check(id, `saving the training went to ${list.url()}`);

  async function sendToDana(page) {
    const before = Date.now();
    await page.locator('[data-own-training-send] input[name=EmployeeIds]').evaluateAll(boxes => boxes.forEach(b => { b.checked = false; }));
    await page.check(`[data-own-training-send] input[name=EmployeeIds][value="${dana.id}"]`);
    await submit(page, '[data-own-training-send-button]');
    check((await expectAlert(page)).includes('Sent by email to 1 person'), 'sending the training to Dana is not confirmed');
    return linkIn(await mailTo(dana.email, before, /\/fr\/sign\//), '/fr/sign/');
  }
  const link = await sendToDana(list);

  const phone = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base, viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
  const fromYouTube = [];
  await phone.route(/youtube|ytimg|googlevideo/, route => { fromYouTube.push(route.request().url()); return route.abort(); });
  try {
    const sign = await phone.newPage();
    lastPage = sign;
    await sign.goto(link, { waitUntil: 'load' });
    const start = sign.locator(`[data-training-start][href$="/training/${id}"]`);
    check(await start.count() === 1, 'the link\'s page does not list the training to take');
    await Promise.all([sign.waitForNavigation({ waitUntil: 'load' }), start.click()]);
    check(squash(await sign.locator('[data-training-title]').innerText()) === `Forklift safety ${suffix}`, 'the training page shows another title');
    check((await sign.locator('[data-content-language]').innerText()).includes('(contenu en anglais)'), 'the French page does not say the content is in English');
    check(await sign.evaluate(() => document.documentElement.scrollWidth) <= 390, 'the training page is wider than the phone');

    // Confirming before opening the PDF records nothing.
    await sign.check('input[name="Answers[0]"][value="1"]');
    await sign.fill('input[name=TypedName]', dana.name);
    await submit(sign, '[data-training-confirm]');
    check(await sign.locator('[data-training-not-opened]').count() === 1, 'confirming without opening the PDF is not refused');

    const file = await phone.request.get(await sign.locator('[data-training-open]').getAttribute('href'));
    check(file.ok() && (await file.body()).subarray(0, 5).toString() === '%PDF-', 'opening the training does not give back the PDF');
    check((file.headers()['x-content-type-options'] ?? '') === 'nosniff', 'the training PDF is served without nosniff');

    await sign.check('input[name="Answers[0]"][value="0"]');
    await sign.fill('input[name=TypedName]', dana.name);
    await submit(sign, '[data-training-confirm]');
    check(await sign.locator('[data-quiz-error]').count() === 1, 'a wrong answer shows no message');
    await sign.check('input[name="Answers[0]"][value="1"]');
    await sign.fill('input[name=TypedName]', dana.name);
    await submit(sign, '[data-training-confirm]');
    check(!new URL(sign.url()).pathname.includes('/training/'), `confirming the training stayed on ${sign.url()}`);

    const owner1 = await open(owner.context, `/en/app/owntraining/${id}`);
    check(squash(await owner1.locator('[data-own-training-done]').innerText()) === '1 of 1 done', 'the owner does not see "1 of 1 done"');
    const state = squash(await owner1.locator(`[data-own-training-person="${dana.id}"] [data-person-state="done"]`).innerText());
    check(state.includes(dana.name) && state.includes('0/1'), `Dana's line does not show her typed name and first try: ${state}`);
    const training = await open(owner.context, '/en/app/training');
    check(squash(await training.locator(`[data-own-training="${id}"] [data-own-training-count]`).innerText()) === '1 of 1 done', 'the training list does not count Dana');

    // A YouTube link: the player comes only after the click, from youtube-nocookie.com.
    const video = await open(owner.context, '/en/app/owntraining');
    await video.fill(`${form} input[name=Title]`, `Ladder video ${suffix}`);
    await video.check('#kind-video');
    await video.fill(`${form} input[name=VideoUrl]`, 'https://youtu.be/dQw4w9WgXcQ');
    await submit(video, `${form} button[type=submit]`);
    const videoId = new URL(video.url()).pathname.match(/\/owntraining\/(\d+)$/i)?.[1];
    check(videoId, `saving the video training went to ${video.url()}`);
    const videoLink = await sendToDana(video);
    await sign.goto(`${videoLink}/training/${videoId}`, { waitUntil: 'load' });
    check(await sign.locator('iframe').count() === 0, 'the video player is on the page before the click');
    await Promise.all([sign.waitForURL(/play=true/, { waitUntil: 'domcontentloaded' }), sign.click('[data-training-play]')]);
    const frame = await sign.locator('[data-training-player] iframe').getAttribute('src');
    check(frame === 'https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ', `the player is not the youtube-nocookie one: ${frame}`);
    check(fromYouTube.every(u => u.includes('youtube-nocookie.com')), `the page asked YouTube for ${fromYouTube.find(u => !u.includes('youtube-nocookie.com'))}`);
    await sign.fill('input[name=TypedName]', dana.name);
    await Promise.all([sign.waitForNavigation({ waitUntil: 'domcontentloaded' }), sign.click('[data-training-confirm]')]);
    check(!new URL(sign.url()).pathname.includes('/training/'), `confirming the video training stayed on ${sign.url()}`);
    const owner2 = await open(owner.context, `/en/app/owntraining/${videoId}`);
    check(squash(await owner2.locator('[data-own-training-done]').innerText()) === '1 of 1 done', 'the video training is not done');
  } finally { await phone.close(); }
}, ['Record training with a certificate']);

// Roadmap #101: subcontractor documents. Ontario: the WSIB clearance only, its expiry filled in (at most 90 days),
// the official WSIB page linked, the file kept, an expired clearance on the dashboard and in the binder; on a phone
// nothing goes past the right edge. Québec: the CNESST attestation, no Ontario wording. Roadmap #104: the documents the
// owner chooses to keep, under "Add another document", shown once one is on file, never said to be required; the
// Revenu Québec attestation on the Québec site only, with Revenu Québec's sentence and link.
step('Subcontractor documents with an expiry date', async () => {
  // From 1200 px the page is reached from the staff list (the French menu row is full); in the folded menu it is listed.
  const page = await open(owner.context, '/en/app/employees');
  await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.click('#subcontractors-link')]);
  check(new URL(page.url()).pathname === '/en/app/subcontractors', `the staff page's link went to ${page.url()}`);
  check(await page.locator('#site-menu .documents-menu a[href="/en/app/subcontractors"]').count() === 1, 'the Documents menu does not list the subcontractors page');
  await page.locator('#add-subcontractor').evaluate(d => { d.open = true; });
  await page.fill('form[action*="handler=Add"] input[name=Name]', `Ann Cleaning ${suffix}`);
  await submit(page, 'form[action*="handler=Add"] button[type=submit]');
  check((await expectAlert(page)).includes('Ann Cleaning'), 'adding a subcontractor is not confirmed');
  const section = page.locator(`[data-subcontractor="Ann Cleaning ${suffix}"]`);
  check(await section.count() === 1, 'the new subcontractor is not listed');
  const text = squash(await section.innerText());
  check(text.includes('WSIB clearance certificate') && !text.includes('CNESST'), `the Ontario documents are not the WSIB clearance only: ${text}`);
  check((await section.locator('[data-official-link]').getAttribute('href')).startsWith('https://clearances.wsib.ca/'), 'the clearance does not link to the WSIB');
  check(text.includes('No document'), 'a subcontractor without a clearance does not say "No document"');
  const form = section.locator('[data-doc] form[action*="handler=Document"]');
  const expiry = await form.locator('input[name=ExpiresOn]').inputValue();
  const days = (Date.parse(expiry) - Date.parse(today)) / 86400000;
  check(days > 0 && days <= 90, `the clearance's expiry is not filled in within 90 days: "${expiry}"`);
  // Quality round 3: right after adding, the clearance's form is open (one click less).
  check(await section.locator('[data-doc-form][open]').count() === 1, 'the clearance form is not open right after adding the subcontractor');
  await form.locator('input[name=DocumentFile]').setInputFiles({ name: 'clearance.pdf', mimeType: 'application/pdf', buffer: pdf });
  await submit(page, `[data-subcontractor="Ann Cleaning ${suffix}"] form[action*="handler=Document"] button[type=submit]`);
  check((await expectAlert(page)).includes('WSIB clearance certificate'), 'saving the clearance is not confirmed');
  const state = await page.locator(`[data-subcontractor="Ann Cleaning ${suffix}"] [data-doc]`).getAttribute('data-state');
  check(state === 'Valid' || state === 'ExpiringSoon', `a new clearance shows as ${state}`);
  const file = page.locator(`[data-subcontractor="Ann Cleaning ${suffix}"] a[href*="handler=File"]`).first();
  const body = await (await fetchAs(owner.context, await file.getAttribute('href'))).body();
  check(body.subarray(0, 5).toString() === '%PDF-', 'the clearance that comes back is not the PDF that was sent');

  // Documents the owner chooses to keep (#104): Ontario offers no Revenu Québec attestation.
  const ann = `[data-subcontractor="Ann Cleaning ${suffix}"]`;
  const add = `${ann} [data-add-doc]`;
  const options = await page.locator(`${add} select[name=DocTypeCode] option`).evaluateAll(o => o.map(x => x.value));
  check(options.join() === 'liability_insurance,licence,other', `the Ontario optional documents are ${options}`);
  check(!/Revenu Québec|rq_attestation/.test(await page.locator('main').innerHTML()), 'the Ontario page mentions the Revenu Québec attestation');
  check(await page.locator(`${ann} [data-doc=liability_insurance]`).count() === 0, 'an optional document shows before one is on file');
  const addText = squash(await page.locator(add).textContent());
  check(!/\b(required|mandatory|must)\b/i.test(addText), `"Add another document" says a document is required: ${addText}`);
  check(addText.includes('municipal licence'), 'the Ontario licence hint does not give a trade or municipal licence as an example');
  await page.locator(`${add} summary`).click();
  // Quality round 3: only the chosen kind's note shows, and the name box only for "Other document", where the
  // browser asks for it; the server refuses it too.
  check(await page.locator(`${add} [data-kind-about]:visible`).count() === 1 && !(await page.locator(`${add} input[name=Label]`).isVisible()),
    'the add form shows every kind\'s note or the name box for a named kind');
  await page.selectOption(`${add} select[name=DocTypeCode]`, 'other');
  check(await page.locator(`${add} input[name=Label]`).isVisible() && await page.locator(`${add} [data-kind-about=other]`).isVisible(), 'choosing "Other document" does not show the name box and its note');
  check(!(await page.locator(`${add} form`).evaluate(form => form.checkValidity())), 'an "other" document with no name can be sent');
  await page.locator(`${add} input[name=Label]`).evaluate(box => box.removeAttribute('required'));
  await submit(page, `${add} button[type=submit]`);
  check((await page.locator(`${add} .alert-danger`).innerText()).includes('short name'), 'an "other" document with no name is not refused');
  await page.selectOption(`${add} select[name=DocTypeCode]`, 'liability_insurance');
  await page.fill(`${add} input[name=ExpiresOn]`, daysAhead(200));
  await submit(page, `${add} button[type=submit]`);
  check((await expectAlert(page)).includes('Certificate of liability insurance'), 'saving the insurance certificate is not confirmed');
  check(await page.locator(`${ann} [data-doc=liability_insurance]`).getAttribute('data-state') === 'Valid', 'the insurance certificate is not "Not expired"');
  await page.locator(`${add} summary`).click();
  await page.selectOption(`${add} select[name=DocTypeCode]`, 'other');
  await page.fill(`${add} input[name=Label]`, 'Site safety card');
  await page.fill(`${add} input[name=ExpiresOn]`, daysAhead(10));
  await submit(page, `${add} button[type=submit]`);
  check((await expectAlert(page)).includes('Site safety card'), 'saving the "other" document is not confirmed with its name');
  const card = page.locator(`${ann} [data-doc=other]`);
  check(await card.getAttribute('data-state') === 'ExpiringSoon' && (await card.locator('h3').innerText()).includes('Site safety card'),
    'the named document ending in 10 days is not listed by its name as expiring soon');
  check(await page.locator(`${ann} [data-doc=licence]`).count() === 0, 'a kind with no document on file is listed');

  // An expired clearance: the dashboard says so and links to the page; the binder still prints.
  await page.locator('#add-subcontractor').evaluate(d => { d.open = true; });
  await page.fill('form[action*="handler=Add"] input[name=Name]', `Bo Snow ${suffix}`);
  await submit(page, 'form[action*="handler=Add"] button[type=submit]');
  const bo = `[data-subcontractor="Bo Snow ${suffix}"] [data-doc] form[action*="handler=Document"]`;
  await page.fill(`${bo} input[name=ObtainedOn]`, daysAgo(100));
  await page.fill(`${bo} input[name=ExpiresOn]`, daysAgo(10));
  await submit(page, `${bo} button[type=submit]`);
  check(await page.locator(`[data-subcontractor="Bo Snow ${suffix}"] [data-doc]`).getAttribute('data-state') === 'Expired', 'a clearance that ended 10 days ago is not expired');
  const dashboard = await open(owner.context, '/en/app');
  const line = dashboard.locator('#dash-subcontractors');
  check(await line.count() === 1 && (await line.innerText()).includes('1 expired'), 'the dashboard does not show the expired clearance');
  check((await line.innerText()).includes('1 expiring'), 'the dashboard does not count the named document expiring soon');
  check(await line.locator('a[href$="/app/subcontractors"]').count() === 1, 'the dashboard line does not open the subcontractors page');
  const binder = await (await fetchAs(owner.context, '/en/app/binder', 'application/pdf')).body();
  check(binder.subarray(0, 5).toString() === '%PDF-', 'the binder with subcontractors is not a PDF');

  // On a phone, in French: the cards fit the screen.
  const phone = await owner.context.newPage();
  try {
    await phone.setViewportSize({ width: 390, height: 844 });
    await phone.goto('/fr/app/subcontractors');
    check((await phone.locator('main h1').innerText()).includes('Sous-traitance'), 'the French page is not titled "Sous-traitance"');
    const wide = await phone.evaluate(() => document.documentElement.scrollWidth);
    check(wide <= 390, `the subcontractors page is ${wide} px wide on a phone`);
  } finally { await phone.close(); }
}, ['Sign up and set up the business']);

// QA pre-pilot m-06: the subcontractors' document expiry dates are in the calendar (page, download and feed) and in
// the weekly reminder: the named document ending in 10 days and the clearance that ended 10 days ago.
step('QA pre-pilot: subcontractor expiry dates in the calendar and the weekly reminder', async () => {
  const page = await open(owner.context, '/en/app/calendar');
  const coming = page.locator('a[data-cal-item="SubcontractorDocExpires"]', { hasText: `Site safety card — Ann Cleaning ${suffix}` });
  check(await coming.count() === 1, 'the calendar does not list the named document ending in 10 days');
  check((await coming.getAttribute('href')) === '/en/app/subcontractors', 'the calendar line does not open the subcontractors page');
  const ended = page.locator('a[data-cal-item="SubcontractorDocExpired"]', { hasText: `Bo Snow ${suffix}` });
  check(await ended.count() === 1, 'the calendar does not list the clearance that ended');
  check((await page.locator('li', { has: ended }).innerText()).includes('end date'), 'the ended clearance is not said with its end date');
  const download = await page.locator('a[href*="handler=Download"]').getAttribute('href');
  const ics = (await (await fetchAs(owner.context, download, 'text/calendar')).text()).replace(/\r?\n[ \t]/g, '');
  check(ics.includes(`Subcontractor document ends: Site safety card — Ann Cleaning ${suffix}`), 'the calendar file has no event for the document ending');
  check(/URL:[^\r\n]*\/en\/app\/subcontractors/.test(ics), 'the calendar event does not link to the subcontractors page');

  const before = Date.now();
  const dashboard = await open(owner.context, '/en/app');
  await submit(dashboard, 'form[action*="handler=TestReminder"] button[type=submit]');
  const mail = (await mailTo(owner.email, before, /Subcontractor documents/)).replace(/=\r?\n/g, '');
  check(mail.includes(`Ann Cleaning ${suffix}: Site safety card, expires on`), 'the weekly reminder does not list the document ending soon');
  check(mail.includes(`Bo Snow ${suffix}: WSIB clearance certificate, expired on`), 'the weekly reminder does not list the expired clearance');
}, ['Subcontractor documents with an expiry date']);

// Quality round 5 (docs/qa/quality-loop.md): a double click on the subcontractor page adds the subcontractor and its
// document once; a form sent to a handler that does not exist answers 404 (the error page), never a crash.
step('Quality round 5: subcontractor double click, and a form sent to no handler', async () => {
  const page = await open(owner.context, '/en/app/subcontractors');
  const name = `Cy Double ${suffix}`;
  await page.locator('#add-subcontractor').evaluate(d => { d.open = true; });
  await page.fill('form[action*="handler=Add"] input[name=Name]', name);
  check(await page.locator('form[action*="handler=Add"] input[name=ShownTicks]').count() === 1, 'the add form does not say when it was shown');
  await doubleSubmit(page, 'form[action*="handler=Add"] button[type=submit]');
  check((await expectAlert(page)).includes(name), 'the second click is not answered as the first');
  check(await page.locator(`[data-subcontractor="${name}"]`).count() === 1, `a double click added ${await page.locator(`[data-subcontractor="${name}"]`).count()} subcontractors`);
  const cy = `[data-subcontractor="${name}"]`;
  await page.fill(`${cy} [data-doc] form[action*="handler=Document"] input[name=ObtainedOn]`, daysAgo(3));
  await doubleSubmit(page, `${cy} [data-doc] form[action*="handler=Document"] button[type=submit]`);
  const saved = await expectAlert(page);
  check(saved.includes('WSIB clearance certificate') && !saved.includes('earlier one'), `the second click of the clearance reads "${saved}"`);
  const kept = await page.locator(`${cy} [data-doc] form[action*="handler=RemoveDocument"]`).count();
  check(kept === 1, `a double click recorded the clearance ${kept} times`);

  // A handler that does not exist, on a page with handlers and on the dashboard: 404 and the error page.
  const token = await page.locator('form[action*="handler=Add"] input[name=__RequestVerificationToken]').inputValue();
  for (const url of ['/en/app/subcontractors?handler=Nothing', '/en/app?handler=Nothing', '/fr/app/employees?handler=Nothing', '/fr/app/policydocument/x']) {
    const response = await owner.context.request.post(url, { form: { __RequestVerificationToken: token }, maxRedirects: 0 });
    check(response.status() === 404, `a form sent to ${url} answered ${response.status()}`);
    const body = await response.text();
    check(/Page not found|Page introuvable/.test(body), `a form sent to ${url} does not show the "not found" page`);
  }
}, ['Subcontractor documents with an expiry date']);

step('Québec: subcontractor attestations', async () => {
  const page = await open(quebecOwner.context, '/fr/app/subcontractors');
  await page.locator('#add-subcontractor').evaluate(d => { d.open = true; });
  await page.fill('form[action*="handler=Add"] input[name=Name]', `Déneigement ${suffix}`);
  check((await page.locator('form[action*="handler=Add"]').innerText()).includes('NEQ'), 'the Québec form does not ask for the NEQ');
  await page.fill('form[action*="handler=Add"] input[name=AccountNumber]', '1170000000');
  await submit(page, 'form[action*="handler=Add"] button[type=submit]');
  await expectAlert(page);
  const main = squash(await page.locator('main').innerText());
  check(main.includes('Attestation de conformité de la CNESST'), 'the Québec page does not list the CNESST attestation');
  check(!/CSPAAT|WSIB|Ontario/.test(main), 'the Québec subcontractors page names Ontario or the WSIB');
  check(main.includes('NEQ'), 'the Québec page does not show the NEQ');
  const section = `[data-subcontractor="Déneigement ${suffix}"]`;
  const cnesst = `${section} [data-doc=cnesst_attestation]`;
  check(await page.locator(`${cnesst} input[name=ExpiresOn]`).inputValue() === '', 'the CNESST attestation gets an expiry date the CNESST does not give');
  const links = await page.locator(`${section} a[target=_blank]`).evaluateAll(a => a.map(x => x.href));
  check(links.length >= 2 && links.every(href => /^https:\/\/www\.(cnesst\.gouv\.qc\.ca|revenuquebec\.ca\/fr)\//.test(href)), `the Québec links are not official Québec pages: ${links}`);
  check(await page.locator(`${cnesst} [data-doc-form][open]`).count() === 1, 'the attestation form is not open right after adding the subcontractor');
  await page.locator(`${cnesst} input[name=DocumentFile]`).setInputFiles({ name: 'attestation.png', mimeType: 'image/png', buffer: png });
  await submit(page, `${cnesst} button[type=submit]`);
  check((await expectAlert(page)).includes('Attestation de conformité de la CNESST'), 'saving the attestation is not confirmed');
  check(await page.locator(cnesst).getAttribute('data-state') === 'Valid', 'the attestation is not on file');
  check((await page.locator(`${cnesst} .badge`).innerText()).includes('Au dossier'), 'an attestation with no expiry does not say « Au dossier »');

  // Roadmap #104: the Revenu Québec attestation, offered on the Québec site with Revenu Québec's own sentence and link,
  // no expiry suggested; kept, it shows as on file.
  const add = `${section} [data-add-doc]`;
  const options = await page.locator(`${add} select[name=DocTypeCode] option`).evaluateAll(o => o.map(x => x.value));
  check(options.join() === 'rq_attestation,liability_insurance,licence,other', `the Québec optional documents are ${options}`);
  const rq = page.locator(`${add} [data-kind-about=rq_attestation]`);
  check(squash(await rq.textContent()).includes("« L'attestation de Revenu Québec est requise pour certains contrats dans certains secteurs d'activité, comme le secteur de la construction et celui de l'entretien d'édifices publics. »"),
    'the Revenu Québec attestation does not quote Revenu Québec');
  check((await rq.locator('a').getAttribute('href')) === 'https://www.revenuquebec.ca/fr/entreprises/mesures-particulieres/attestation-de-revenu-quebec/', 'the Revenu Québec attestation does not link to its page');
  check((await page.locator(`${add} [data-kind-about=licence]`).textContent()).includes('RBQ'), 'the Québec licence hint does not give the RBQ licence as an example');
  await page.locator(`${add} summary`).click();
  check(await page.locator(`${add} input[name=ExpiresOn]`).inputValue() === '', 'an optional document gets an expiry date nobody typed');
  await page.selectOption(`${add} select[name=DocTypeCode]`, 'rq_attestation');
  await submit(page, `${add} button[type=submit]`);
  check((await expectAlert(page)).includes('Attestation de Revenu Québec'), 'saving the Revenu Québec attestation is not confirmed');
  const kept = page.locator(`${section} [data-doc=rq_attestation]`);
  check(await kept.getAttribute('data-state') === 'Valid' && (await kept.locator('.badge').innerText()).includes('Au dossier'), 'the Revenu Québec attestation is not on file');
  check(squash(await kept.innerText()).includes("Vérifiez-la avec l'hyperlien inclus dans l'attestation."), 'the kept attestation does not say to check it with its link');
}, ['Québec site: French first, Québec rules and sign-up']);

step('Record a poster with a photo', async () => {
  const page = await open(owner.context, '/en/app/posters');
  check(await page.locator('select[name=Code]').count() === 0, 'the posters page still has a second record form with a poster list');
  const card = page.locator('details[data-record-poster]').first();
  await card.locator('summary').click();
  const form = `details[data-record-poster="${await card.getAttribute('data-record-poster')}"] form`;
  await page.fill(`${form} input[name=PostedOn]`, today);
  await page.fill(`${form} input[name=Location]`, 'Kitchen, by the staff door');
  await page.setInputFiles(`${form} input[name=Photo]`, { name: 'poster.png', mimeType: 'image/png', buffer: png });
  await submit(page, `${form} button[type=submit]`);
  await expectAlert(page);
  const photo = page.locator('a[href*="handler=Photo"]').first();
  check(await photo.count(), 'no link to the poster photo');
  await fetchAs(owner.context, await photo.getAttribute('href'), 'image/');
}, ['Sign up and set up the business']);

step('Harassment complaint kit: open a case and print a form', async () => {
  const page = await open(owner.context, '/en/app/complaints');
  check(await page.locator('#timeline-title').count() > 0, 'the complaint kit shows no timeline');
  await page.fill('#case0-ref', 'E2E-01');
  await page.fill('#case0-received', today);
  await page.selectOption('#case0-kind', 'internal');
  await submit(page, 'form[action*="handler=Save"]:has(#case0-ref) button[type=submit]');
  await expectAlert(page, 'info');
  const item = page.locator('li[id^="case-"]', { hasText: 'E2E-01' });
  check(await item.count() === 1, 'the new case is not listed');
  const caseId = (await item.getAttribute('id')).slice('case-'.length);
  const form = await open(owner.context, `/en/app/complaintform/results-complainant?caseId=${caseId}`);
  check((await form.locator('article.complaint-form').innerText()).includes('E2E-01'), 'the results letter does not carry the case reference');
  check(await form.locator('[data-print]').count() > 0, 'the form has no print button');
  await open(owner.context, '/fr/app/complaintform/complaint');
}, ['Sign up and set up the business']);

step('Calendar feed and download', async () => {
  const page = await open(owner.context, '/en/app/calendar');
  await submit(page, 'form[action*="handler=Feed"] button[type=submit]');
  await expectAlert(page);
  const feedUrl = await page.locator('.alert-success input[readonly]').inputValue();
  const feed = await (await fetchAs(visitor, feedUrl, 'text/calendar')).text();   // works without signing in
  check(feed.includes('BEGIN:VCALENDAR') && feed.includes('BEGIN:VEVENT'), 'the calendar feed has no events');
  const download = await page.locator('a[href*="handler=Download"]').getAttribute('href');
  check((await (await fetchAs(owner.context, download, 'text/calendar')).text()).includes('BEGIN:VEVENT'), 'the download has no events');
}, ['Sign up and set up the business']);

step('Download the proof binder', async () => {
  const response = await fetchAs(owner.context, '/en/app/binder', 'application/pdf');
  const body = await response.body();
  check(body.subarray(0, 5).toString() === '%PDF-' && body.length > 5000, `the binder is ${body.length} bytes`);
}, ['Sign up and set up the business']);

// Roadmap #36: the printable poster pack, from the button on the posters page, in both languages and both provinces.
step('Download the poster pack', async () => {
  for (const [context, path] of [[owner.context, '/en/app/posters'], [owner.context, '/fr/app/posters'], [quebecOwner.context, '/fr/app/posters'], [quebecOwner.context, '/en/app/posters']]) {
    const page = await open(context, path);
    const link = page.locator('a#poster-pack');
    check(await link.count() === 1, `no poster pack button on ${path}`);
    // Fetched from inside the page: Node cannot resolve quebec.dev.localhost, the browser can.
    const [type, length, head] = await page.evaluate(async href => {
      const response = await fetch(href);
      const bytes = new Uint8Array(await response.arrayBuffer());
      return [response.headers.get('content-type'), bytes.length, String.fromCharCode(...bytes.slice(0, 5))];
    }, await link.getAttribute('href'));
    check(type?.startsWith('application/pdf') && head === '%PDF-' && length > 5000, `the poster pack from ${path} is ${type}, ${length} bytes`);
  }
}, ['Record a poster with a photo', 'Québec: posters, first aid training and a new hire']);

step('Invite a team member who joins, then remove them', async () => {
  const before = Date.now();
  const page = await open(owner.context, '/en/app/team');
  await page.fill('form[action*="handler=Invite"] input[name=Email]', member.email);
  await submit(page, 'form[action*="handler=Invite"] button[type=submit]');
  await expectAlert(page, 'info');
  const invite = linkIn(await mailTo(member.email, before, /invite/i), 'invite');
  const join = await open(member.context, invite);
  await submit(join, 'main form button[type=submit]');
  await acceptTerms(join, member);
  check(new URL(join.url()).pathname.endsWith('/app'), `joining went to ${join.url()}`);
  check((await join.locator('main').innerText()).includes(business), 'the member does not see the business');

  await page.reload({ waitUntil: 'load' });
  await submit(page, `li:has-text("${member.email}") form[action*="handler=Remove"] button[type=submit]`);
  check(await page.locator(`li:has-text("${member.email}")`).count() === 0, 'the member is still listed');
}, ['Sign up and set up the business']);

// Roadmap #24: an accountant starts a practice, sets a client up, hands it to its owner, and is offered the $149 plan.
step('Accountant: set up a client and hand it to its owner', async () => {
  await signIn(accountant);
  const page = await open(accountant.context, '/en/app/clients');
  await page.fill('input[name=PracticeName]', `E2E check ${suffix} CPA`);
  await submit(page, 'form[action*="handler=Save"] button[type=submit]');
  await expectAlert(page, 'info');
  check(await page.locator('nav a[href$="/app/clients"]').count() > 0, 'the menu does not show Clients');

  await open(accountant.context, '/en/app/business?client=true');
  await setUpBusiness(page, client);
  check((await page.locator('#client-bar').innerText()).includes(client), 'the client bar does not name the client');
  // Owner report, round 3: on a client, the client bar names it; the header does not add the business name.
  check(await page.locator('[data-header-business], [data-nav-business]').count() === 0, 'the header names the business beside the client bar');

  const before = Date.now();
  await open(accountant.context, '/en/app/team');
  const handOver = 'form:has(input[name=Kind][value=owner])';
  await page.fill(`${handOver} input[name=Email]`, clientOwner.email);
  await submit(page, `${handOver} button[type=submit]`);
  await expectAlert(page, 'info');
  const invite = linkIn(await mailTo(clientOwner.email, before, /invite/i), 'invite');
  const join = await openLimited(clientOwner.context, invite);
  await submit(join, 'main form button[type=submit]');
  await acceptTerms(join, clientOwner);
  check(new URL(join.url()).pathname.endsWith('/app'), `taking the business over went to ${join.url()}`);
  check((await join.locator('main').innerText()).includes(client), 'the owner does not see the business');
  check(await join.locator('#client-bar').count() === 0, 'the owner sees the accountant bar');

  await open(accountant.context, '/en/app/team');
  check((await page.locator(`li:has-text("${accountant.email}")`).innerText()).includes('Accountant'), 'the team page does not show the accountant');
  await open(accountant.context, '/en/app/clients');
  check((await page.locator('main').innerText()).includes(clientOwner.email), 'the clients page does not show the new owner');

  const subscribe = 'form[action*="handler=Subscribe"] button[type=submit]';
  if (await page.locator(subscribe).count()) {
    await page.check('#terms-practice');   // the purchase terms box (director decision 2026-12-13)
    const toStripe = await stripeRedirect(page, subscribe, 'Subscribe');
    check(toStripe?.startsWith('https://checkout.stripe.com/'), `the accountant plan button led to ${toStripe}, not Stripe Checkout`);
    await open(accountant.context, '/en/app/clients');
  }
  await submit(page, 'form[action*="handler=Open"]:not(:has(input[name=tenantId])) button[type=submit]');
  check(await page.locator('#client-bar').count() === 0, 'the client stays open after leaving it');
});

// Roadmap #103 (NH-A and NH-B): a new hire's link opens a checklist. Léa, who reads French, starts in 5 days. On a
// phone she sees the business, a welcome, her first day, the steps and the minutes; her rights come first (the French
// poster first), then the 3 policies in order. She stops after one policy and comes back: "Rebonjour". At the end,
// "Tout est terminé" and a receipt named in French. The owner sees "0 of 4" then "4 of 4" and gets one email.
const lea = { name: 'Léa Roy', email: `e2e-check-lea-${suffix}@example.com` };
step('New-hire checklist on a phone, and the owner sees it finished', async () => {
  const answers = [];
  for (const code of ['harassment_policy', 'ohs_policy', 'violence_policy']) {
    const french = await open(owner.context, `/fr/app/policydocument/${code}`);
    answers.push(...await french.$$eval('details ol li', items => items.map(li => {
      const span = li.querySelector('span');
      return { prompt: li.textContent.replace(span?.textContent ?? '', '').trim(), answer: (span?.textContent ?? '').replace(/^\(|\)$/g, '').split(/:\s*/).slice(1).join(': ').trim() };
    })));
  }
  const add = await open(owner.context, '/en/app/employees');
  const form = 'form[action*="handler=Add"]';
  await add.fill(`${form} #FullName`, lea.name);
  await add.fill(`${form} #Email`, lea.email);
  await add.selectOption(`${form} #Language`, 'fr');
  await add.fill(`${form} #StartedOn`, daysAhead(5));   // change 2: a first day to come makes a new hire
  await submit(add, `${form} button[type=submit]`);
  lea.id = await addedId(add, lea.name);
  const before = Date.now();
  // Quality loop round 2 (UI): "Send for signature" in the message sends to Léa only, at once.
  await submit(add, `[data-added="${lea.id}"] button[data-added-send]`);
  check(/\/app\/signatures/.test(add.url()) && (await expectAlert(add)).includes('Sent to 1 person'), `sending from the message went to ${add.url()}`);
  const link = linkIn(await mailTo(lea.email, before, /\/fr\/sign\//), '/fr/sign/');

  const line = async () => squash(await (await open(owner.context, '/en/app')).locator(`#new-hires [data-new-hire="${lea.id}"]`).innerText());
  check((await line()).includes('0 of 4 done'), `the dashboard line for Léa reads "${await line()}"`);
  await shot(await open(owner.context, `/en/app/employee/${lea.id}`), 'nh-b-01-person-page-sent-desktop');

  const phoneContext = () => browser.newContext({ ignoreHTTPSErrors: true, baseURL: base, viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
  const tapTarget = async (page, selector) => {
    const box = await page.locator(selector).first().boundingBox();
    check(box && box.height >= 44 && box.width >= 44, `${selector} is ${box?.width}x${box?.height}, under 44 px`);
  };
  const signPolicy = async (page, n) => {
    // B1 (simplify 2026-12-16): the policy step opens at the top of the policy, not scrolled to the quiz.
    check(await page.evaluate(() => window.scrollY) < 50 && await page.locator('[data-scroll-on-load]').count() === 0,
      `policy step ${n} opens scrolled to ${await page.evaluate(() => window.scrollY)} px with ${await page.locator('[data-scroll-on-load]').count()} scroll markers`);
    check(squash(await page.locator('[data-progress] [data-position]').first().innerText()) === `Étape ${n} sur 4`, `policy step ${n}: no "Étape ${n} sur 4"`);
    for (const question of await page.locator('form [id^="q-"]:has(input[type=radio])').all()) {
      const prompt = squash((await question.locator('.fw-semibold').innerText()).replace(/^\d+\.\s*/, ''));
      const right = answers.find(a => squash(a.prompt) === prompt);
      check(right, `no right answer found for "${prompt}"`);
      await question.getByLabel(right.answer, { exact: true }).check();
    }
    await page.check('input[type=checkbox][name=Confirmed]');
    await page.fill('input[name=TypedName]', lea.name);
    await submit(page, 'main form button[type=submit]');
  };

  let phone = await phoneContext();
  try {
    const home = await phone.newPage();
    lastPage = home;
    await home.goto(link, { waitUntil: 'load' });
    check(squash(await home.locator('[data-pack-business]').innerText()) === business && (await home.title()).startsWith(business), 'the checklist is not titled with the business name');
    check(squash(await home.locator('[data-pack-welcome]').innerText()) === 'Bienvenue, Léa', 'the checklist does not welcome Léa');
    check(squash(await home.locator('[data-pack-first-day]').innerText()).startsWith('Premier jour'), 'the checklist does not give the first day');
    check(/^4 étapes, environ \d+ minutes$/.test(squash(await home.locator('[data-pack-size]').innerText())), 'the checklist does not say 4 steps and the minutes');
    check(await home.locator('[data-pack-quiz]').count() === 1, 'the checklist does not say there is a quiz');
    check(await home.locator('[data-pack-steps] > li').count() === 4 && await home.locator('[data-pack-start]').count() === 1, 'the checklist does not list 4 steps with one button');
    check(await home.evaluate(() => document.documentElement.scrollWidth) <= 390, 'the checklist is wider than the phone');
    await tapTarget(home, '[data-pack-start]');
    await shot(home, 'nh-a-01-home-phone-fr');
    // A policy cannot be opened before her rights (the order is fixed).
    await home.goto(link + '?p=1', { waitUntil: 'load' });
    check(new URL(home.url()).searchParams.get('step') === 'rights', 'a policy opens before the rights step is done');

    // Her rights: the French poster first, "(page en anglais)" for the English source page. Simplify review 2026-12-16
    // (change 10): one button opens the poster in a new tab and moves this tab on; the English poster is a plain link.
    const rights = home.locator('[data-rights-link]');
    const button = home.locator('a[data-rights-continue]');
    check(await rights.count() === 2 && await button.count() === 1 && (await button.getAttribute('href')).includes('doc=fr')
      && squash(await button.innerText()) === "Ouvrir l'affiche, puis continuer", 'the rights step does not open the French poster first, in one button');
    check((await home.locator('[data-rights-why]').innerText()).includes('(page en anglais)'), 'the link to the English source page does not say so');
    await tapTarget(home, 'a[data-rights-continue]');
    await shot(home, 'nh-a-02-rights-phone-fr');
    const poster = await phone.request.get(new URL(await button.getAttribute('href'), base).href, { maxRedirects: 0 });
    check(poster.status() === 302 && (poster.headers()['location'] ?? '').includes('-fr-'), 'the French poster does not open');
    await phone.route(/ontario\.ca/, route => route.abort());   // the new tab goes to ontario.ca: not needed here
    const [posterTab] = await Promise.all([phone.waitForEvent('page'), home.waitForNavigation({ waitUntil: 'load' }), button.click()]);
    await posterTab.close();
    check(new URL(home.url()).searchParams.get('p') !== null, `the poster button does not move on to the first policy: ${home.url()}`);
    await shot(home, 'nh-a-03-policy-step-2-phone-fr');
    await signPolicy(home, 2);
  } finally { await phone.close(); }

  // The next day, the same link: "Rebonjour", and on from step 3.
  phone = await phoneContext();
  try {
    const back = await phone.newPage();
    lastPage = back;
    await back.goto(link, { waitUntil: 'load' });
    check(squash(await back.locator('[data-pack-welcome]').innerText()) === 'Rebonjour, Léa. Vous en étiez à l\'étape 3.', `returning reads "${await back.locator('[data-pack-welcome]').innerText()}"`);
    check(await back.locator('[data-pack-step][data-step-done="true"]').count() === 2, 'the checklist does not show 2 steps done');
    await shot(back, 'nh-a-04-welcome-back-phone-fr');
    await Promise.all([back.waitForNavigation({ waitUntil: 'load' }), back.locator('[data-pack-start]').click()]);
    await signPolicy(back, 3);
    await signPolicy(back, 4);
    const done = squash(await back.locator('[data-pack-done]').innerText());
    check(done.startsWith('Tout est terminé, Léa. Merci.'), `the last screen reads "${done}"`);
    await shot(back, 'nh-a-05-all-done-phone-fr');
    check(!(await back.locator('main').innerText()).includes('Demandez une copie'), 'the last screen still says to ask for a copy (NH-15)');
    const receipt = await fetchAs(phone, new URL(await back.locator('[data-receipt-download]').getAttribute('href'), base).href, 'application/pdf');
    check(/recu-lea-roy-\d{8}\.pdf/.test(receipt.headers()['content-disposition'] ?? ''), `the receipt is named "${receipt.headers()['content-disposition']}"`);
  } finally { await phone.close(); }

  check((await line()).includes('4 of 4 done'), `after Léa finished, the dashboard line reads "${await line()}"`);
  const person = await open(owner.context, `/en/app/employee/${lea.id}`);
  check(squash(await person.locator('#new-hire [data-pack-progress]').innerText()) === '4 of 4 done', "Léa's page does not show 4 of 4 done");
  await shot(person, 'nh-b-02-person-page-done-desktop');
  await shot(await open(owner.context, '/en/app'), 'nh-b-03-dashboard-desktop');
  const finished = await mailTo(owner.email, before, /Léa Roy has done every step of the new-hire pack/);
  check(finished.includes(`/en/app/employee/${lea.id}`), 'the "finished" email does not lead to her page');
}, ['Ask for signatures; the employee signs three policies from one link on a phone, in French']);

step('Reminder email and email preferences', async () => {
  const before = Date.now();
  const page = await open(owner.context, '/en/app');
  await submit(page, 'form[action*="handler=TestReminder"] button[type=submit]');
  const preferences = linkIn(await mailTo(owner.email, before, /email-preferences/), 'email-preferences/');
  const stop = await open(visitor, preferences);
  await submit(stop, 'main form button[type=submit]');
  await expectAlert(stop);
}, ['Sign up and set up the business']);

// Clicks a button that leads to Stripe Checkout and returns where the app sent the browser. Stops at Stripe's
// door: the browser follows redirects without asking the route, so the route answers the app's own POST and keeps
// its redirect to read; the browser never goes to Stripe and nothing is paid.
async function stripeRedirect(page, button, handler) {
  let location = null;
  const toApp = new RegExp(`handler=${handler}`, 'i');
  await page.route(toApp, async route => {
    const response = await route.fetch({ maxRedirects: 0 });
    location = response.headers().location ?? `status ${response.status()}`;
    await route.fulfill({ status: 200, contentType: 'text/plain', body: 'Stopped before Stripe by the release check.' });
  });
  await page.locator(button).first().click();
  for (let i = 0; i < 80 && !location; i++) await sleep(250);
  await page.unroute(toApp);
  return location;
}

step('Billing page: subscribe or buy a policy once, up to Stripe Checkout', async () => {
  const page = await open(owner.context, '/en/app/billing');
  const subscribe = 'form[action*="handler=Checkout"] button[type=submit]';
  if (!(await page.locator(subscribe).count())) {
    check(await page.locator('.text-danger').count() > 0, 'no checkout button and no "payments not set up" note');
    return;   // Stripe keys not set on this computer: the page says so
  }
  // Director decision 2026-12-13: every purchase starts with the terms box ticked; the browser refuses without it.
  check(await page.locator('#terms-subscribe[required]').count() === 1, 'the subscribe form has no required terms box');
  await page.check('#terms-subscribe');
  const toSubscribe = await stripeRedirect(page, subscribe, 'Checkout');
  check(toSubscribe?.startsWith('https://checkout.stripe.com/'), `the subscribe button led to ${toSubscribe}, not Stripe Checkout`);

  // Roadmap #26: paid by the year, ten months' price, and Stripe Checkout charges that amount yearly.
  await open(owner.context, '/en/app/billing');
  const yearly = (await page.locator('label[for=interval-year]').innerText()).match(/\$(\d+)\/year/);
  check(yearly && ['290', '590'].includes(yearly[1]), `the yearly choice reads "${yearly?.[0]}", not $290 or $590 a year`);
  await page.check('#interval-year');
  await page.check('#terms-subscribe');
  const toYearly = await stripeRedirect(page, subscribe, 'Checkout');
  check(toYearly?.startsWith('https://checkout.stripe.com/'), `the yearly subscribe button led to ${toYearly}, not Stripe Checkout`);
  const checkout = await owner.context.newPage();
  try {
    await checkout.goto(toYearly, { waitUntil: 'domcontentloaded' });
    await checkout.getByText(new RegExp(`${yearly[1]}\\.00`)).first().waitFor({ timeout: 30000 });
    check(/year|an\b/i.test(await checkout.locator('body').innerText()), 'Stripe Checkout does not say the price is per year');
  } finally {
    await checkout.close();
  }

  // Roadmap #23: one policy ($49) or every policy ($99), paid once.
  await open(owner.context, '/en/app/billing');
  const buyOne = '#once button[name=code]';
  check(await page.locator(buyOne).count() >= 5, 'the billing page does not offer each policy once');
  check((await page.locator('#once').innerText()).includes('$99'), 'the billing page does not offer every policy for $99');
  // Simplification 14: one terms box above both choices; the buy buttons submit the subscribe form to Buy.
  check(await page.locator('#terms-once').count() === 0, 'the billing page asks to accept the terms twice');
  check(await page.locator(`${buyOne}[form=purchase]`).count() >= 5, 'the buy buttons do not use the one terms box');
  await page.check('#terms-subscribe');
  const toBuy = await stripeRedirect(page, buyOne, 'Buy');
  check(toBuy?.startsWith('https://checkout.stripe.com/'), `the buy button led to ${toBuy}, not Stripe Checkout`);
}, ['Sign up and set up the business']);

step('Admin page for an operator', async () => {
  const page = await open(owner.context, '/en/admin');
  check(await page.locator('h1').count() > 0, 'the admin page has no heading');
  const outsider = await member.context.request.get('/en/admin', { maxRedirects: 0 });
  check(outsider.status() !== 200, 'a non-operator can open the admin page');
  // Roadmap #57: the sign-up answer counts in "Where customers come from".
  check((await page.locator('#funnel-sources').innerText()).includes('A search engine'), 'the admin page does not count the search engine sign-up');
  // Quality round 3: a long unbroken value (an exception type, a path) wraps in its card; the page fits a 360 px phone.
  await page.setViewportSize({ width: 360, height: 800 });
  for (const path of ['/en/admin', '/fr/admin', '/en/admin?ticketCategory=bug']) {
    await page.goto(path, { waitUntil: 'load' });
    const wide = await page.evaluate(() => document.documentElement.scrollWidth);
    check(wide <= 360, `${path} is ${wide} px wide on a 360 px phone`);
  }
}, ['Sign up and set up the business']);

// Roadmap #56: the operator extends the business's trial by 4 weeks; the activity says so.
step('Admin: extend a trial', async () => {
  const page = await open(owner.context, `/en/admin?search=${encodeURIComponent(business)}`);
  const form = page.locator('#businesses form.extend-trial').first();
  check(await form.count() === 1, 'the admin page offers no trial extension for the business');
  await form.locator('select[name=days]').selectOption('28');
  await submit(page, '#businesses form.extend-trial button[type=submit]');
  check((await page.locator('.alert-info').innerText()).includes('Trial extended'), 'no "trial extended" message');
  const activity = await page.locator('#activity').innerText();
  check(activity.includes(business) && activity.includes('28 days'), 'the activity does not record the extension');
  const billing = await (await open(owner.context, '/en/app/billing')).locator('main').innerText();
  check(/\b4[0-2] day/.test(billing), 'the billing page does not show the longer trial');
}, ['Admin page for an operator']);

// Roadmap #116: on each province's own site the operator creates or resets that province's test business; its owner
// signs in with the emailed code and finds it filled, nobody on its staff is emailed, and their links open from the
// app. The two addresses are fixed, so the run leaves both test businesses as the last reset made them.
step('Admin: the test business of each province', async () => {
  const outsiders = [member.context, visitor];
  for (const site of [
    { base, language: 'en', email: 'support+test-on@compliceontario.ca', name: 'Test Hardware Ltd.', staff: ['Morgan Madeup', 'Avery Invented'], signed: 'Riley Example', paper: 'Casey Placeholder', other: 'complicequebec.ca' },
    { base: quebecBase, language: 'fr', email: 'support+test-qc@complicequebec.ca', name: 'Boulangerie Essai inc.', staff: ['Alex Inventé', 'Charlie Imaginaire'], signed: 'Camille Fictif', paper: 'Sacha Modèle', other: 'compliceontario.ca' },
  ]) {
    const started = Date.now();
    // Straight to the admin page: this operator also owns an Ontario business, whose pages the Québec site refuses.
    const operator = { email: owner.email, termsAccepted: true, returnUrl: `/${site.language}/admin`, context: await browser.newContext({ ignoreHTTPSErrors: true, baseURL: site.base }) };
    const tester = { email: site.email, context: await browser.newContext({ ignoreHTTPSErrors: true, baseURL: site.base }) };
    const employee = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: site.base });
    try {
      await signIn(operator, site.language);
      const admin = `/${site.language}/admin`;
      const page = await open(operator.context, admin);
      check((await page.locator('#test-business').innerText()).includes(site.email), `${site.base}: the admin page does not name the test address`);
      check(!(await page.locator('#test-business').innerText()).includes(site.other), `${site.base}: the admin page names the other province's test address`);

      const build = async () => {
        if (await page.locator('#test-confirm').count()) {
          // Without the box nothing is deleted, whatever the browser checks.
          const shown = await page.inputValue('#test-business input[name=shown]');
          await page.locator('#test-confirm').evaluate(box => box.removeAttribute('required'));
          await submit(page, '#test-business button[type=submit]');
          check(await page.inputValue('#test-business input[name=shown]') === shown, 'the test business was reset without the confirmation');
          await page.check('#test-confirm');
        }
        await submit(page, '#test-business button[type=submit]');
        const message = await page.locator('.alert-info').first().innerText();
        check(/is ready|est prête/.test(message), `${site.base}: the test business was not made ready: ${message}`);
        check((await page.locator('[data-test-current]').innerText()).includes(site.name), 'the admin page does not show the test business');
        return { id: await page.inputValue('#test-business input[name=shown]'), state: squash(await page.locator('[data-test-current]').innerText()).replace(/^.*, /, '') };
      };
      const first = await build();
      const second = await build();
      check(second.id !== first.id && second.state === first.state, `the reset gave ${JSON.stringify(second)} after ${JSON.stringify(first)}`);
      await page.goto(`${admin}?search=${encodeURIComponent(site.name)}`, { waitUntil: 'load' });
      check(!(await page.locator('#businesses tbody').innerText()).includes(site.name), 'the test business is in the list of businesses');

      await page.goto(admin, { waitUntil: 'load' });
      await shot(page, `admin-test-business-${site.language}`);
      // Nobody but an operator, and never without the antiforgery token.
      for (const context of outsiders) {
        const answer = await context.request.post(`${base}/en/admin?handler=TestBusiness`, { form: { shown: second.id, confirm: 'true' }, maxRedirects: 0 });
        check([302, 400, 404].includes(answer.status()), `someone who is not an operator got ${answer.status()} from the test business form`);
      }
      const noToken = await page.evaluate(async ({ url, id }) => (await fetch(url, { method: 'POST', body: new URLSearchParams({ shown: id, confirm: 'true' }) })).status,
        { url: `${admin}?handler=TestBusiness`, id: second.id });
      check(noToken === 400, `the test business form answered ${noToken} without its token`);
      await page.goto(admin, { waitUntil: 'load' });
      check(await page.inputValue('#test-business input[name=shown]') === second.id, 'a refused request reset the test business');

      // The test owner, with the ordinary emailed code.
      const app = await signIn(tester, site.language);
      await app.goto(`/${site.language}/app`, { waitUntil: 'load' });
      check((await app.locator('main').innerText()).includes(site.name), 'the test owner does not land in the test business');
      await shot(app, `test-business-dashboard-${site.language}`);
      check(await app.locator('[data-test-business]').count() === 1, 'the dashboard does not say it is a test business');
      await app.goto(`/${site.language}/app/signatures`, { waitUntil: 'load' });
      const waiting = await app.locator('main').innerText();
      check(site.staff.every(name => waiting.includes(name)), 'the people who still have to sign are not listed');
      check(!waiting.includes(site.signed) && !waiting.includes(site.paper), 'someone who signed is listed as still to sign');
      const contents = [['subcontractors', /2\d{3}/], ['training', new RegExp(site.signed)], ['posters', /2\d{3}/], ['employees', new RegExp(site.paper)]];
      for (const [name, pattern] of contents) {
        await app.goto(`/${site.language}/app/${name}`, { waitUntil: 'load' });
        check(pattern.test(await app.locator('main').innerText()), `the test business has nothing on /app/${name}`);
      }
      await app.goto(`/${site.language}/app/billing`, { waitUntil: 'load' });
      check(await app.locator('#terms-subscribe, button[name=code]').count() === 0, 'a test business can start a payment');

      // The employee side: the owner sends to everyone, then opens a link from the page.
      await app.goto(`/${site.language}/app/signatures`, { waitUntil: 'load' });
      await app.evaluate(() => document.querySelectorAll('main details').forEach(d => { d.open = true; }));   // "Other ways" is folded for people with an address
      await submit(app, '[data-show-link]');
      const link = await app.inputValue('#signing-link-url');
      check(link.startsWith(site.base), `the signing link is on ${link}`);
      const sign = await open(employee, link);
      check((await sign.locator('main').innerText()).includes(site.name), 'the signing link does not open the employee side');
      await sleep(1500);
      const toStaff = fs.readdirSync(mailFolder).filter(f => f.endsWith('.eml')).map(f => path.join(mailFolder, f))
        .filter(f => fs.statSync(f).mtimeMs >= started && /^To: .*@example\.ca\s*$/mi.test(fs.readFileSync(f, 'utf8')));
      check(toStaff.length === 0, `${toStaff.length} emails went to invented people`);
    } finally {
      await operator.context.close();
      await tester.context.close();
      await employee.close();
    }
  }
}, ['Sign up and set up the business']);

// Roadmap #58: the operator sees the pilot application, newest first; the signed-in app shows no pilot banner.
step('Admin: pilot applications', async () => {
  const page = await open(owner.context, '/en/admin');
  check(await page.locator('#pilot-banner').count() === 0, 'the signed-in admin page shows the pilot banner');
  const first = await page.locator('#pilot article').first().innerText();
  check(first.includes(`${business} Pilote`) && first.includes('20 to 49') && first.includes('Restaurant'), 'the pilot application is not first on the admin page');
}, ['Admin page for an operator', 'Pilot programme: banner, page and application']);

// Roadmap #80: the support tickets section, off on a laptop (no Support:Mailbox: nothing calls Microsoft Graph or
// Azure OpenAI), with its status and category filter. Only operators see the admin page ('Admin page for an operator').
step('Admin: support tickets', async () => {
  const page = await open(owner.context, '/en/admin');
  const section = page.locator('#support');
  check(await section.count() === 1, 'the admin page has no support section');
  check((await section.innerText()).includes('The support agent is off'), 'the support section does not say the agent is off');
  await section.locator('select[name=ticketCategory]').selectOption('bug');
  await Promise.all([page.waitForURL(/ticketCategory=bug/), section.locator('button[type=submit]').first().click()]);
  check(await page.locator('#support select[name=ticketCategory]').inputValue() === 'bug', 'the support filter does not keep the category');
}, ['Admin page for an operator']);

step('Dashboard in French', async () => {
  const page = await open(owner.context, '/fr/app');
  check(await page.getAttribute('html', 'lang') === 'fr-CA', 'the French dashboard is not marked lang=fr');
  check((await page.locator('main').innerText()).includes(business), 'the French dashboard does not show the business');
}, ['Sign up and set up the business']);

step('Import employees from a spreadsheet', async () => {
  await fetchAs(owner.context, '/en/app/employeeimport?handler=Template', 'text/csv');
  const page = await open(owner.context, '/en/app/employees');
  await page.click('#import-link');
  await page.waitForURL(/\/app\/employeeimport/);
  const csv = `Prénom;Nom;Courriel;Langue\nRémi;Gagnon;e2e-check-remi-${suffix}@example.com;fr\nDana;Again;${dana.email};en\n`;
  await page.setInputFiles('#Upload', { name: 'personnel.csv', mimeType: 'text/csv', buffer: Buffer.from(csv, 'utf8') });
  await submit(page, 'form[action*="handler=Preview"] button[type=submit]');
  check((await page.locator('#import-add tbody tr').count()) === 1, 'the preview does not list one person to add');
  // QA2-007: on a phone each person is a card, with the first day in view.
  await page.setViewportSize({ width: 390, height: 844 });
  const card = page.locator('#import-add-cards li').first();
  check(await card.isVisible() && (await card.innerText()).includes('First day of work'), 'the phone preview does not show the first day');
  check(await page.evaluate(() => document.documentElement.scrollWidth) <= 390, 'the phone preview is wider than the screen');
  await page.setViewportSize({ width: 1280, height: 800 });
  check((await page.locator('#import-skipped li').count()) === 1, 'the preview does not skip the email already used');
  await submit(page, 'form[action*="handler=Import"] button[type=submit]');
  await expectAlert(page);
  check((await page.locator('main').innerText()).includes('Rémi Gagnon'), 'the imported employee is not listed');
}, ['Add employees']);

step('Export the business data', async () => {
  const page = await open(owner.context, '/en/app/account');
  const response = await fetchAs(owner.context, await page.locator('#account-export').getAttribute('href'));
  const body = await response.body();
  check(body.length > 500, `the export is ${body.length} bytes`);
}, ['Sign up and set up the business']);

// "Sign out everywhere else" ends the other sessions (at their next recheck) and keeps this browser signed in.
step('Sign out everywhere else', async () => {
  const page = await open(owner.context, '/en/app/account');
  await submit(page, 'form[action*="handler=SignOutEverywhere" i] button[type=submit]');
  check(page.url().includes('/app/account'), `signing out everywhere else went to ${page.url()}`);
  check((await expectAlert(page, 'info')).includes('every other'), 'no message after signing out everywhere else');
  const app = await owner.context.request.get('/en/app', { maxRedirects: 0 });
  check(app.status() === 200, `this browser was signed out too (the app answered ${app.status()})`);
}, ['Sign up and set up the business']);

step('Sign out and back in', async () => {
  const page = await open(owner.context, '/en/app');
  // Below 1200 px the signed-in menu folds behind "Menu"; from 1200 px Sign out is under the account menu (roadmap #97).
  const menu = page.locator('.navbar-toggler');
  await (await menu.isVisible() ? menu : page.locator('#account-menu')).click();
  await submit(page, 'form[action*="signout" i] button[type=submit]');
  const after = await owner.context.request.get('/en/app', { maxRedirects: 0 });
  check(after.status() === 302 && (after.headers().location ?? '').includes('/account/signin'), 'the app still opens after signing out');
  await signIn(owner);
}, ['Sign up and set up the business']);

// Director decision 2026-12-14: the proof is offered before closing; the closing email links to a copy of the
// records that downloads without signing in until they are deleted.
step('Close the business', async () => {
  const page = await open(owner.context, '/en/app/account');
  const keep = page.locator('#close-keep-proof');
  check(await keep.locator('a[href*="/app/binder"]').count() + await keep.locator('a[href*="handler=Export"]').count() >= 1,
    'the close section does not offer the proof before closing');
  const zip = await (await fetchAs(owner.context, await keep.locator('a[href*="handler=Export"]').getAttribute('href'), 'application/zip')).body();
  check(zip.subarray(0, 2).toString() === 'PK', 'the export offered before closing is not a ZIP');
  const before = Date.now();
  await page.fill('input[name=ConfirmName]', business);
  await submit(page, 'form[action*="handler=Close"] button[type=submit]');
  check(page.url().includes('/account/closed'), `closing went to ${page.url()}`);
  const app = await owner.context.request.get('/en/app', { maxRedirects: 0 });
  check(app.status() === 302, 'the closed business still opens');
  // Quality loop round 1: a closed business's signing link says so and offers nothing ("Ask for a new link" crashed).
  if (kim.lastLink) {
    const closedLink = await open(employeeBrowser, kim.lastLink);
    check(await closedLink.locator('[data-business-closed]').count() === 1, 'a closed business\'s signing link does not say the business closed');
    check(await closedLink.locator('main form').count() === 0, 'a closed business\'s signing link still offers a form');
  }

  const mail = await mailTo(owner.email, before, /closed-download/);
  check(/deleted on/.test(mail), 'the closing email does not say when the records are deleted');
  const link = linkIn(mail, '/en/closed-download/');
  const download = await open(visitor, link);
  const records = download.locator('#closed-download');
  check(await records.count() === 1, 'the link in the closing email does not offer the download');
  const copy = await (await fetchAs(visitor, await records.getAttribute('href'), 'application/zip')).body();
  check(copy.subarray(0, 2).toString() === 'PK', 'the copy of the records is not a ZIP');
  const wrong = await open(visitor, link.replace(/closed-download\/[^/?#]+/, 'closed-download/not-a-real-token'));
  check(await wrong.locator('#closed-download').count() === 0, 'a made-up link offers a download');
}, ['Sign up and set up the business']);

// Quality loop round 2 (UI): a new owner's shortest path to a first signature, on the Québec site in French. The
// checklist opens the "Start here" policy's form; the adopted policy adds the first person; the message's "Envoyer
// pour signature" sends their link at once. Email first (Director decision 2026-12-16): the email box is not marked
// optional and paper is the small "Pas de courriel?" path, still there.
const shortOwner = { email: `e2e-check-short-${suffix}@example.com` };
const shortHire = { name: 'Jordan Roy', email: `e2e-check-short-emp-${suffix}@example.com` };
step('Quality loop round 2: checklist, policy, first person and send in four screens', async () => {
  shortOwner.context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: quebecBase });
  const page = await signIn(shortOwner, 'fr');
  await setUpBusiness(page, `E2E check short ${suffix}`, 'fr');
  check(await page.locator('#checklist a.checklist-go[href*="/app/policies?start=true"]').count() === 1, 'the checklist does not open the first policy directly');
  await submit(page, '#checklist a.checklist-go[href*="start=true"]');
  check(/\/fr\/app\/policy\/[a-z_]+$/.test(new URL(page.url()).pathname), `the checklist's first step went to ${page.url()}`);
  for (const box of await page.locator('#policy-form input:not([type]), #policy-form input[type=text], #policy-form textarea').all())
    if (await box.isVisible() && !(await box.inputValue())) await box.fill((await box.getAttribute('id')) === 'field-alternate_name' ? 'Deuxième personne' : 'Valeur de test');
  // Quality loop round 3: the owner double-clicks every button of the path (LR3-01, LR3-02, LR3-05).
  await doubleSubmit(page, '#policy-form button[formaction*="handler=Adopt"]');
  check(page.url().includes('/app/policydocument/'), `adopting went to ${page.url()}`);
  const adoptedPath = new URL(page.url()).pathname;
  const quick = '[data-just-adopted] form[data-quick-add]';
  check(squash(await page.locator(`${quick} label[for=Email]`).innerText()) === 'Courriel', 'the email box is not simply "Courriel"');
  check((await page.locator(`${quick} #EmailHelp`).innerText()).includes('Pas de courriel?'), 'the email box does not offer the "Pas de courriel?" path');
  check(await page.inputValue(`${quick} #Language`) === 'fr', 'the short add form does not start in French on the French page');
  await page.fill(`${quick} #FullName`, shortHire.name);
  await page.fill(`${quick} #Email`, shortHire.email);
  // Quality round 3: "Ajouter et envoyer pour signature" adds and sends at once (before: the staff page, then "Envoyer").
  check(squash(await page.locator(`${quick} button[data-add-send]`).innerText()) === 'Ajouter et envoyer pour signature', 'the first person\'s button does not say it sends');
  const before = Date.now();
  await doubleSubmit(page, `${quick} button[type=submit]`);
  check(/\/fr\/app\/signatures$/.test(new URL(page.url()).pathname), `"Ajouter et envoyer pour signature" went to ${page.url()}`);
  check((await expectAlert(page)).includes('Envoyé à 1 personne'), 'the send is not confirmed');
  linkIn(await mailTo(shortHire.email, before, /\/fr\/sign\//), '/fr/sign/');
  await sleep(3000);
  check(mailsTo(shortHire.email, before) === 1, `${shortHire.name} got ${mailsTo(shortHire.email, before)} signing emails for one double click`);
  // Once a policy is adopted, the same link shows the list. Paper stays: a "Pas de courriel?" path under the name.
  const list = await open(shortOwner.context, '/fr/app/policies?start=true');
  check(new URL(list.url()).pathname === '/fr/app/policies', `after a first policy, ?start=true went to ${list.url()}`);
  const adopted = await open(shortOwner.context, adoptedPath);
  const id = (await adopted.locator('[id^="employee-"]', { hasText: shortHire.name }).first().getAttribute('id')).replace('employee-', '');
  check((await adopted.locator(`#employee-${id} details summary`).innerText()).startsWith('Pas de courriel?'), 'the paper path is not "Pas de courriel?"');
  check(await adopted.locator(`[id^="employee-"]:has-text("${shortHire.name}")`).count() === 1, `${shortHire.name} is on the policy page more than once`);
  check(await adopted.locator(`#employee-${id} [data-paper-form]`).count() === 1, 'the paper signature form is gone');
});

// Quality loop round 3 (UI): on the Ontario site in English, the set-up questions open the "Start here" policy's form
// (a note says the business is set up and links to the dashboard); on the adopted policy, "Add and send to sign" adds
// the first person and emails their link at once; with no address the same button says "Add" and sends nothing. Then
// the printed policy and sign-off sheet never name Complice (owner rule 2026-12-16): 8 screens and 7 clicks in all.
const r3Owner = { email: `e2e-check-r3-${suffix}@example.com` };
const r3Hire = { name: 'Sam Lee', email: `e2e-check-r3-emp-${suffix}@example.com` };
step('Quality loop round 3: set-up opens the first policy, add and send in one step', async () => {
  r3Owner.context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base });
  const page = await signIn(r3Owner, 'en');
  check(page.url().includes('/app/business'), `a new owner landed on ${page.url()}`);
  await page.fill('input[name=LegalName]', `E2E check r3 ${suffix}`);
  for (const name of [...new Set(await page.$$eval('form input[type=radio][name^="Answers["]', inputs => inputs.map(i => i.name)))]) {
    const yes = page.locator(`input[name="${name}"][value="yes"]`);
    await (name.includes('all_in_province') && await yes.count() ? yes : page.locator(`input[name="${name}"]`).first()).check();
  }
  await submit(page, 'main form button[type=submit]');
  check(/^\/en\/app\/policy\/[a-z_]+$/.test(new URL(page.url()).pathname), `set-up went to ${page.url()}, not the first policy's form`);
  check(squash(await page.locator('[data-just-set-up]').innerText()) === 'Your business is set up. First step: fill in and adopt this policy. Your list of rules is on the dashboard.',
    'the first policy form does not say the business is set up');
  for (const box of await page.locator('#policy-form input:not([type]), #policy-form input[type=text], #policy-form textarea').all())
    if (await box.isVisible() && !(await box.inputValue()) && await box.getAttribute('required') !== null) await box.fill('Alex Martin');
  await submit(page, '#policy-form button[formaction*="handler=Adopt"]');
  check(page.url().includes('/app/policydocument/'), `adopting went to ${page.url()}`);
  const adoptedPath = new URL(page.url()).pathname;
  const quick = '[data-just-adopted] form[data-quick-add]';
  const button = page.locator(`${quick} button[data-add-send]`);
  check(squash(await button.innerText()) === 'Add', 'with the email box empty, the first person\'s button does not say "Add"');
  await page.fill(`${quick} #FullName`, r3Hire.name);
  await page.fill(`${quick} #Email`, r3Hire.email);
  check(squash(await button.innerText()) === 'Add and send to sign', 'with an email address, the button does not say "Add and send to sign"');
  const before = Date.now();
  await submit(page, `${quick} button[type=submit]`);
  check(new URL(page.url()).pathname === '/en/app/signatures', `"Add and send to sign" went to ${page.url()}`);
  check((await expectAlert(page)).includes('Sent to 1 person'), 'the send is not confirmed');
  linkIn(await mailTo(r3Hire.email, before, /\/en\/sign\//), '/en/sign/');
  // A second person without an address: added only, nothing sent, the staff page with the other ways to sign.
  const staff = await open(r3Owner.context, '/en/app/employees');
  await staff.fill('form[action*="handler=Add"] #FullName', 'Kim Noemail');
  await submit(staff, 'form[action*="handler=Add"] button[type=submit]');
  await addedId(staff, 'Kim Noemail');

  // Printed (print media): the adopted policy and its sign-off sheet never name Complice.
  const printed = await open(r3Owner.context, adoptedPath);
  await printed.emulateMedia({ media: 'print' });
  const policyText = await printed.locator('body').innerText();
  check(!policyText.includes('Complice'), 'the printed policy names Complice');
  check(policyText.includes('Template provided for information'), 'the printed policy lost its "information, not legal advice" notice');
  const sheet = await open(r3Owner.context, adoptedPath.replace('/policydocument/', '/signoffsheet/'));
  await sheet.emulateMedia({ media: 'print' });
  check(!(await sheet.locator('body').innerText()).includes('Complice'), 'the printed sign-off sheet names Complice');
});

// Pre-pilot fixes A (QA pre-pilot M-01, M-02, m-01, m-02): a Québec business whose name ends with "inc." adopts the
// harassment policy and sends it to Alex and Chloé. Later the same day it adopts the action plan: both start checked on
// "Signatures par personne" (the plan was not in their email) and one click sends both the new email. Right after, both
// start unchecked, and a send with nobody checked is a neutral note, not a green "Envoyé à 0 personne". The plan says
// « Adoption enregistrée », a one-line "- " answer prints as a list item, and no text or email has "inc..".
const m01Owner = { email: `e2e-check-m01-${suffix}@example.com` };
const m01People = [
  { name: 'Alex Tremblay', email: `e2e-check-m01-alex-${suffix}@example.com` },
  { name: 'Chloé Gagnon', email: `e2e-check-m01-chloe-${suffix}@example.com` },
];
step('Pre-pilot fixes A: a policy adopted later the same day is sent to everyone (Québec, French)', async () => {
  m01Owner.context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: quebecBase });
  const page = await signIn(m01Owner, 'fr');
  await setUpBusiness(page, `E2E check Café Belle-Rive ${suffix} inc.`, 'fr');
  async function adopt(code, multiLine) {
    const form = await open(m01Owner.context, `/fr/app/policy/${code}`);
    for (const box of await form.locator('#policy-form input:not([type]), #policy-form input[type=text], #policy-form textarea').all()) {
      if (!(await box.isVisible()) || await box.inputValue()) continue;
      await box.fill(await box.evaluate(b => b.tagName === 'TEXTAREA') ? multiLine : (await box.getAttribute('id')) === 'field-alternate_name' ? 'Deuxième personne' : 'Valeur de test');
    }
    await submit(form, '#policy-form button[formaction*="handler=Adopt"]');
    check(form.url().includes(`/app/policydocument/${code}`), `adopting ${code} went to ${form.url()}`);
    return form;
  }

  // Policy A, emailed to both.
  const first = await adopt('harassment_policy', '- Plancher glissant\n- Charges lourdes');
  const quick = '[data-just-adopted] form[data-quick-add]';
  await first.fill(`${quick} #FullName`, m01People[0].name);
  await first.fill(`${quick} #Email`, m01People[0].email);
  let before = Date.now();
  await submit(first, `${quick} button[type=submit]`);
  check((await expectAlert(first)).includes('Envoyé à 1 personne'), 'the first send is not confirmed');
  const staff = await open(m01Owner.context, '/fr/app/employees');
  await staff.fill('form[action*="handler=Add"] #FullName', m01People[1].name);
  await staff.fill('form[action*="handler=Add"] #Email', m01People[1].email);
  await submit(staff, 'form[action*="handler=Add"] button[type=submit]');
  const ids = {};
  for (const person of m01People) {
    const row = (await open(m01Owner.context, '/fr/app/signatures')).locator('[data-person]', { hasText: person.name });
    ids[person.name] = await row.getAttribute('data-person');
  }
  const [alex, chloe] = m01People.map(p => ids[p.name]);
  await sleep(2000);
  let signatures = await open(m01Owner.context, '/fr/app/signatures');
  check(!(await signatures.isChecked(`#send-${alex}`)), 'Alex, emailed this policy minutes ago, starts checked');
  check(await signatures.isChecked(`#send-${chloe}`), 'Chloé, never emailed, starts unchecked');
  await submit(signatures, '#send-form button[type=submit]');
  check((await expectAlert(signatures)).includes('Envoyé à 1 personne'), 'Chloé was not sent the first policy');
  for (const person of m01People) {
    const mail = await mailTo(person.email, before, /\/fr\/sign\//);
    check(!/inc\.\./.test(mail), `the email to ${person.name} has "inc.." after the business name`);
  }

  // Later the same day: the action plan (masculine), with one-line "- " answers.
  const plan = await adopt('prevention_action_plan', '- Coupures : gants, priorité haute');
  const planText = squash(await plan.locator('main').innerText());
  check(planText.includes('Adoption enregistrée.') && !planText.includes('Politique adoptée'), 'the adopted action plan still reads « Politique adoptée »');
  const items = (await plan.locator('.policy-document li').allInnerTexts()).map(t => t.replace(/\s+/g, ' ').trim());
  check(items.includes('Coupures : gants, priorité haute'), 'a one-line "- " answer is not a list item');
  check(!(await plan.locator('.policy-document').innerText()).includes('- Coupures'), 'a one-line answer keeps its dash in the plan');
  check(!(await plan.locator('.policy-document').innerText()).includes('inc..'), 'the plan has "inc.." after the business name');

  await sleep(2000);
  signatures = await open(m01Owner.context, '/fr/app/signatures');
  for (const id of [alex, chloe]) {
    check(await signatures.isChecked(`#send-${id}`), `person ${id}, emailed before the plan was adopted, starts unchecked`);
    check(await signatures.locator(`#person-${id} [data-last-emailed][data-new-since]`).count() === 1, `person ${id} does not say something new is to sign`);
  }
  before = Date.now();
  await submit(signatures, '#send-form button[type=submit]');
  const sent = await expectAlert(signatures);
  check(sent.startsWith('Envoyé à 2 personnes'), `the send of the plan reads "${sent}"`);
  for (const person of m01People) {
    const mail = await mailTo(person.email, before, /\/fr\/sign\//);
    check(!/nous vous rappelons/i.test(mail), `the email to ${person.name} for the new plan is worded as a reminder`);
  }

  // Both were just emailed with nothing new since: unchecked, and sending nobody is a neutral note.
  await sleep(2000);
  signatures = await open(m01Owner.context, '/fr/app/signatures');
  check(!(await signatures.isChecked(`#send-${alex}`)) && !(await signatures.isChecked(`#send-${chloe}`)), 'people just emailed start checked again');
  before = Date.now();
  await submit(signatures, '#send-form button[type=submit]');
  check(await signatures.locator('.alert-success').count() === 0, 'sending to nobody shows a green success');
  const note = await expectAlert(signatures, 'info');
  check(note.startsWith('Aucun courriel n\'a été envoyé.') && note.includes('Alex Tremblay') && note.includes('24 heures'),
    `the note after sending to nobody reads "${note}"`);
  await sleep(1500);
  check(mailsTo(m01People[0].email, before) + mailsTo(m01People[1].email, before) === 0, 'sending with nobody checked emailed someone');
});

// Owner report (quality round 3, Director decision): on both sites the signed-in header names the business (the
// Account button's label on a laptop, a muted line cut with an ellipsis on a phone); "Business profile" is the Account
// menu's first item; the profile page says so, and saving goes back to the page it was opened from.
step('Owner report: the header names the business and opens its profile', async () => {
  for (const [who, language, name, label, saved] of [
    [r3Owner, 'en', `E2E check r3 ${suffix}`, 'Business profile', 'Your business profile is saved.'],
    [quebecOwner, 'fr', quebecBusiness, "Profil de l'entreprise", 'Le profil de votre entreprise est enregistré.']]) {
    const page = await who.context.newPage();
    lastPage = page;
    await useWideFont(page);
    try {
      await page.setViewportSize({ width: 1280, height: 900 });
      await page.goto(`/${language}/app/training`);
      const shown = page.locator('#account-menu [data-header-business]');
      check(squash(await shown.innerText()) === name, `the ${language} header does not name the business: "${await shown.innerText()}"`);
      check(await page.locator('#account-menu').getAttribute('title') === name, 'the Account button has no title with the whole name');
      const tops = await page.$$eval('#site-menu > .navbar-nav > .nav-item', items => [...new Set(items.filter(i => i.offsetParent !== null).map(i => Math.round(i.getBoundingClientRect().top)))]);
      check(tops.length === 1, `with the business name, the ${language} signed-in menu is on ${tops.length} rows at 1280 px`);
      await page.click('#account-menu');
      const first = page.locator('.account-menu .dropdown-menu.show li').first().locator('a');
      check(squash(await first.innerText()) === label && await first.getAttribute('data-nav-business') !== null, `the Account menu's first item is "${await first.innerText()}"`);
      await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), first.click()]);
      check(new URL(page.url()).pathname === `/${language}/app/business`, `"${label}" went to ${page.url()}`);
      check(squash(await page.locator('main h1').innerText()) === label, `the profile page's title is "${await page.locator('main h1').innerText()}"`);
      await submit(page, 'main form button[type=submit]');
      check(new URL(page.url()).pathname === `/${language}/app/training`, `saving the profile went to ${page.url()}, not back to the training page`);
      const message = squash(await page.locator('[data-business-saved]').innerText());
      check(message === saved, `the saved message reads "${message}"`);
      // On a phone: a muted line under the header, cut with an ellipsis, nothing wider than the screen.
      await page.setViewportSize({ width: 360, height: 800 });
      await page.goto(`/${language}/app/training`);
      const line = page.locator('p.navbar-business[data-header-business]');
      check(await line.isVisible() && squash(await line.innerText()) === name, `the ${language} phone header does not name the business`);
      check(await line.evaluate(p => getComputedStyle(p).textOverflow) === 'ellipsis', 'the phone line is not cut with an ellipsis');
      const width = await page.evaluate(() => document.documentElement.scrollWidth);
      check(width <= 360, `the ${language} app page is ${width} px wide on a 360 px phone`);
    } finally { await page.close(); }
  }
}, ['Quality loop round 3: set-up opens the first policy, add and send in one step', 'Québec site: French first, Québec rules and sign-up']);

// Roadmap #108 and #109 (step 1): a business brings its own policies as PDFs, several at once. A new owner in each
// province uploads four, sees a Word file refused, removes one draft, adopts the three others in one click with a
// review every 24 months; an employee signs one on a phone, the PDF drawn page by page; the binder lists all three.
for (const [where, language, siteBase] of [['on', 'en', base], ['qc', 'fr', quebecBase]]) {
  const pdfOwner = { email: `e2e-check-pdfs-${where}-${suffix}@example.com` };
  const worker = { name: where === 'qc' ? 'Camille Gagnon' : 'Alex Morgan', email: `e2e-check-pdfs-emp-${where}-${suffix}@example.com` };
  const names = where === 'qc'
    ? ['Code de conduite', 'Politique sur les vacances', 'Utilisation des véhicules', 'Brouillon à retirer']
    : ['Code of conduct', 'Vacation policy', 'Vehicle use', 'Draft to remove'];
  const files = names.map((name, i) => ({ name: `${name}.pdf`, mimeType: 'application/pdf', buffer: contractPdf(i + 1) }));
  const hashes = files.map(f => crypto.createHash('sha256').update(f.buffer).digest('hex'));
  step(`Own policies as PDFs (${where === 'qc' ? 'Québec' : 'Ontario'}): upload several, adopt all, sign on a phone, binder`, async () => {
    pdfOwner.context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: siteBase });
    const start = await signIn(pdfOwner, language);
    await setUpBusiness(start, `E2E check pdfs ${where} ${suffix}`, language);
    // QA pre-pilot m-09: the signer named in key people is who adopted the PDF policies, not the login email.
    const signerName = where === 'qc' ? 'Mélanie Roy' : 'Priya Shah';
    const keyPeople = await open(pdfOwner.context, `/${language}/app/key-people`);
    await keyPeople.fill('#name-signer', signerName);
    await submit(keyPeople, 'main form button[type=submit]');
    const add = await open(pdfOwner.context, `/${language}/app/employees`);
    const form = 'form[action*="handler=Add"]';
    await add.fill(`${form} #FullName`, worker.name);
    await add.fill(`${form} #Email`, worker.email);
    await add.selectOption(`${form} #Language`, language);
    await submit(add, `${form} button[type=submit]`);
    worker.id = await addedId(add, worker.name);

    const policies = await open(pdfOwner.context, `/${language}/app/policies`);
    await submit(policies, '[data-add-pdfs]');
    check(new URL(policies.url()).pathname === `/${language}/app/ownpolicypdfs`, `"Add several PDFs" went to ${policies.url()}`);
    const page = policies;
    check(await page.locator('#Files[multiple][data-max-bytes]').count() === 1, 'the upload does not take several files with their size limit');
    // A Word file is refused by name, with the contract upload's message; nothing becomes a draft.
    await page.setInputFiles('#Files', [{ name: 'notes.docx', mimeType: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', buffer: Buffer.from('PK\u0003\u0004 not a pdf') }]);
    await submit(page, '[data-own-pdfs-upload] button[type=submit]');
    const refused = squash(await page.locator('[data-own-pdfs-refused]').innerText());
    check(refused.includes('notes.docx'), `the Word file is not refused by name: "${refused}"`);
    check(await page.locator('[data-draft]').count() === 0, 'a refused file became a draft');
    // Four PDFs at once: four drafts named after their files, in the page's language by default.
    await page.setInputFiles('#Files', files);
    await submit(page, '[data-own-pdfs-upload] button[type=submit]');
    check(await page.locator('[data-own-pdfs-message]').count() === 1, 'the upload is not confirmed');
    const titles = await page.locator('[data-draft-title]').evaluateAll(inputs => inputs.map(i => i.value));
    check(names.every(n => titles.includes(n)) && titles.length === 4, `the drafts are titled ${JSON.stringify(titles)}`);
    const languages = await page.locator('[data-draft] select[data-pdf-language]').evaluateAll(s => s.map(x => x.value));
    check(languages.every(l => l === language), `the drafts' languages start as ${JSON.stringify(languages)}`);
    check(await page.locator('[data-adopt-all]').count() === 1 && await page.locator('[data-own-pdf]').count() === 0, 'drafts are adopted before "Adopt all"');
    // An edited title survives removing another draft.
    const first = page.locator('[data-draft]', { has: page.locator(`[data-draft-title][value="${names[0]}"]`) });
    const edited = `${names[0]} 2027`;
    await first.locator('[data-draft-title]').fill(edited);
    await submit(page, `[data-draft]:has([data-draft-title][value="${names[3]}"]) [data-draft-remove]`);
    const left = await page.locator('[data-draft-title]').evaluateAll(inputs => inputs.map(i => i.value));
    check(left.length === 3 && left.includes(edited) && !left.includes(names[3]), `after removing a draft the titles are ${JSON.stringify(left)}`);
    // Adopt all, with a review every 24 months (the owner's own choice).
    await page.selectOption('[data-own-pdfs-review] select[data-review-months]', '24');
    await submit(page, '[data-adopt-all]');
    check(new URL(page.url()).pathname === `/${language}/app/policies`, `"Adopt all" went to ${page.url()}`);
    await expectAlert(page);
    check(await page.locator('#own [data-own-pdf]').count() === 3, `the policies page lists ${await page.locator('#own [data-own-pdf]').count()} PDF policies, not 3`);
    const ownText = await page.locator('#own').innerText();
    check([edited, names[1], names[2]].every(t => ownText.includes(t)) && !ownText.includes(names[3]), 'the policies page does not list the three adopted PDFs by title');
    check(await page.locator('#own [data-own-review]').count() === 3, 'the adopted PDFs do not show their next review');

    // The employee signs the first policy of the link on a phone; the PDF is drawn and is the uploaded file.
    const before = Date.now();
    await sendForSignature(pdfOwner.context, language, worker.id);
    const link = linkIn(await mailTo(worker.email, before, new RegExp(`/${language}/sign/`)), `/${language}/sign/`);
    const phone = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: siteBase, viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
    try {
      const sign = await phone.newPage();
      lastPage = sign;
      await sign.goto(link, { waitUntil: 'load' });
      await sign.locator('[data-pdf-view][data-rendered="1"] .pdf-view-page canvas').first().waitFor({ timeout: 20000 });
      check(await sign.evaluate(() => document.documentElement.scrollWidth) <= 390, 'the PDF policy is wider than the phone');
      const shown = await pdfFacts(sign, await sign.locator('[data-pdf-open]').getAttribute('href'));
      check(shown.status === 200 && (shown.type ?? '').includes('application/pdf'), `the policy file answered ${shown.status} ${shown.type}`);
      check(hashes.slice(0, 3).includes(shown.hash), 'the PDF shown is not one of the files uploaded, byte for byte');
      check(await sign.locator('.pdf-view-page canvas').count() === shown.pages, 'not every page of the PDF is drawn');
      // QA pre-pilot m-09: "(1 page)", "(2 pages)".
      const opener = squash(await sign.locator('[data-pdf-open]').innerText());
      const pagesWord = shown.pages > 1 ? 'pages' : 'page';
      check(opener.endsWith(`(${shown.pages} ${pagesWord})`), `the PDF link reads "${opener}" for ${shown.pages} page(s)`);
      await sign.check('input[type=checkbox][name=Confirmed]');
      await sign.fill('input[name=TypedName]', worker.name);
      await submit(sign, 'main form button[type=submit]');
      check(await sign.locator('[data-just-signed]').count() === 1, 'the signature of the PDF policy is not confirmed');
    } finally { await phone.close(); }

    // QA pre-pilot m-09: on the owner's side the signed PDF is offered as a PDF (not "exact text (.txt)"), and the
    // policy was adopted by the signer named in key people.
    const person = await open(pdfOwner.context, `/${language}/app/employee/${worker.id}`);
    const fileLink = squash(await person.locator('[data-signed-text]').first().innerText());
    check(fileLink === (language === 'fr' ? 'Fichier signé (PDF)' : 'File signed (PDF)'), `the signed PDF is offered as "${fileLink}"`);
    const policyCode = (await person.locator('[data-policy^="own-"]').first().getAttribute('data-policy'));
    const policyPage = await open(pdfOwner.context, `/${language}/app/policydocument/${policyCode}`);
    const adoptedBy = squash(await policyPage.locator('[data-adopted-by]').innerText());
    check(adoptedBy.includes(signerName) && !adoptedBy.includes('@'), `the PDF policy reads "${adoptedBy}"`);

    // The binder lists the three policies, and who signed.
    const binder = await pdfFacts(await open(pdfOwner.context, `/${language}/app`), `/${language}/app/binder`);
    check(binder.status === 200 && binder.type.includes('application/pdf'), `the binder answered ${binder.status} ${binder.type}`);
    const text = squash(binder.texts.join(' '));
    check([edited, names[1], names[2]].every(t => text.includes(t)), 'the binder does not list the three PDF policies');
    check(text.includes(worker.name), 'the binder does not name the employee who signed');
    check(!text.includes(names[3]), 'the binder lists the removed draft');
  });
}

// Quality round 5: an own policy whose text names the business ({{business_name}}) keeps, once signed, the name it was
// signed with: after the business is renamed, its page and the signature certificate still show the text signed.
const r5Owner = { email: `e2e-check-r5-${suffix}@example.com` };
const r5Hire = { name: 'Rae Fortin', email: `e2e-check-r5-emp-${suffix}@example.com` };
step('Quality round 5: an own policy naming the business keeps its signed text after a rename', async () => {
  r5Owner.context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base });
  const before = `E2E check r5 ${suffix} Old Name`;
  const after = `E2E check r5 ${suffix} New Name`;
  await setUpBusiness(await signIn(r5Owner, 'en'), before);
  const own = await open(r5Owner.context, '/en/app/ownpolicy');
  await own.fill('#TitleEn', 'Shoes');
  await own.fill('#BodyEn', '## Shoes\n{{business_name}} asks everyone to wear closed shoes.');
  await submit(own, '#own-policy-form button[type=submit]');
  const code = own.url().match(/\/app\/policydocument\/(own-\d+)/)?.[1];
  check(code, `saving the own policy went to ${own.url()}`);
  check((await own.locator('main').innerText()).includes(`${before} asks everyone`), 'the own policy does not show the business name');

  const staff = await open(r5Owner.context, '/en/app/employees');
  await staff.fill('form[action*="handler=Add"] #FullName', r5Hire.name);
  await staff.fill('form[action*="handler=Add"] #Email', r5Hire.email);
  await submit(staff, 'form[action*="handler=Add"] button[type=submit]');
  r5Hire.id = await addedId(staff, r5Hire.name);
  const sent = Date.now();
  await sendForSignature(r5Owner.context, 'en', r5Hire.id);
  const link = linkIn(await mailTo(r5Hire.email, sent, /\/en\/sign\//), '/en/sign/');
  const signer = await employeeBrowser.newPage();
  try {
    lastPage = signer;
    await signer.goto(link, { waitUntil: 'load' });
    check((await signer.locator('main').innerText()).includes(`${before} asks everyone`), 'the signing page does not show the business name');
    await signer.check('input[type=checkbox][name=Confirmed]');
    await signer.fill('input[name=TypedName]', r5Hire.name);
    await submit(signer, 'main form button[type=submit]');
    check(await signer.locator('[data-just-signed], [data-all-signed]').count() >= 1, 'the signature is not confirmed');
  } finally { await signer.close(); }

  const certificate = async () => {
    const page = await open(r5Owner.context, `/en/app/policydocument/${code}`);
    const facts = await pdfFacts(page, await page.locator(`#employee-${r5Hire.id} [data-certificate]`).getAttribute('href'));
    check(facts.status === 200, `the certificate answered ${facts.status}`);
    return { page, text: squash(facts.texts.join(' ')) };
  };
  const signed = await certificate();
  check(signed.text.includes(`${before} asks everyone`) && !signed.text.includes('does not give the fingerprint'), 'the certificate does not print the text signed');

  const profile = await open(r5Owner.context, '/en/app/business');
  await profile.fill('input[name=LegalName]', after);
  await submit(profile, 'main form button[type=submit]');
  // QA pre-pilot m-08: the save says, once, that the adopted policies keep the name they were signed with and how
  // to update one; the policies page says it once more, then it is gone. Nothing is changed in the policies.
  const renamedNote = 'Your adopted policies keep the business name they were adopted and signed with';
  check((await profile.locator('[data-renamed-note]').innerText()).includes(renamedNote), 'saving the new name does not say the adopted policies keep theirs');
  const policiesAfter = await open(r5Owner.context, '/en/app/policies');
  check((await policiesAfter.locator('[data-renamed-note]').innerText()).includes('adopt it again'), 'the policies page does not say how to use the new name');
  await policiesAfter.reload({ waitUntil: 'load' });
  check(await policiesAfter.locator('[data-renamed-note]').count() === 0, 'the rename note shows again on the policies page');
  const renamed = await certificate();
  check(renamed.text.includes(`${before} asks everyone`), 'after the rename, the certificate does not print the text signed');
  check(!renamed.text.includes('does not give the fingerprint'), 'after the rename, the certificate says the text no longer matches');
  check(!renamed.text.includes(`${after} asks everyone`), 'after the rename, the certificate prints a text that was not signed');
  check((await renamed.page.locator('main').innerText()).includes(`${before} asks everyone`), 'after the rename, the adopted policy shows another text');
});

// Quality round 5: an accountant's French menu (with Clients) stays one row on a 1280 px laptop, with the wide font,
// with no client open, on a client, and for a firm that set up its own business first (its name on the Account button).
const r5Firm = { email: `e2e-check-r5-cpa-${suffix}@example.com` };
step('Quality round 5: the accountant\'s French menu is one row at 1280 px', async () => {
  const rows = async (page, where) => {
    await checkWideFont(page);
    check(await page.locator('#site-menu > .navbar-nav > .nav-item > a[href$="/app/clients"]').first().isVisible(), `the Clients link is not in the menu ${where}`);
    const tops = await page.$$eval('#site-menu > .navbar-nav > .nav-item', items => [...new Set(items.filter(i => i.offsetParent !== null).map(i => Math.round(i.getBoundingClientRect().top)))]);
    check(tops.length === 1, `the accountant's French menu is on ${tops.length} rows at 1280 px ${where}`);
    const wide = await page.evaluate(() => document.documentElement.scrollWidth);
    check(wide <= 1280, `the page is ${wide} px wide at 1280 px ${where}`);
  };
  const page = await accountant.context.newPage();
  lastPage = page;
  await useWideFont(page);
  try {
    await page.setViewportSize({ width: 1280, height: 900 });
    await page.goto('/fr/app/clients');
    await rows(page, 'with no client open');
    await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.locator('form[action*="handler=Open"]:has(input[name=tenantId]) button[type=submit]').first().click()]);
    await page.goto('/fr/app/training');
    check(await page.locator('#client-bar').count() === 1, 'the client did not open');
    await rows(page, 'on a client');
    await page.goto('/fr/app/clients');
    await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.locator('form[action*="handler=Open"]:not(:has(input[name=tenantId])) button[type=submit]').first().click()]);
  } finally { await page.close(); }

  r5Firm.context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base });
  await setUpBusiness(await signIn(r5Firm, 'fr'), `E2E check r5 ${suffix} Cabinet comptable Lévesque-Bélanger`, 'fr');
  const clients = await open(r5Firm.context, '/fr/app/clients');
  await clients.fill('input[name=PracticeName]', `E2E check r5 ${suffix} CPA`);
  await submit(clients, 'form[action*="handler=Save"] button[type=submit]');
  const firm = await r5Firm.context.newPage();
  lastPage = firm;
  await useWideFont(firm);
  try {
    await firm.setViewportSize({ width: 1280, height: 900 });
    await firm.goto('/fr/app/training');
    check(await firm.locator('#account-menu [data-header-business]').count() === 1, 'the firm\'s own business is not named on the Account button');
    await rows(firm, 'with the firm\'s own business name');
  } finally { await firm.close(); }
}, ['Accountant: set up a client and hand it to its owner']);

// Quality round 7 (docs/qa/quality-loop.md): the owner types their own harassment policy and says it meets the
// harassment obligation. Our template's card then says "Replaced by your own policy" (grey, linking to it), never
// "Start here", and offers our template only as "Use our template instead"; in French too. Removing the own policy
// brings back "may apply" and "Fill in and adopt".
const r7Owner = { email: `e2e-check-r7-${suffix}@example.com` };
step('Quality round 7: an own harassment policy covers our template on the policies page', async () => {
  r7Owner.context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base });
  await setUpBusiness(await signIn(r7Owner, 'en'), `E2E check r7 ${suffix} Bakery`);
  const card = (page, language) => page.locator('.list-group-item').filter({ has: page.locator(`a[href="/${language}/app/policy/harassment_policy"]`) });

  const own = await open(r7Owner.context, '/en/app/ownpolicy');
  await own.fill('#TitleEn', 'Respect at work');
  await own.fill('#BodyEn', '## Respect at work\nWe do not accept harassment of any kind.');
  await own.selectOption('#ObligationCode', 'harassment_policy');
  await own.check('#Attest');   // the owner's own statement that it meets the obligation
  await submit(own, '#own-policy-form button[type=submit]');
  const code = own.url().match(/\/app\/policydocument\/(own-\d+)/)?.[1];
  check(code, `saving the own policy went to ${own.url()}`);

  const policies = await open(r7Owner.context, '/en/app/policies');
  const covered = card(policies, 'en');
  check(await covered.count() === 1, 'the harassment template has no card');
  const line = covered.locator('[data-covered-by-own="harassment_policy"]');
  check(squash(await line.innerText()).startsWith('Replaced by your own policy “Respect at work”'), `the covered line says: ${await line.innerText()}`);
  check(await line.locator(`a[href="/en/app/policydocument/${code}"]`).count() === 1, 'the covered line does not link to the own policy');
  check(await covered.locator('[data-start-here]').count() === 0, 'a covered template is "Start here"');
  check(!(await covered.innerText()).includes('May apply'), 'a covered template still says it may apply (required)');
  check(squash(await covered.locator('[data-use-template-instead]').innerText()) === 'Use our template instead', 'the covered template\'s button is not "Use our template instead"');
  check(await policies.locator('[data-start-here]').count() === 1, 'no other template is "Start here"');

  const french = await open(r7Owner.context, '/fr/app/policies');
  const frLine = squash(await card(french, 'fr').locator('[data-covered-by-own="harassment_policy"]').innerText());
  check(frLine.startsWith('Remplacé par votre propre politique « Respect at work »'), `the French covered line says: ${frLine}`);
  check(squash(await card(french, 'fr').locator('[data-use-template-instead]').innerText()) === 'Utiliser plutôt notre modèle', 'the French button is not "Utiliser plutôt notre modèle"');

  const remove = await open(r7Owner.context, `/en/app/ownpolicy/${code.slice(4)}`);
  await submit(remove, 'form[action*="handler=Remove"] button[type=submit]');
  await expectAlert(remove);
  const after = await open(r7Owner.context, '/en/app/policies');
  const again = card(after, 'en');
  check(await again.locator('[data-covered-by-own]').count() === 0, 'the removed own policy still covers the template');
  check((await again.innerText()).includes('May apply') && (await again.innerText()).includes('Fill in and adopt'), 'after removing the own policy, the template is not required again');

  // Quality round 8: the obligation it covered is back to do, and its history says why, in the page's language.
  const obligation = await open(r7Owner.context, '/en/app/obligation/harassment_policy');
  const history = squash(await obligation.locator('main').innerText());
  check(history.includes('Own policy removed: Respect at work'), 'the obligation history does not say the own policy was removed');
  check(history.includes('Own policy: Respect at work'), 'the obligation history does not show the own policy it was done with');
  const frObligation = squash(await (await open(r7Owner.context, '/fr/app/obligation/harassment_policy')).locator('main').innerText());
  check(frObligation.includes('Politique de l\'entreprise retirée : Respect at work'), 'the French obligation history does not translate the removal note');
});

// Timed test 2026-12-18 (QT18-01, QT18-02): an owner adds three people one after the other, then clicks "Send for
// signature" in the message: all three are named, counted and emailed (it used to email the last one only). The next
// page leads back to adding staff; someone added after that is sent alone, the others being emailed minutes ago.
const r9Owner = { email: `e2e-check-r9-${suffix}@example.com` };
step('Quality round 9: Send for signature after adding several people emails all of them', async () => {
  r9Owner.context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base });
  await setUpBusiness(await signIn(r9Owner, 'en'), `E2E check r9 ${suffix} Shop`);
  const own = await open(r9Owner.context, '/en/app/ownpolicy');
  await own.fill('#TitleEn', 'Opening the shop');
  await own.fill('#BodyEn', '## Opening the shop\nTwo people open the shop together.');
  await submit(own, '#own-policy-form button[type=submit]');
  const form = 'form[action*="handler=Add"]';
  const people = ['Ana', 'Ben', 'Chloe', 'Dev'].map(name => ({ name: `${name} Roundnine`, email: `e2e-check-r9-${name.toLowerCase()}-${suffix}@example.com` }));
  const addPerson = async person => {
    const page = await open(r9Owner.context, '/en/app/employees');
    await page.fill(`${form} #FullName`, person.name);
    await page.fill(`${form} #Email`, person.email);
    await submit(page, `${form} button[type=submit]`);
    person.id = await addedId(page, person.name);
    return page;
  };
  let page = await addPerson(people[0]);
  check(squash(await page.locator('[data-added-send]').innerText()) === 'Send for signature' && await page.locator('[data-added-send-who]').count() === 0, 'with one person waiting, the button is not just "Send for signature"');
  await addPerson(people[1]);
  page = await addPerson(people[2]);
  check(squash(await page.locator('[data-added-send]').innerText()) === 'Send for signature (3 people)', `the button reads "${await page.locator('[data-added-send]').innerText()}"`);
  const who = await page.locator('[data-added-send-who]').innerText();
  check(people.slice(0, 3).every(p => who.includes(p.name)), `the message does not name the three people: ${who}`);
  const before = Date.now();
  await submit(page, 'button[data-added-send]');
  check((await expectAlert(page)).includes('Sent to 3 people'), 'the next page does not say 3 people were emailed');
  for (const person of people.slice(0, 3)) await mailTo(person.email, before, /\/en\/sign\//);
  check(await page.locator('[data-add-more-staff][href*="/app/employees"]').count() === 1, 'after sending, nothing leads to adding more staff');
  page = await addPerson(people[3]);
  check(squash(await page.locator('[data-added-send]').innerText()) === 'Send for signature', 'people emailed minutes ago are counted again');
  await submit(page, 'button[data-added-send]');
  check((await expectAlert(page)).includes('Sent to 1 person'), 'the person added last was not sent alone');
});

// Quality round 10 (QT18-03 to QT18-07), on round 9's shop (everyone emailed minutes ago) and the Québec café.
step('Quality round 10: plain unsigned list, same person as above, quieter signatures page, Ontario sample policy', async () => {
  // QT18-03: the dashboard's "See who has not signed" opens the plain list.
  const dashboard = await open(r9Owner.context, '/en/app');
  check((await dashboard.locator('[data-see-unsigned]').getAttribute('href'))?.endsWith('/app/unsigned'), 'the dashboard link does not open the plain list');

  // QT18-05 and QT18-06: everyone was emailed minutes ago, so no box is ticked.
  for (const language of ['en', 'fr']) {
    const page = await open(r9Owner.context, `/${language}/app/signatures`);
    check(await page.locator('[data-recent-unchecked]').count() === 1, `${language}: the 24-hour rule is not said above the list`);
    check(!squash(await page.locator('#send-form').innerText()).includes('24'), `${language}: the 24-hour rule is repeated under the button`);
    const lines = await page.locator('[data-last-emailed]').allInnerTexts();
    const expected = language === 'en' ? /^link emailed on [^:;]+$/ : /^lien envoyé par courriel le [^:;]+$/;
    check(lines.length >= 4 && lines.every(l => expected.test(squash(l))), `${language}: the note per person is not one short line: ${lines[0]}`);
    const button = page.locator('#send-form button[type=submit]');
    check(await button.getAttribute('data-send-ticked') === 'secondary' && !(await button.getAttribute('class')).includes('bg-brand'),
      `${language}: with nothing ticked, sending is still the main button`);
    if (language === 'en') {
      await page.locator('input[form=send-form][name=Send]').first().check();
      check(await button.getAttribute('data-send-ticked') === 'primary' && (await button.getAttribute('class')).includes('bg-brand'), 'ticking a box does not make sending the main button');
      await page.locator('input[form=send-form][name=Send]').first().uncheck();
      check(await button.getAttribute('data-send-ticked') === 'secondary', 'unticking the box keeps sending the main button');
    }
  }

  // QT18-04: "Same person as above" copies the complaints person into "Adopted by", with JavaScript (Ontario, English)...
  const form = await open(r9Owner.context, '/en/app/policy/harassment_policy');
  await form.fill('#field-report_to_name', 'Riley Roundten');
  await form.fill('#field-report_to_title-en', 'Store manager');
  await form.fill('#field-signed_by_name', '');
  await form.locator('[data-same-as-above]').click();
  check(await form.inputValue('#field-signed_by_name') === 'Riley Roundten' && await form.inputValue('#field-signed_by_title-en') === 'Store manager',
    'Same person as above did not copy the name and job title');
  check(new URL(form.url()).pathname === '/en/app/policy/harassment_policy', 'with JavaScript, Same person as above left the page');
  // Enter in a box still previews and never copies over the signer.
  await form.fill('#field-signed_by_name', 'Alex Signer');
  await Promise.all([form.waitForNavigation({ waitUntil: 'load' }), form.press('#field-report_to_name', 'Enter')]);
  check(form.url().includes('handler=Preview') && await form.inputValue('#field-signed_by_name') === 'Alex Signer', `Enter did not preview, or changed the signer (${form.url()})`);
  // ...and without it, through a preview (Québec, French).
  const noScript = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: quebecBase, javaScriptEnabled: false, storageState: await m01Owner.context.storageState() });
  try {
    const page = await noScript.newPage();
    lastPage = page;
    await page.goto('/fr/app/policy/harassment_policy', { waitUntil: 'load' });
    const sameAs = page.locator('[data-same-as-above]');
    check(squash(await sameAs.innerText()) === 'Même personne que ci-dessus', `the French button reads "${await sameAs.innerText()}"`);
    await page.fill('#field-report_to_name', 'Camille Roundten');
    await page.fill('#field-report_to_title-fr', 'Gestionnaire');
    await page.fill('#field-signed_by_name', '');
    // By keyboard: without JavaScript, Playwright's click can wait forever for this button to be "stable".
    await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), sameAs.press('Enter')]);
    check(await page.inputValue('#field-signed_by_name') === 'Camille Roundten' && await page.inputValue('#field-signed_by_title-fr') === 'Gestionnaire',
      'without JavaScript, Same person as above did not copy the name and job title');
  } finally {
    await noScript.close();
  }

  // QT18-07: the Ontario home offers the sample policy first, in both languages (an English PDF).
  for (const language of ['en', 'fr']) {
    const home = await open(visitor, `/${language}`);
    const first = home.locator('#home-samples a[data-sample]').first();
    check(await first.getAttribute('data-sample') === 'policy' && await first.getAttribute('href') === '/samples/on/harassment-policy-sample.pdf',
      `${language}: the Ontario home does not offer the sample policy first`);
  }
}, ['Quality round 9: Send for signature after adding several people emails all of them', 'Pre-pilot fixes A: a policy adopted later the same day is sent to everyone (Québec, French)']);

// Roadmap #115: during a deploy every page says so, in both languages, pages already open learn it, and a form sent while
// the site restarts stays on the page with what was typed. Last, since the notice is on for the whole site.
const deployOwner = { email: `e2e-check-deploy-${suffix}@example.com` };
const deployHire = { name: 'Ida Gagnon', email: `e2e-check-deploy-emp-${suffix}@example.com` };
step('Update in progress: the banner in both languages, and a signature kept during the restart', async () => {
  const texts = {
    en: 'Update in progress: the site may be unavailable for a moment.',
    fr: 'Mise à jour en cours\u00a0: le site pourrait être indisponible un court instant.',
  };
  deployOwner.context = await newContext();
  await setUpBusiness(await signIn(deployOwner, 'en'), `E2E check deploy ${suffix}`);
  const own = await open(deployOwner.context, '/en/app/ownpolicy');
  await own.fill('#TitleEn', 'Keys');
  await own.fill('#BodyEn', '## Keys\nKeys go back in the box.');
  await submit(own, '#own-policy-form button[type=submit]');
  const staff = await open(deployOwner.context, '/en/app/employees');
  await staff.fill('form[action*="handler=Add"] #FullName', deployHire.name);
  await staff.fill('form[action*="handler=Add"] #Email', deployHire.email);
  await submit(staff, 'form[action*="handler=Add"] button[type=submit]');
  const asked = Date.now();
  await sendForSignature(deployOwner.context, 'en', await addedId(staff, deployHire.name));
  const link = linkIn(await mailTo(deployHire.email, asked, /\/en\/sign\//), '/en/sign/');

  const phone = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base, viewport: { width: 360, height: 740 } });
  const noScript = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base, javaScriptEnabled: false });
  const state = async () => (await (await phone.request.get('/deploy-status')).json()).active;
  const until = async wanted => {   // the app reads the database at most every 15 seconds
    for (let i = 0; i < 25 && await state() !== wanted; i++) await sleep(1000);
    check(await state() === wanted, `the site does not say that the update is ${wanted ? 'in progress' : 'over'}`);
  };
  try {
    // A page opened before the deploy; its clock is moved forward instead of waiting for the next check.
    const early = await phone.newPage();
    lastPage = early;
    await early.clock.install();
    await early.goto('/fr');
    check(await early.locator('[data-deploy-text]').isHidden(), 'the banner shows with no update in progress');

    deploySql('EXEC ops.DeployNotice_Start');
    await until(true);
    await early.clock.fastForward(50000);
    await early.locator('[data-deploy-text]').waitFor({ state: 'visible', timeout: 5000 });
    check(await early.locator('#deploy-banner[role=status]').count() === 1, 'the banner is not announced to screen readers');

    // Public, signing and signed-in pages, from the server, on a phone, never kept by the browser.
    const page = await phone.newPage();
    lastPage = page;
    for (const language of ['en', 'fr']) {
      for (const url of [`/${language}`, link.replace('/en/sign/', `/${language}/sign/`), `/${language}/account/signin`]) {
        const response = await page.goto(url, { waitUntil: 'load' });
        check((await response.text()).replaceAll('&#xA0;', '\u00a0').includes(texts[language]), `the server does not send the ${language} banner on ${url}`);
        check((response.headers()['cache-control'] ?? '').includes('no-store'), `the browser may keep ${url} with its banner`);
        check((await page.locator('[data-deploy-text]').innerText()) === texts[language], `the banner is wrong on ${url}`);
        check(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth), `${url} scrolls sideways with the banner`);
      }
      await shot(page, `deploy-banner-${language}`);
      const app = await open(deployOwner.context, `/${language}/app`);
      check((await app.locator('[data-deploy-text]').innerText()) === texts[language], `no ${language} banner in the app`);
    }

    // The employee signs during the restart: kept on the page, then sent once, even with a double click.
    await page.goto(link, { waitUntil: 'load' });
    await page.check('input[type=checkbox][name=Confirmed]');
    await page.fill('input[name=TypedName]', deployHire.name);
    await whileRestarting(page, 'main form button[type=submit]');
    await shot(page, 'deploy-form-kept');
    check(await page.inputValue('input[name=TypedName]') === deployHire.name && await page.isChecked('input[name=Confirmed]'), 'what was typed on the signing page is lost');
    check(!(await page.evaluate(() => JSON.stringify([{ ...localStorage }, { ...sessionStorage }]))).includes(deployHire.name), 'the name typed is kept in the browser');
    await page.locator('[data-deploy-back]').waitFor({ state: 'visible', timeout: 15000 });   // it says when the site is back
    let posts = 0;
    page.on('request', request => { if (request.method() === 'POST') posts++; });
    await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.evaluate(() => {
      const retry = document.querySelector('[data-deploy-retry]');
      retry.click();
      retry.click();
    })]);
    check(posts === 1, `the signature was sent ${posts} times`);
    check(await page.locator('[data-just-signed], [data-all-signed]').count() >= 1, 'the signature is not confirmed after trying again');

    // Without script: the banner, and a form that works as always.
    const plain = await noScript.newPage();
    lastPage = plain;
    await plain.goto('/fr/account/signin');
    check((await plain.locator('[data-deploy-text]').innerText()) === texts.fr, 'no banner without script');
    await plain.fill('input[name=Email]', deployHire.email);
    await submit(plain, 'main form button[type=submit]');
    check(plain.url().includes('/account/verify'), `without script, the form went to ${plain.url()}`);

    // Over: the open page and new pages drop the banner.
    deploySql('EXEC ops.DeployNotice_Clear');
    await until(false);
    lastPage = early;
    await early.clock.fastForward(50000);
    await early.locator('[data-deploy-text]').waitFor({ state: 'hidden', timeout: 5000 });
    await page.goto('/en', { waitUntil: 'load' });
    check(await page.locator('[data-deploy-text]').isHidden(), 'the banner still shows after the update');
  } finally {
    deploySql('EXEC ops.DeployNotice_Clear');
    await phone.close();
    await noScript.close();
  }
});

// Roadmap #87, slice H: "Review and adopt, one after another", on a phone. The pass lists what it will open, then each
// policy's own form ("Policy 2 of 5"); the owner skips or adopts each one themself; the summary lists both. Nothing is
// adopted without the owner's click on that policy, and there is no "adopt all" (roadmap #94).
const passOwner = { email: `e2e-check-pass-${suffix}@example.com` };
step('Guided pass: review and adopt one after another, skip, stop, summary', async () => {
  passOwner.context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base, viewport: { width: 390, height: 844 } });
  await setUpBusiness(await signIn(passOwner, 'en'), `E2E check pass ${suffix}`);
  const page = await open(passOwner.context, '/en/app/policies');
  check(await page.locator('[data-guided-pass]').isVisible(), 'the policies page does not offer the guided pass');
  check(!/adopt all/i.test(await page.locator('main').innerText()), 'the policies page offers to adopt all');
  await submit(page, '[data-guided-pass-open]');
  check(new URL(page.url()).pathname === '/en/app/policypass', `the pass opened ${page.url()}`);
  const codes = await page.locator('[data-pass-item]').evaluateAll(items => items.map(i => i.getAttribute('data-pass-item')));
  const total = codes.length;
  check(total >= 3, `the pass lists ${total} policies for a 25-49 Ontario business`);
  check(await page.locator('[data-pass-rule]').isVisible(), 'the pass does not say the owner decides on each policy');
  check(await page.locator('main form').count() === 0, 'the pass list has a form that could adopt');

  await submit(page, '[data-pass-start]');
  check(new URL(page.url()).pathname === `/en/app/policy/${codes[0]}`, `the pass opened ${page.url()} first, not ${codes[0]}`);
  check(squash(await page.locator('[data-pass-step]').innerText()) === `Policy 1 of ${total}`, 'the first form does not say "Policy 1 of ..."');
  await submit(page, '[data-pass-skip]');
  check(new URL(page.url()).pathname === `/en/app/policy/${codes[1]}`, `"Skip for now" went to ${page.url()}`);
  check(squash(await page.locator('[data-pass-step]').innerText()) === `Policy 2 of ${total}`, 'the second form does not say "Policy 2 of ..."');

  // A preview keeps the pass; then the owner adopts this one themself.
  await submit(page, '#policy-form button[formaction*="handler=Preview"]');
  check(squash(await page.locator('[data-pass-step]').innerText()) === `Policy 2 of ${total}`, 'a preview lost the pass');
  for (const box of await page.locator('#policy-form input:not([type]), #policy-form input[type=text], #policy-form textarea').all())
    if (await box.isVisible() && !(await box.inputValue()) && await box.getAttribute('required') !== null) await box.fill('Alex Martin');
  await submit(page, '#policy-form button[formaction*="handler=Adopt"]');
  check(new URL(page.url()).pathname === `/en/app/policy/${codes[2]}`, `adopting in the pass went to ${page.url()}`);
  check(squash(await page.locator('[data-pass-step]').innerText()) === `Policy 3 of ${total}`, 'the third form does not say "Policy 3 of ..."');

  // The same pass in French: the address carries it, nothing is stored.
  const query = new URL(page.url()).search;
  const french = await open(passOwner.context, `/fr/app/policy/${codes[2]}${query}`);
  check(squash(await french.locator('[data-pass-step]').innerText()) === `Politique 3 sur ${total}`, 'the French form does not say "Politique 3 sur ..."');
  await submit(french, '[data-pass-stop]');
  check(await french.locator('[data-pass-summary]').isVisible(), `"Arrêter ici" went to ${french.url()}`);
  check(await french.locator('[data-pass-adopted-item]').count() === 1 && await french.locator(`[data-pass-adopted-item="${codes[1]}"]`).count() === 1,
    'the summary does not list the one policy adopted');
  check(await french.locator(`[data-pass-later-item="${codes[0]}"]`).count() === 1, 'the summary does not list the skipped policy');
  check(await french.locator(`[data-pass-later-item="${codes[2]}"]`).count() === 1, 'the summary does not list the policy not opened');
  check(await french.locator('[data-send-all], [data-pass-add-staff]').count() >= 1, 'the summary offers no next step for the staff');

  // Only the policy the owner adopted is adopted; the skipped one is not, and opened alone it has no pass bar.
  const list = await open(passOwner.context, '/en/app/policies');
  check(await list.locator(`a[href="/en/app/policydocument/${codes[1]}"]`).count() === 1, 'the policy adopted in the pass is not adopted');
  check(await list.locator(`a[href="/en/app/policydocument/${codes[0]}"]`).count() === 0, 'the skipped policy was adopted');
  const alone = await open(passOwner.context, `/en/app/policy/${codes[0]}`);
  check(await alone.locator('[data-pass-bar]').count() === 0, 'a policy opened outside the pass shows the pass bar');
  await passOwner.context.close();
});

// Roadmap #121: the Ontario job posting builder. The owner fills the short form; the checklist lists the items Ontario's
// rules name with their sources, flags a range wider than $50,000 a year and a Canadian experience requirement, and the
// text comes in English and French (copy or PDF). Saved per business, reopened, deleted. Québec businesses get a 404.
const jobOwner = { email: `e2e-check-jobs-${suffix}@example.com` };
step('Job posting builder: checklist, too wide a range, text in both languages, PDF, save and delete', async () => {
  jobOwner.context = await newContext();
  await setUpBusiness(await signIn(jobOwner, 'en'), `E2E check jobs ${suffix}`);
  const rule = await open(jobOwner.context, '/en/app/obligation/job_postings');
  check(await rule.locator('a[data-job-post-link][href="/en/app/jobpostings"]').count() === 1, 'the job posting rule does not link to the builder');

  const page = await open(jobOwner.context, '/en/app/jobpostings');
  check(await page.locator('[data-job-post-notice]').isVisible(), 'the builder does not show the no-guarantee notice');
  check(/no guarantee of compliance/i.test(await page.locator('[data-job-post-notice]').innerText()), 'the notice does not say there is no guarantee');
  check(await page.locator('#ai-yes').isChecked(), 'the AI answer does not start from the business profile');
  check(await page.locator('#page-help').count() === 1, 'the builder has no "?" help link');
  await page.fill('#Title', 'Line cook');
  await page.fill('#Duties', 'Prepare meals on the line.');
  await page.fill('#Qualifications', 'Canadian experience required.');
  await page.fill('#PayMin', '40000');
  await page.fill('#PayMax', '95000');
  await page.selectOption('#PayPeriod', 'Year');
  await page.check('#vacancy-yes');
  await submit(page, '[data-job-post-preview]');

  check(await page.locator('[data-job-post-applies="Yes"]').count() === 1, 'a 25-49 business is not told the rules may apply');
  check(await page.locator('[data-job-post-check="pay"][data-status="Warning"] [data-job-post-too-wide]').count() === 1, 'a $55,000 range is not flagged as too wide');
  check(await page.locator('[data-job-post-check="canadian_experience"][data-status="Warning"]').count() === 1, 'Canadian experience is not flagged');
  check(await page.locator('[data-job-post-check="ai"][data-status="Included"]').count() === 1, 'the AI statement is not listed as included');
  check(await page.locator('[data-job-post-check="pay"] a[href="https://www.ontario.ca/laws/regulation/r24476"]').count() === 1, 'the pay item does not cite the regulation');
  const english = await page.inputValue('[data-job-post-text="en"]');
  const french = await page.inputValue('[data-job-post-text="fr"]');
  check(english.includes('This posting is for an existing vacancy.') && english.includes('We use artificial intelligence') && english.includes('Pay: $40,000 to $95,000 a year.'),
    `the English text misses a statement: ${english}`);
  check(french.includes('Cette offre vise un poste vacant existant.') && french.includes('intelligence artificielle') && french.includes('40\u00a0000\u00a0$'),
    `the French text misses a statement: ${french}`);
  check(!/\bcompl(ies|iant)\b/i.test((await page.locator('[data-job-post-result]').innerText()).replace(/not a statement that the posting complies/i, '')),
    'the builder says the posting complies');

  // The PDF, from what is typed.
  const pdfFacts = await page.evaluate(async () => {
    const response = await fetch('?handler=Pdf&lang=fr', { method: 'POST', body: new FormData(document.querySelector('#job-post-form')) });
    const bytes = new Uint8Array(await response.arrayBuffer());
    return { status: response.status, type: response.headers.get('content-type'), head: String.fromCharCode(...bytes.slice(0, 4)) };
  });
  check(pdfFacts.status === 200 && pdfFacts.type === 'application/pdf' && pdfFacts.head === '%PDF', `the posting PDF answered ${JSON.stringify(pdfFacts)}`);

  // Narrowed and saved; it comes back from the list, then goes.
  await page.fill('#PayMax', '85000');
  await page.fill('#Qualifications', 'Two years in a busy kitchen.');
  await submit(page, '[data-job-post-save]');
  check(/"Line cook" is saved/.test(await expectAlert(page)), 'saving does not say the posting is saved');
  check(await page.locator('[data-job-post-check="pay"][data-status="Included"]').count() === 1, 'a $45,000 range is not listed as included');
  check(await page.locator('[data-job-post-item]').count() === 1, 'the saved posting is not listed');
  const reopened = await open(jobOwner.context, '/fr/app/jobpostings');
  await submit(reopened, '[data-job-post-item] a');
  check(await reopened.inputValue('#Title') === 'Line cook' && await reopened.inputValue('#PayMax') !== '', 'the saved posting does not reopen with its answers');
  check(/Rémunération\u00a0: de 40\u00a0000\u00a0\$ à 85\u00a0000\u00a0\$ par année\./.test(await reopened.inputValue('[data-job-post-text="fr"]')), 'the reopened French text has not the pay');
  await submit(reopened, '[data-job-post-delete]');
  check(await reopened.locator('[data-job-post-item]').count() === 0, 'the deleted posting is still listed');

  // Ontario only.
  const quebec = await quebecOwner.context.newPage();
  const response = await quebec.goto('/fr/app/jobpostings');
  check(response?.status() === 404, `the builder answered ${response?.status()} to a Québec business`);
  await quebec.close();
  await jobOwner.context.close();
}, ['Québec site: French first, Québec rules and sign-up']);

// --- Run ---

// COMPLICE_PATHS_ONLY (while working on a path): a regular expression; only the paths whose name matches run, with
// the paths they need.
const only = process.env.COMPLICE_PATHS_ONLY ? new RegExp(process.env.COMPLICE_PATHS_ONLY, 'i') : null;
const wanted = new Set();
const want = name => { if (wanted.has(name)) return; wanted.add(name); paths.find(p => p.name === name)?.needs.forEach(want); };
if (only) paths.filter(p => only.test(p.name)).forEach(p => want(p.name));

// Roadmap #87, slice E: what the owner typed in a policy's form is saved as they type and comes back the next time,
// with a note; "Start over" drops it; adopting the policy deletes it.
const draftOwner = { email: `e2e-check-draft-${suffix}@example.com` };
step('Policy drafts: answers typed come back until the policy is adopted, and "Start over"', async () => {
  draftOwner.context = await newContext();
  await setUpBusiness(await signIn(draftOwner, 'en'), `E2E check draft ${suffix}`);
  const form = await open(draftOwner.context, '/en/app/policy/harassment_policy');
  check(await form.locator('[data-draft-kept]').count() === 0, 'a new form says answers were kept');
  await form.fill('#field-report_to_name', 'Draft Person');
  await form.locator('[data-autosave-status]').filter({ hasText: 'Answers saved.' }).waitFor({ timeout: 10000 });
  const back = await open(draftOwner.context, '/en/app/policy/harassment_policy');
  check(await back.inputValue('#field-report_to_name') === 'Draft Person', 'the answer typed did not come back');
  check(await back.locator('[data-draft-kept]').isVisible(), 'the form does not say the answers were kept');
  await submit(back, '[data-draft-start-over]');
  check(await back.inputValue('#field-report_to_name') !== 'Draft Person', '"Start over" kept the answer');
  check(await back.locator('[data-draft-kept]').count() === 0, '"Start over" still says answers were kept');
});

const results = [];
for (const p of paths) {
  if (only && !wanted.has(p.name)) continue;
  const blocked = p.needs.filter(n => results.find(r => r.name === n)?.status !== 'passed');
  const started = Date.now();
  if (blocked.length) {
    results.push({ name: p.name, status: 'skipped', message: `needs: ${blocked.join(', ')}` });
    console.log(`  -  ${p.name} (skipped: needs ${blocked.join(', ')})`);
    continue;
  }
  try {
    await p.run();
    results.push({ name: p.name, status: 'passed', seconds: (Date.now() - started) / 1000 });
    console.log(`  ok ${p.name}`);
  } catch (error) {
    fs.mkdirSync(failDir, { recursive: true });
    const shot = path.join(failDir, p.name.replace(/[^a-z0-9]+/gi, '-').toLowerCase() + '.png');
    await lastPage?.screenshot({ path: shot, fullPage: true }).catch(() => {});
    const message = error instanceof PathError ? error.message : String(error.message ?? error).split('\n')[0] + (String(error.stack ?? '').match(/ \(?[^ ]*paths\.mjs:\d+/)?.[0].replace(/^.*paths/, ' (paths') ?? '').replace(/(\d)$/, '$1)');
    results.push({ name: p.name, status: 'failed', message, screenshot: shot });
    console.log(`  XX ${p.name}: ${message}`);
  }
}

await browser.close();
fs.writeFileSync(outFile, JSON.stringify({ base, when: new Date().toISOString(), results }, null, 2));
const failed = results.filter(r => r.status !== 'passed').length;
console.log(`Paths checked: ${results.length}. Passed: ${results.length - failed}. Failed or skipped: ${failed}.`);
process.exit(failed ? 1 : 0);
