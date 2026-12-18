// Roadmap #91: the sample documents for a made-up business, made by the real app, the way a customer gets them.
// Run it with scripts/make-samples.ps1, which starts the app on a fresh database and copies the result into
// src/Complice.Web/wwwroot/samples/.
//
//   node make-samples.mjs <port> <mailFolder> <outFolder>
//
// Per province, an owner signs up a fictional business ("Boulangerie Exemple inc." in Québec, in French; "Sample
// Hardware Ltd." in Ontario, in English), adds a small team with invented names and example.ca addresses, adopts the
// policies, sends them for signature, has one person sign from the email link on a phone, records one signature on
// paper, leaves one person still to sign, records a training and a poster, then downloads what the app produces:
// the proof binder, the signature certificates and the adopted harassment policy (QT18-07: both provinces), printed by the browser as
// the page's Print button does. Nothing here is a real business, person, address or telephone number.
import { chromium, devices } from 'playwright';
import fs from 'node:fs';
import path from 'node:path';

const [port, mailFolder, outFolder] = process.argv.slice(2);
// Every request says it comes from 203.0.113.25 (reserved for documentation, RFC 5737), so the certificates show an
// address instead of the local "::1" (make-samples.ps1 makes the app read X-Forwarded-For, as on Azure).
const sampleAddress = { 'X-Forwarded-For': '203.0.113.25' };
if (!port || !mailFolder || !outFolder) { console.error('node make-samples.mjs <port> <mailFolder> <outFolder>'); process.exit(2); }
fs.mkdirSync(outFolder, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const daysAgo = n => new Date(Date.now() - n * 86400000).toLocaleDateString('en-CA', { timeZone: 'America/Toronto' });
const today = daysAgo(0);
const squash = text => text.replace(/\s+/g, ' ').trim();

const samples = [
  {
    key: 'qc', language: 'fr', base: `https://quebec.dev.localhost:${port}`,
    business: 'Boulangerie Exemple inc.', owner: 'proprietaire@boulangerie-exemple.example.ca',
    // Key people (the policy's designated persons) and the staff: plainly invented names.
    signer: { name: 'Dominique Exemple', position: ['propriétaire', 'owner'] },
    complaints: { name: 'Camille Fictif', position: ['gestionnaire', 'gérant', 'manager'] },
    staff: [
      { id: 'email', name: 'Camille Fictif', email: 'camille.fictif@example.ca', lang: 'fr', job: 'Gestionnaire', start: daysAgo(900) },
      { id: 'paper', name: 'Sacha Modèle', email: '', lang: 'fr', job: 'Boulangerie', start: daysAgo(500) },
      { id: 'pending', name: 'Alex Inventé', email: 'alex.invente@example.ca', lang: 'fr', job: 'Service au comptoir', start: daysAgo(60) },
    ],
    // The policy boxes a business must fill in, answered as a small bakery would (by the template's field name).
    answers: {
      liaison_name: 'Camille Fictif',
      risks: '- Planchers glissants\n- Fours et plaques chaudes\n- Sacs de farine lourds',
      measures: '- Tapis antidérapants et nettoyage immédiat des dégâts : dès maintenant\n- Gants résistants à la chaleur près des fours : dès maintenant\n- Chariot pour les sacs de farine : d\'ici trois mois',
      controls: '- La personne propriétaire fait le tour de la boulangerie chaque mois',
      ppe: '- Gants résistants à la chaleur\n- Chaussures antidérapantes',
      training: '- Soulever des charges de façon sécuritaire, à l\'embauche\n- Utiliser les fours, à l\'embauche',
      information_collected: '- Nom, adresse et téléphone du personnel\n- Numéro d\'assurance sociale, pour la paie\n- Coordonnées bancaires, pour le dépôt direct',
      purposes: '- Payer le personnel\n- Produire les relevés de paie',
      outside_quebec: 'Aucun',
      retention: '- Pendant l\'emploi, puis le temps exigé pour les dossiers de paie',
    },
    location: 'Arrière-boutique, près de la porte du personnel',
    files: { binder: 'qc/cahier-de-preuves-exemple.pdf', certificate: 'qc/certificat-de-signature-exemple.pdf', policy: 'qc/politique-harcelement-exemple.pdf' },
  },
  {
    key: 'on', language: 'en', base: `https://localhost:${port}`,
    business: 'Sample Hardware Ltd.', owner: 'owner@sample-hardware.example.ca',
    signer: { name: 'Jordan Sample', position: ['owner', 'propriétaire'] },
    complaints: { name: 'Riley Example', position: ['manager', 'gestionnaire'] },
    staff: [
      { id: 'email', name: 'Riley Example', email: 'riley.example@example.ca', lang: 'en', job: 'Store manager', start: daysAgo(900) },
      { id: 'paper', name: 'Casey Placeholder', email: '', lang: 'en', job: 'Stock room', start: daysAgo(500) },
      { id: 'pending', name: 'Morgan Madeup', email: 'morgan.madeup@example.ca', lang: 'en', job: 'Cashier', start: daysAgo(60) },
    ],
    answers: { alternate_name: 'Jordan Sample', alternate_title: 'Owner' },
    location: 'Staff room, by the time clock',
    files: { binder: 'on/proof-binder-sample.pdf', certificate: 'on/signature-certificate-sample.pdf', policy: 'on/harassment-policy-sample.pdf' },
  },
];

const browser = await chromium.launch({ channel: 'chrome' }).catch(() => chromium.launch());
const made = [];

async function submit(page, button) {
  const [response] = await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.locator(button).first().click()]);
  if (!response || response.status() >= 400) throw new Error(`${button} answered ${response?.status()} on ${page.url()}`);
}

