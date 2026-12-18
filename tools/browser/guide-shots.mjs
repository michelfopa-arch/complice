// Every user guide screenshot except the contracts page (guide-shots-contracts.mjs), kept in the repo so they can be
// retaken, on a fresh fake business "Boulangerie Exemple" per province and language, along the path a new owner takes
// today: sign in, the set-up questions, the dashboard, key people, the "Start here" policy (adopt it, then add the
// first person and send in one step), more staff and an import, a second policy, signatures by person, staff without
// email, training, subcontractors, reminders, the binder, My account, the plan and help.
// node tools/browser/guide-shots.mjs <port> <outRoot> <suffix> [only=on-en,...] [textDir]
// With a textDir, the main text of each page shot is also written there ({province}-{language}/{name}.txt), to
// compare with the guide's steps.
import { chromium } from 'playwright';
import fs from 'node:fs';
import path from 'node:path';

const [port, outRoot, suffix, onlyArg, textDir] = process.argv.slice(2);
const only = onlyArg && onlyArg !== 'all' ? onlyArg.split(',') : null;
const sites = { on: `https://localhost:${port}`, qc: `https://quebec.dev.localhost:${port}` };
const browsers = {};
for (const language of ['en', 'fr']) {
  const args = [`--lang=${language}-CA`];
  browsers[language] = await chromium.launch({ channel: 'chrome', args }).catch(() => chromium.launch({ args }));
}
const converter = await (await browsers.en.newContext()).newPage();
const daysAgo = n => new Date(Date.now() - n * 86400000).toLocaleDateString('en-CA', { timeZone: 'America/Toronto' });
let total = 0, count = 0;

async function webp(png, file, quality = 0.72) {
  const data = await converter.evaluate(async ([b64, q]) => {
    const img = new Image(); img.src = 'data:image/png;base64,' + b64; await img.decode();
    const c = document.createElement('canvas'); c.width = img.width; c.height = img.height;
    c.getContext('2d').drawImage(img, 0, 0);
    return c.toDataURL('image/webp', q);
  }, [png.toString('base64'), quality]);
  const bytes = Buffer.from(data.split(',')[1], 'base64');
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, bytes);
  total += bytes.length; count++;
  console.log(`${file} ${(bytes.length / 1024).toFixed(0)} KB`);
}

// Shoots the box around the selectors (the first match of each), at most maxHeight high. The test sign-in address
// "guide-…@example.com" shows as alex.tremblay@example.com.
async function shot(page, dir, name, selectors, { pad = 16, maxHeight = 760 } = {}) {
  await page.evaluate(() => document.querySelectorAll('header, nav.navbar').forEach(e => { e.style.position = 'static'; e.style.top = 'auto'; }));
  await page.evaluate(() => {
    const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
    for (let n = walker.nextNode(); n; n = walker.nextNode())
      if (/guide-[a-z0-9-]+@example\.com/.test(n.nodeValue)) n.nodeValue = n.nodeValue.replace(/guide-[a-z0-9-]+@example\.com/g, 'alex.tremblay@example.com');
  });
  if (textDir) {
    const file = path.join(textDir, dir.split(path.sep).slice(-2).join('-'), `${name}.txt`);
    fs.mkdirSync(path.dirname(file), { recursive: true });
    fs.writeFileSync(file, `${page.url()}\n\n${await page.locator('main').innerText()}`);
  }
  const boxes = [];
  for (const s of selectors) {
    const loc = page.locator(s).first();
    if (await loc.count() === 0) { console.warn(`  ! ${name}: no ${s} on ${page.url()}`); continue; }
    await loc.scrollIntoViewIfNeeded();
    const b = await loc.boundingBox();
    const sc = await page.evaluate(() => ({ x: scrollX, y: scrollY }));
    boxes.push({ x: b.x + sc.x, y: b.y + sc.y, width: b.width, height: b.height });
  }
  if (boxes.length === 0) throw new Error(`${name}: nothing to shoot on ${page.url()}`);
  let x = Math.min(...boxes.map(b => b.x)) - pad, y = Math.min(...boxes.map(b => b.y)) - pad;
  let right = Math.max(...boxes.map(b => b.x + b.width)) + pad, bottom = Math.max(...boxes.map(b => b.y + b.height)) + pad;
  x = Math.max(0, x); y = Math.max(0, y);
  bottom = Math.min(bottom, y + maxHeight);
  const width = page.viewportSize().width;
  const png = await page.screenshot({ clip: { x, y, width: Math.min(width, right) - x, height: bottom - y }, fullPage: true });
  await webp(png, path.join(dir, `${name}.webp`));
}

async function submit(page, button) {
  await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.locator(button).first().click()]);
}

