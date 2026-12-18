// The user guide screenshot of the contracts page (roadmap #102), per province and language, on a fresh fake business
// "Boulangerie Exemple": a contract for two people, one copy signed by all (drawn initials and signature, then the
// countersignature), the other waiting. With a review folder, also the signing page on a phone and the signed copy's
// pages as pictures, to look at. node tools/browser/guide-shots-contracts.mjs <port> <outRoot> <suffix> [only=on-en,...] [reviewDir]
import { chromium } from 'playwright';
import fs from 'node:fs';
import path from 'node:path';

const [port, outRoot, suffix, onlyArg, reviewDir] = process.argv.slice(2);
const only = onlyArg && onlyArg !== 'all' ? onlyArg.split(',') : null;
const sites = { on: `https://localhost:${port}`, qc: `https://quebec.dev.localhost:${port}` };
const browser = await chromium.launch({ channel: 'chrome' }).catch(() => chromium.launch());
const converter = await (await browser.newContext()).newPage();
const daysAgo = n => new Date(Date.now() - n * 86400000).toLocaleDateString('en-CA', { timeZone: 'America/Toronto' });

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
  console.log(`${file} ${(bytes.length / 1024).toFixed(0)} KB`);
}

async function submit(page, button) {
  await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.locator(button).first().click()]);
}

// A two-page sample contract (Helvetica text).
function samplePdf(fr) {
  const lines = fr
    ? [['Contrat de travail (exemple)', 'Boulangerie Exemple et la personne nommée ci-dessous.'], ['Conditions (exemple)', 'Texte fictif pour le guide.']]
    : [['Employment contract (sample)', 'Boulangerie Exemple and the person named below.'], ['Terms (sample)', 'Made-up text for the guide.']];
  const objects = [];
  const add = body => { objects.push(body); return objects.length; };
  const catalog = add(null), tree = add(null), font = add('<</Type/Font/Subtype/Type1/BaseFont/Helvetica/Encoding/WinAnsiEncoding>>');
  const kids = lines.map(([title, body]) => {
    const text = `BT /F1 20 Tf 72 700 Td (${title}) Tj 0 -32 Td /F1 12 Tf (${body}) Tj ET`;
    const content = add(`<</Length ${Buffer.byteLength(text, 'latin1')}>>\nstream\n${text}\nendstream`);
    return add(`<</Type/Page/Parent ${tree} 0 R/MediaBox[0 0 612 792]/Resources<</Font<</F1 ${font} 0 R>>>>/Contents ${content} 0 R>>`);
  });
  objects[catalog - 1] = `<</Type/Catalog/Pages ${tree} 0 R>>`;
  objects[tree - 1] = `<</Type/Pages/Kids[${kids.map(k => `${k} 0 R`).join(' ')}]/Count ${kids.length}>>`;
  let out = '%PDF-1.4\n';
  const offsets = objects.map((body, i) => { const at = Buffer.byteLength(out, 'latin1'); out += `${i + 1} 0 obj\n${body}\nendobj\n`; return at; });
  const xref = Buffer.byteLength(out, 'latin1');
  out += `xref\n0 ${objects.length + 1}\n0000000000 65535 f \n` + offsets.map(o => `${String(o).padStart(10, '0')} 00000 n \n`).join('');
  out += `trailer\n<</Size ${objects.length + 1}/Root ${catalog} 0 R>>\nstartxref\n${xref}\n%%EOF\n`;
  return Buffer.from(out, 'latin1');
}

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
const initials = [[[0.2, 0.75], [0.28, 0.2], [0.36, 0.75]], [[0.5, 0.25], [0.6, 0.2], [0.55, 0.75], [0.7, 0.7]]];
const signature = [[[0.06, 0.65], [0.12, 0.3], [0.18, 0.7], [0.26, 0.35], [0.33, 0.68], [0.42, 0.4], [0.5, 0.62], [0.6, 0.35], [0.7, 0.6], [0.85, 0.45]]];

async function initialAndSign(page, name, shots) {
  await page.locator('[data-page="1"][data-rendered="1"] canvas').waitFor({ timeout: 20000 });
  await drawOn(page, 'canvas[data-pad=initials]', initials);
  if (shots) await page.screenshot({ path: path.join(shots, 'sign-phone-initials.png'), fullPage: false });
  await page.click('[data-initials-ready]');
  const count = await page.locator('[data-page]').count();
  for (let i = 1; i <= count; i++) {
    await page.locator(`[data-page="${i}"] [data-page-foot]`).scrollIntoViewIfNeeded();
    await page.waitForFunction(i => !document.querySelector(`[data-initial-page="${i}"]`).disabled, i);
    await page.click(`[data-initial-page="${i}"]`);
    await page.locator(`[data-page="${i}"] [data-initialled-note]:not([hidden])`).waitFor();
    if (shots && i === 1) await page.screenshot({ path: path.join(shots, 'sign-phone-page1.png'), fullPage: false });
  }
  await drawOn(page, 'canvas[data-pad=signature]', signature);
  await page.check('#contract-confirm');
  await page.fill('#contract-name', name);
  if (shots) {
    await page.locator('[data-sign-form]').scrollIntoViewIfNeeded();
    await page.screenshot({ path: path.join(shots, 'sign-phone-signature.png'), fullPage: false });
  }
  await submit(page, '[data-sign-submit]');
}