async function go(page, url) {
  const response = await page.goto(url, { waitUntil: 'load' });
  if (!response || response.status() >= 400) throw new Error(`${url} answered ${response?.status()}`);
  return page;
}

// The newest email to `to` whose text matches `pattern`; waits for the outbox worker.
async function mailTo(to, pattern) {
  for (let i = 0; i < 120; i++) {
    const files = fs.readdirSync(mailFolder).filter(f => f.endsWith('.eml')).map(f => path.join(mailFolder, f))
      .sort((a, b) => fs.statSync(b).mtimeMs - fs.statSync(a).mtimeMs);
    for (const f of files) {
      const text = fs.readFileSync(f, 'utf8');
      if (new RegExp(`^To: ${to.replace(/[.+]/g, '\\$&')}\\s*$`, 'mi').test(text) && pattern.test(text)) return text;
    }
    await sleep(500);
  }
  throw new Error(`no email to ${to} matching ${pattern}`);
}

// Downloads with the page's own session; in the browser, since Node does not resolve quebec.dev.localhost.
async function save(page, href, file) {
  const { status, type, data } = await page.evaluate(async url => {
    const response = await fetch(url, { credentials: 'same-origin' });
    const bytes = new Uint8Array(await response.arrayBuffer());
    let binary = '';
    for (let i = 0; i < bytes.length; i += 0x8000) binary += String.fromCharCode(...bytes.subarray(i, i + 0x8000));
    return { status: response.status, type: response.headers.get('content-type') ?? '', data: btoa(binary) };
  }, href);
  if (status !== 200 || !type.includes('application/pdf')) throw new Error(`${href} answered ${status} ${type}`);
  const body = Buffer.from(data, 'base64');
  fs.mkdirSync(path.dirname(path.join(outFolder, file)), { recursive: true });
  fs.writeFileSync(path.join(outFolder, file), body);
  made.push(file);
  console.log(`${file} ${(body.length / 1024).toFixed(0)} KB`);
}