// Fills the visible empty boxes of a policy form (the other language's boxes stay folded).
async function fillPolicy(page, fr) {
  for (const box of await page.locator('#policy-form input:not([type]), #policy-form input[type=text], #policy-form input[type=email], #policy-form input[type=tel], #policy-form textarea').all()) {
    if (!await box.isVisible() || await box.inputValue()) continue;
    const type = await box.getAttribute('type');
    const multi = await box.evaluate(b => b.tagName === 'TEXTAREA');
    const label = (await box.evaluate(b => (b.closest('.mb-3, .mb-4, div')?.querySelector('label')?.innerText ?? '') + ' ' + (b.getAttribute('name') ?? ''))).toLowerCase();
    const isTitle = /title|titre|poste|fonction|position/.test(label);
    const value = type === 'email' ? 'info@boulangerie-exemple.example'
      : type === 'tel' ? '555-0100'
      : multi ? (fr ? '- Planchers glissants\n- Fours chauds' : '- Slippery floors\n- Hot ovens')
      : isTitle ? (fr ? 'Propriétaire' : 'Owner')
      : 'Alex Tremblay';
    await box.fill(value);
  }
}

for (const [province, base] of Object.entries(sites)) {
  for (const language of ['en', 'fr']) {
    const key = `${province}-${language}`;
    if (only && !only.includes(key)) continue;
    const dir = path.join(outRoot, province, language);
    fs.mkdirSync(dir, { recursive: true });
    const context = await browsers[language].newContext({ ignoreHTTPSErrors: true, baseURL: base, viewport: { width: 1280, height: 900 }, locale: language === 'fr' ? 'fr-CA' : 'en-CA' });
    const page = await context.newPage();
    const fr = language === 'fr';
    const L = p => `/${language}${p}`;
    const owner = `guide-${key}-${suffix}@example.com`;

    // Start: the sign-in page (shown with a sample address), then the code page.
    await page.goto(L('/account/signin'));
    await page.fill('input[name=Email]', 'alex.tremblay@example.com');
    await page.evaluate(() => document.activeElement?.blur());
    await shot(page, dir, 'signin', ['main .col-md-6'], { maxHeight: 560 });
    await page.fill('input[name=Email]', owner);
    await submit(page, 'main form button[type=submit]');
    const code = (await page.locator('.code-spaced').innerText()).replace(/\D/g, '');
    await page.evaluate(() => document.querySelector('.code-spaced')?.closest('.alert')?.remove());   // the development-only notice
    await page.fill('input[name=Code]', `${code.slice(0, 3)} ${code.slice(3)}`);
    await page.evaluate(() => document.activeElement?.blur());
    await shot(page, dir, 'verify', ['main .col-md-6'], { maxHeight: 400 });
    await submit(page, 'main form button[type=submit]');
    // Director decision 2026-12-16: the terms of use are accepted once, before the app.
    await page.check('#accept-terms');
    await submit(page, 'main [data-accept-terms-button]');

    // Set up the business: the questions, then the "Start here" policy's form opens.
    await page.fill('input[name=LegalName]', 'Boulangerie Exemple');
    const picks = { all_in_province: 'yes', headcount: 'n6_9', sector: 'food', unionized: 'no', ai_hiring: 'no', vehicles_equipment: 'no', payroll_2m: 'no', subcontractors: 'yes' };
    const questions = [...new Set(await page.$$eval('form input[type=radio][name^="Answers["]', inputs => inputs.map(i => i.name)))];
    for (const name of questions) {
      const c = name.match(/\[(.+)\]/)[1];
      const preferred = page.locator(`input[name="${name}"][value="${picks[c]}"]`);
      await (await preferred.count() ? preferred : page.locator(`input[name="${name}"]`).first()).check();
    }
    await page.evaluate(() => scrollTo(0, 0));
    await shot(page, dir, 'business', ['main .col-lg-8'], { maxHeight: 760 });
    await submit(page, 'main form button[type=submit]');
    if (!/\/app\/policy\//.test(page.url())) console.warn(`  ! set-up did not open a policy form: ${page.url()}`);
    const startPolicy = new URL(page.url()).pathname;

    // Dashboard during set-up: the checklist.
    await page.goto(L('/app'));
    await shot(page, dir, 'checklist', ['main h1', '#checklist'], { maxHeight: 620 });

    // Key people: once, before the first policy.
    await page.goto(L('/app/key-people'));
    const positions = await page.$$eval('#positions option', options => options.map(o => o.value));
    const pick = words => positions.find(p => words.some(w => p.toLowerCase().includes(w))) ?? positions[0];
    await page.fill('#name-signer', 'Alex Tremblay');
    await page.fill('#position-signer', pick(['owner', 'propriétaire']));
    if (await page.locator('#same-complaints').isChecked()) await page.uncheck('#same-complaints');
    await page.fill('#name-complaints', 'Sam Gagnon');
    await page.fill('#position-complaints', pick(['manager', 'gérant', 'gestionnaire']));
    await page.fill('#name-alternate', 'Maya Lefebvre');
    await page.fill('#position-alternate', pick(['supervisor', 'superviseur', 'chef', 'assistant']));
    if (await page.locator('#position-other-alternate').isVisible()) await page.fill('#position-other-alternate', fr ? 'Counter supervisor' : 'Responsable du service au comptoir');
    if (await page.locator('#same-privacy_officer').count()) {
      await page.check('#same-privacy_officer');
      await page.fill('#contact-privacy_officer', 'info@boulangerie-exemple.example');
    }
    await page.evaluate(() => scrollTo(0, 0));
    await shot(page, dir, 'key-people', ['main h1', 'main form'], { maxHeight: 760 });
    await submit(page, 'main form button[type=submit]');

    // The "Start here" policy: fill in, preview, adopt; then the first person is added and sent their link at once.
    await page.goto(startPolicy);
    await fillPolicy(page, fr);
    await submit(page, '#policy-form button[formaction*="handler=Preview"]');
    await page.evaluate(() => scrollTo(0, 0));
    await shot(page, dir, 'policy-form', ['main h1', '#policy-form'], { maxHeight: 700 });
    await submit(page, '#policy-form button[formaction*="handler=Adopt"]');
    await page.fill('[data-quick-add] #FullName', 'Alex Tremblay');
    await page.fill('[data-quick-add] #Email', 'alex.tremblay@example.com');
    await page.selectOption('[data-quick-add] #Language', language);
    await page.evaluate(() => document.activeElement?.blur());
    await page.evaluate(() => scrollTo(0, 0));
    await shot(page, dir, 'adopted', ['main p:has(> a[href$="/app/policies"])', '[data-just-adopted] [data-quick-add]'], { maxHeight: 420 });
    await submit(page, '[data-quick-add] button[type=submit]');
    if (!/\/app\/signatures/.test(page.url())) console.warn(`  ! add and send stayed on ${page.url()}`);

    // Staff: the add form (someone already working here), a new hire without email, then an import.
    const form = 'form[action*="handler=Add"]';
    const people = [
      { name: 'Sam Gagnon', email: 'sam.gagnon@example.com', lang: 'fr', job: fr ? 'Boulangerie' : 'Baker', start: daysAgo(200) },
      { name: 'Jordan Roy', email: '', lang: fr ? 'fr' : 'en', job: fr ? 'Livraison' : 'Delivery', start: daysAgo(3) },
    ];
    for (const [i, person] of people.entries()) {
      await page.goto(L('/app/employees'));
      await page.fill(`${form} #FullName`, person.name);
      if (person.email) await page.fill(`${form} #Email`, person.email);
      await page.selectOption(`${form} #Language`, person.lang);
      await page.fill(`${form} #JobTitle`, person.job);
      await page.fill(`${form} #StartedOn`, person.start);
      await page.evaluate(() => document.activeElement?.blur());
      if (i === 0) await shot(page, dir, 'add-employee', ['main h1', form], { maxHeight: 620 });
      await submit(page, `${form} button[type=submit]`);
    }
    await page.goto(L('/app/employeeimport'));
    const csv = path.join(outRoot, `import-${key}.csv`);
    fs.writeFileSync(csv, `name,email,language,job title,start date\nMaya Lefebvre,maya.lefebvre@example.com,fr,${fr ? 'Service au comptoir' : 'Counter staff'},${daysAgo(300)}\nNoah Martin,noah.martin@example.com,en,${fr ? 'Boulangerie' : 'Baker'},${daysAgo(120)}\nAlex Tremblay,alex.tremblay@example.com,en,,\n`);
    await page.setInputFiles('input[type=file]', csv);
    await submit(page, 'form[action*="handler=Preview"] button[type=submit]');
    await shot(page, dir, 'import', ['main h1', '#import-add', '#import-skipped', 'form[action*="handler=Import"] button[type=submit]']);
    await submit(page, 'form[action*="handler=Import"] button[type=submit]');
    fs.rmSync(csv);

    // A second policy, then the list of policies.
    await page.goto(L('/app/policies'));
    const startCode = startPolicy.split('/').pop();
    const next = (await page.$$eval('main a[href*="/app/policy/"]', links => links.map(a => a.getAttribute('href')))).find(h => !h.endsWith('/' + startCode));
    await page.goto(next);
    await fillPolicy(page, fr);
    await submit(page, '#policy-form button[formaction*="handler=Adopt"]');
    await page.goto(L('/app/policies'));
    await shot(page, dir, 'policies', ['main h1', 'main .list-group, main .card'], { maxHeight: 560 });

    // Signatures by person: everyone with email checked, one click.
    await page.goto(L('/app/signatures'));
    await shot(page, dir, 'signatures', ['main h1', '#by-email-title', 'form#send-form'], { maxHeight: 640 });
    await submit(page, 'form#send-form button[type=submit]');

    // Staff without email: one link and QR code, then one printed set with one sign-off sheet.
    const jordan = 'main section[aria-labelledby="no-email-title"] li.list-group-item:has-text("Jordan Roy")';
    const sheetHref = await page.locator(`${jordan} a[data-print-sheet]`).getAttribute('href');
    await submit(page, `${jordan} form[action*="handler=Link"] button[type=submit]`);
    await page.locator('#signing-link').scrollIntoViewIfNeeded();
    await shot(page, dir, 'other-ways', ['#no-email-title', jordan], { maxHeight: 620 });
    await page.goto(sheetHref);
    await shot(page, dir, 'sign-off-sheet', ['[data-sign-off-sheet]'], { maxHeight: 640 });

    // Training: one recorded for Alex.
    await page.goto(L('/app/training'));
    await page.locator('#add-training input[name=TrainingCode]').first().check();
    await page.locator('#add-training label:has-text("Alex Tremblay") input, #add-training input[name=EmployeeIds]').first().check();
    await page.fill('#CompletedOn', daysAgo(20));
    await submit(page, '#add-training button[type=submit]');
    await shot(page, dir, 'training', ['main section[id^="course-"]'], { maxHeight: 560 });

    // Posters: the first one recorded as posted.
    await page.goto(L('/app/posters'));
    const firstPoster = page.locator('main details[data-record-poster]').first();
    await firstPoster.locator('summary').click();
    await firstPoster.locator('input[name=Location]').fill(fr ? 'Salle du personnel' : 'Staff room');
    await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), firstPoster.locator('button[type=submit]').click()]);
    await page.locator('main details[data-record-poster]').nth(1).locator('summary').click();
    await page.evaluate(() => scrollTo(0, 0));
    await shot(page, dir, 'posters', ['main h1', 'main .list-group-item:nth-child(2)'], { maxHeight: 640 });

    // Subcontractors: one business, its province's document saved.
    await page.goto(L('/app/subcontractors'));
    await page.fill('#add-subcontractor #Name', fr ? 'Déneigement Exemple inc.' : 'Example Snow Removal Inc.');
    await submit(page, '#add-subcontractor button[type=submit]');
    const docForm = page.locator('section[data-subcontractor] details[data-doc-form][open] form').first();
    await docForm.locator('input[name=ObtainedOn]').fill(daysAgo(10));
    await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), docForm.locator('button[type=submit]').click()]);
    await shot(page, dir, 'subcontractors', ['main h1', 'section[data-subcontractor]'], { maxHeight: 750 });

    // Dashboard after set-up: the obligations with their status, the binder and the weekly reminder.
    await page.goto(L('/app'));
    await shot(page, dir, 'obligations', ['main h2.h5:has(+ p + div.list-group)', 'main h2.h5 + p + div.list-group'], { maxHeight: 560 });
    await shot(page, dir, 'binder', ['main div.border:has(> a[href*="/app/binder"])'], { maxHeight: 200 });
    await shot(page, dir, 'reminders', ['[data-reminders-card]'], { maxHeight: 200 });

    // My account: emails, download and close.
    await page.goto(L('/app/account'));
    await shot(page, dir, 'emails', ['#emails'], { maxHeight: 420 });
    await shot(page, dir, 'export', ['#export'], { maxHeight: 300 });
    await page.fill('#ConfirmName', 'Boulangerie Exemple');
    await page.evaluate(() => document.activeElement?.blur());
    await shot(page, dir, 'close', ['#close'], { maxHeight: 640 });

    // The plan.
    await page.goto(L('/app/billing'));
    await shot(page, dir, 'billing', ['main'], { maxHeight: 640 });

    // Help: the Help button at the top (a narrower window, as on a tablet), then the help page.
    await page.setViewportSize({ width: 1150, height: 900 });
    await page.goto(L('/app/employees'));
    await shot(page, dir, 'help-link', ['header .navbar-brand', 'header #page-help', 'header .navbar-toggler', 'main h1'], { pad: 12, maxHeight: 160 });
    await page.setViewportSize({ width: 1280, height: 900 });
    await page.goto(L('/help'));
    await shot(page, dir, 'help', ['main .help'], { maxHeight: 560 });

    await context.close();
  }
}
console.log(`${count} screenshots, total ${(total / 1024).toFixed(0)} KB`);
for (const b of Object.values(browsers)) await b.close();