// The pages of a PDF as PNG pictures, drawn with the site's PDF.js.
async function pdfPictures(page, url, prefix) {
  const pictures = await page.evaluate(async url => {
    const pdfjs = await import('/lib/pdfjs/pdf.min.mjs');
    pdfjs.GlobalWorkerOptions.workerSrc = '/lib/pdfjs/pdf.worker.min.mjs';
    const data = new Uint8Array(await (await fetch(url, { credentials: 'same-origin' })).arrayBuffer());
    const pdf = await pdfjs.getDocument({ data, isEvalSupported: false, standardFontDataUrl: '/lib/pdfjs/standard_fonts/' }).promise;
    const out = [];
    for (let i = 1; i <= pdf.numPages; i++) {
      const p = await pdf.getPage(i);
      const viewport = p.getViewport({ scale: 1.5 });
      const canvas = document.createElement('canvas');
      canvas.width = viewport.width; canvas.height = viewport.height;
      await p.render({ canvas, canvasContext: canvas.getContext('2d'), viewport }).promise;
      out.push(canvas.toDataURL('image/png'));
    }
    return out;
  }, url);
  pictures.forEach((d, i) => fs.writeFileSync(`${prefix}-page${i + 1}.png`, Buffer.from(d.split(',')[1], 'base64')));
}

for (const [province, base] of Object.entries(sites)) {
  for (const language of ['en', 'fr']) {
    const key = `${province}-${language}`;
    if (only && !only.includes(key)) continue;
    const fr = language === 'fr';
    const L = p => `/${language}${p}`;
    const shots = reviewDir ? path.join(reviewDir, key) : null;
    if (shots) fs.mkdirSync(shots, { recursive: true });
    const context = await browser.newContext({ ignoreHTTPSErrors: true, baseURL: base, viewport: { width: 1280, height: 900 }, locale: fr ? 'fr-CA' : 'en-CA' });
    const page = await context.newPage();

    await page.goto(L('/account/signin'));
    await page.fill('input[name=Email]', `guide-contracts-${key}-${suffix}@example.com`);
    await submit(page, 'main form button[type=submit]');
    await page.fill('input[name=Code]', (await page.locator('.code-spaced').innerText()).replace(/\D/g, ''));
    await submit(page, 'main form button[type=submit]');
    // Director decision 2026-12-16: the terms of use are accepted once, before the app.
    await page.check('#accept-terms');
    await submit(page, 'main [data-accept-terms-button]');
    await page.fill('input[name=LegalName]', 'Boulangerie Exemple');
    for (const name of [...new Set(await page.$$eval('form input[type=radio][name^="Answers["]', inputs => inputs.map(i => i.name)))])
      await page.locator(`input[name="${name}"]`).first().check();
    await submit(page, 'main form button[type=submit]');

    const form = 'form[action*="handler=Add"]';
    for (const person of [{ name: 'Alex Tremblay', email: 'alex.tremblay@example.com' }, { name: 'Sam Gagnon', email: 'sam.gagnon@example.com' }]) {
      await page.goto(L('/app/employees'));

      await page.fill(`${form} #FullName`, person.name);
      await page.fill(`${form} #Email`, person.email);
      await page.selectOption(`${form} #Language`, language);
      await page.fill(`${form} #StartedOn`, daysAgo(300));
      await submit(page, `${form} button[type=submit]`);
    }

    await page.goto(L('/app/contracts'));
    await page.fill('#Title', fr ? 'Contrat de travail' : 'Employment contract');
    await page.setInputFiles('#Pdf', { name: fr ? 'contrat-de-travail.pdf' : 'employment-contract.pdf', mimeType: 'application/pdf', buffer: samplePdf(fr) });
    for (const box of await page.locator('input[name=EmployeeIds]').all()) await box.check();
    if (shots) await page.screenshot({ path: path.join(shots, 'contracts-upload.png'), fullPage: true });
    await submit(page, '[data-contract-upload] button[type=submit]');
    const contractUrl = new URL(page.url()).pathname;

    // Alex signs from a link shown to the owner, on a phone.
    await submit(page, '[data-copy] form[action*="handler=Link"] button[type=submit]');
    const link = await page.locator('#signing-link-url').inputValue();
    const phone = await browser.newContext({ ignoreHTTPSErrors: true, viewport: { width: 390, height: 844 }, hasTouch: true, locale: fr ? 'fr-CA' : 'en-CA' });
    const sign = await phone.newPage();
    await sign.goto(link);
    if (shots) await sign.screenshot({ path: path.join(shots, 'sign-phone-top.png'), fullPage: false });
    await initialAndSign(sign, 'Alex Tremblay', shots);
    if (shots) await sign.screenshot({ path: path.join(shots, 'sign-phone-done.png'), fullPage: true });
    await phone.close();

    // The owner countersigns.
    await page.goto(contractUrl);
    await submit(page, '[data-countersign]');
    if (shots) await page.screenshot({ path: path.join(shots, 'countersign-desktop.png'), fullPage: false });
    await initialAndSign(page, 'Morgan Exemple', null);
    await page.evaluate(() => scrollTo(0, 0));
    if (shots) {
      await page.screenshot({ path: path.join(shots, 'contract-desktop.png'), fullPage: true });
      await pdfPictures(page, await page.locator('[data-copy-status="Signed"] [data-download-copy]').getAttribute('href'), path.join(shots, 'signed-copy'));
    }

    // The guide picture: the title and each person's copy with where it stands.
    await page.evaluate(() => document.querySelectorAll('[data-contract-message]').forEach(e => e.remove()));
    const top = await page.locator('main h1').boundingBox();
    const bottom = await page.locator('[data-contract-copies]').boundingBox();
    const sc = await page.evaluate(() => scrollY);
    const y = Math.max(0, top.y + sc - 16);
    const png = await page.screenshot({ clip: { x: Math.max(0, bottom.x - 16), y, width: Math.min(1280, bottom.width + 32), height: Math.min(760, bottom.y + sc + bottom.height + 16 - y) }, fullPage: true });
    await webp(png, path.join(outRoot, province, language, 'contracts.webp'));
    await context.close();
  }
}
await browser.close();