for (const sample of samples) {
  const { language: lang, base } = sample;
  const fr = lang === 'fr';
  const L = p => `${base}/${lang}${p}`;
  const context = await browser.newContext({ ignoreHTTPSErrors: true, viewport: { width: 1280, height: 900 }, locale: fr ? 'fr-CA' : 'en-CA', extraHTTPHeaders: sampleAddress });
  const page = await context.newPage();
  console.log(`--- ${sample.business}`);

  // Sign up: the development sign-in shows the code on the page; the terms are accepted once.
  await go(page, L('/account/signin'));
  await page.fill('input[name=Email]', sample.owner);
  await submit(page, 'main form button[type=submit]');
  const code = (await page.locator('.code-spaced').innerText()).replace(/\D/g, '');
  await page.fill('input[name=Code]', code);
  await submit(page, 'main form button[type=submit]');
  if (page.url().includes('/account/acceptterms')) {
    await page.check('#accept-terms');
    await submit(page, 'main [data-accept-terms-button]');
  }

  // Set up the business: a small shop, everyone in the province, no union, no subcontractors.
  if (!page.url().includes('/app/business')) await go(page, L('/app/business'));
  await page.fill('input[name=LegalName]', sample.business);
  const picks = { all_in_province: ['yes'], headcount: ['n1_4', 'n1_5'], sector: ['retail', 'food'], unionized: ['no'], ai_hiring: ['no'], vehicles_equipment: ['no'], payroll_2m: ['no'], subcontractors: ['no'] };
  const questions = [...new Set(await page.$$eval('form input[type=radio][name^="Answers["]', inputs => inputs.map(i => i.name)))];
  for (const name of questions) {
    const c = name.match(/\[(.+)\]/)[1];
    let checked = false;
    for (const value of picks[c] ?? []) {
      const preferred = page.locator(`input[name="${name}"][value="${value}"]`);
      if (await preferred.count()) { await preferred.check(); checked = true; break; }
    }
    if (!checked) await page.locator(`input[name="${name}"]`).first().check();
  }
  await submit(page, 'main form button[type=submit]');

  // The staff: one signs from the emailed link on a phone, one has no email and signs on paper, one is still to sign.
  const form = 'form[action*="handler=Add"]';
  for (const person of sample.staff) {
    await go(page, L('/app/employees'));
    if (await page.locator(`${form} #hire-existing`).count()) await page.check(`${form} #hire-existing`);
    await page.fill(`${form} #FullName`, person.name);
    if (person.email) await page.fill(`${form} #Email`, person.email);
    await page.selectOption(`${form} #Language`, person.lang);
    if (await page.locator(`${form} #JobTitle`).count()) await page.fill(`${form} #JobTitle`, person.job);
    await page.fill(`${form} #StartedOn`, person.start);
    await submit(page, `${form} button[type=submit]`);
    person.employeeId = await page.locator('[data-added]').getAttribute('data-added');
    if (!person.employeeId) throw new Error(`${person.name} was not added`);
  }

  // Key people, once, before the policies.
  await go(page, L('/app/key-people'));
  const positions = await page.$$eval('#positions option', options => options.map(o => o.value));
  const pick = words => positions.find(p => words.some(w => p.toLowerCase().includes(w))) ?? positions[0];
  await page.fill('#name-signer', sample.signer.name);
  await page.fill('#position-signer', pick(sample.signer.position));
  if (await page.locator('#same-complaints').count() && await page.locator('#same-complaints').isChecked()) await page.uncheck('#same-complaints');
  if (await page.locator('#name-complaints').count()) {
    await page.fill('#name-complaints', sample.complaints.name);
    await page.fill('#position-complaints', pick(sample.complaints.position));
  }
  if (await page.locator('#same-privacy_officer').count()) {
    await page.check('#same-privacy_officer');
    if (await page.locator('#contact-privacy_officer').count()) await page.fill('#contact-privacy_officer', sample.owner);
  }
  await submit(page, 'main form button[type=submit]');

  // Adopt every template policy the business is offered (at most three), the empty boxes filled in plainly.
  await go(page, L('/app/policies'));
  const codes = [...new Set(await page.$$eval('main a[href*="/app/policy/"]', links => links.map(a => a.getAttribute('href').match(/\/app\/policy\/([a-z_]+)/)?.[1]).filter(Boolean)))]
    .filter(c => !c.startsWith('own'));
  if (!codes.includes('harassment_policy')) codes.unshift('harassment_policy');
  for (const code of codes.slice(0, 3)) {
    await go(page, L(`/app/policy/${code}`));
    for (const box of await page.locator('#policy-form input:not([type]), #policy-form input[type=text], #policy-form input[type=email], #policy-form input[type=tel], #policy-form textarea').all()) {
      if (!await box.isVisible() || await box.inputValue()) continue;
      if (!await box.evaluate(b => b.required)) continue;   // optional boxes stay empty, as a small business would leave them
      const type = await box.getAttribute('type');
      const multi = await box.evaluate(b => b.tagName === 'TEXTAREA');
      const label = (await box.evaluate(b => (document.querySelector(`label[for="${b.id}"]`)?.innerText ?? '') + ' ' + (b.getAttribute('name') ?? ''))).toLowerCase();
      const boxFr = (await box.getAttribute('lang')) ? (await box.getAttribute('lang')) === 'fr' : fr;
      const field = (await box.getAttribute('name') ?? '').match(/values\[([a-z_]+)/i)?.[1];
      const value = sample.answers[field] ?? (type === 'email' ? sample.owner
        : type === 'tel' ? '555-0100'
        : multi ? (boxFr ? '- Planchers glissants\n- Fours et plaques chaudes' : '- Ladders and high shelves\n- Box cutters')
        : /title|titre|poste|fonction|position/.test(label) ? (boxFr ? 'Propriétaire' : 'Owner')
        : /name|nom/.test(label) ? sample.signer.name
        : boxFr ? 'Voir le registre du personnel' : 'See the staff record');
      console.log(`  ${code}: filled "${label.trim()}" with "${value.split('\n')[0]}"`);
      await box.fill(value);
    }
    await submit(page, '#policy-form button[formaction*="handler=Adopt"]');
    if (!page.url().includes(`/app/policydocument/${code}`)) throw new Error(`adopting ${code} went to ${page.url()}`);
    console.log(`  adopted ${code}`);
  }
  const adopted = codes.slice(0, 3);

  // The right quiz answers, read from the owner's pages in the staff's language.
  const answers = [];
  for (const code of adopted) {
    await go(page, `${base}/${sample.staff[0].lang}/app/policydocument/${code}`);
    answers.push(...await page.$$eval('details ol li', items => items.map(li => {
      const span = li.querySelector('span');
      return { prompt: li.textContent.replace(span?.textContent ?? '', '').trim(), answer: (span?.textContent ?? '').replace(/^\(|\)$/g, '').split(/:\s*/).slice(1).join(': ').trim() };
    })));
  }

  // Send for signature: everyone with an email gets one link for all the policies.
  await go(page, L('/app/policydocument/harassment_policy'));
  await submit(page, 'form[action*="handler=RequestSignatures"] button[type=submit]');
  const signer = sample.staff.find(p => p.id === 'email');
  const mail = await mailTo(signer.email, new RegExp(`/${signer.lang}/sign/`));
  const link = mail.replace(/=\r?\n/g, '').match(new RegExp(`https?://[^\\s"<>']*/${signer.lang}/sign/[^\\s"<>']*`))[0].replace(/&amp;/g, '&');

  // The person signs every policy from the link, on a phone.
  const phone = await browser.newContext({ ...devices['Pixel 7'], ignoreHTTPSErrors: true, locale: fr ? 'fr-CA' : 'en-CA', extraHTTPHeaders: sampleAddress });
  const sign = await phone.newPage();
  await go(sign, link);
  for (let n = 0; n < 10 && await sign.locator('input[name=TypedName]').count(); n++) {
    for (const question of await sign.locator('form [id^="q-"]:has(input[type=radio])').all()) {
      const prompt = squash((await question.locator('.fw-semibold').innerText()).replace(/^\d+\.\s*/, ''));
      const right = answers.find(a => squash(a.prompt) === prompt);
      if (!right) throw new Error(`no right answer for "${prompt}"`);
      await question.getByLabel(right.answer, { exact: true }).check();
    }
    await sign.check('input[type=checkbox][name=Confirmed]');
    await sign.fill('input[name=TypedName]', signer.name);
    await submit(sign, 'main form button[type=submit]');
  }
  if (await sign.locator('[data-all-signed]').count() !== 1) throw new Error(`${signer.name} did not finish signing (${sign.url()})`);
  await phone.close();
  console.log(`  ${signer.name} signed from the email link on a phone`);

  // The person without email signs the printed policies; the owner records it, for each policy.
  const paper = sample.staff.find(p => p.id === 'paper');
  for (const code of adopted) {
    await go(page, L(`/app/policydocument/${code}`));
    const item = page.locator(`#employee-${paper.employeeId}`);
    await item.locator('summary').first().click();
    await item.locator('input[name=SignedOn]').fill(today);
    await submit(page, `#employee-${paper.employeeId} form[data-paper-form] button[type=submit]`);
  }
  console.log(`  ${paper.name} recorded as signed on paper`);

  // A training record for two people, without a certificate file.
  await go(page, L('/app/training'));
  const course = page.locator('#add-training input[name=TrainingCode]').first();
  await course.check();
  for (const person of sample.staff.filter(p => p.id !== 'pending'))
    await page.check(`#add-training input[name=EmployeeIds][value="${person.employeeId}"]`);
  await page.locator('#add-training details summary').first().click();
  if (await page.locator('#add-training input[name=Provider]').count()) await page.fill('#add-training input[name=Provider]', fr ? 'Formation interne' : 'In-house training');
  await submit(page, '#add-training button[type=submit]');
  console.log('  training recorded');

  // The first poster, recorded as posted (no photo).
  await go(page, L('/app/posters'));
  const card = page.locator('details[data-record-poster]').first();
  await card.locator('summary').click();
  const posterForm = `details[data-record-poster="${await card.getAttribute('data-record-poster')}"] form`;
  await page.fill(`${posterForm} input[name=PostedOn]`, today);
  if (await page.locator(`${posterForm} input[name=Location]`).count()) await page.fill(`${posterForm} input[name=Location]`, sample.location);
  await submit(page, `${posterForm} button[type=submit]`);
  console.log('  poster recorded');

  // What the app produces: the certificate of the signature from the link, the binder, and the adopted policy.
  await go(page, L('/app/policydocument/harassment_policy'));
  const certificate = await page.locator(`#employee-${signer.employeeId} [data-certificate]`).first().getAttribute('href');
  await save(page, new URL(certificate, base).href, sample.files.certificate);
  await save(page, L('/app/binder'), sample.files.binder);
  if (sample.files.policy) {
    await page.emulateMedia({ media: 'print' });
    // The PDF's title is the page's: without the site name, so the document never names the product (QT18-07).
    await page.evaluate(() => { document.title = document.title.replace(/\s*·\s*Complice.*$/, ''); });
    const file = path.join(outFolder, sample.files.policy);
    fs.mkdirSync(path.dirname(file), { recursive: true });
    await page.pdf({ path: file, format: 'Letter', printBackground: true, margin: { top: '0.6in', bottom: '0.6in', left: '0.6in', right: '0.6in' } });
    made.push(sample.files.policy);
    console.log(`${sample.files.policy} ${(fs.statSync(file).size / 1024).toFixed(0)} KB`);
  }
  await context.close();
}
await browser.close();
console.log(`made ${made.length} files in ${outFolder}`);
