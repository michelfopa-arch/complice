// Video 03: the team signs the adopted harassment policy. The owner adds a person, sends the links; the person reads
// the email and signs on a phone (a phone-sized window); the owner sees who signed.
import fs from 'node:fs';
import path from 'node:path';
import { newDemoBusiness } from './demo.mjs';

const team = {
  // The person filmed being added and signing first, then the two already on the list.
  fr: { signer: { name: 'Léa Côté', email: 'lea.cote@example.com', job: 'Service aux tables', language: 'fr' },
        others: [{ name: 'Samir Haddad', email: 'samir.haddad@example.com', job: 'Cuisine', language: 'en' },
                 { name: 'Alex Morin', email: 'alex.morin@example.com', job: 'Caisse', language: 'fr' }] },
  en: { signer: { name: 'Samir Haddad', email: 'samir.haddad@example.com', job: 'Cook', language: 'en' },
        others: [{ name: 'Léa Côté', email: 'lea.cote@example.com', job: 'Server', language: 'fr' },
                 { name: 'Alex Morin', email: 'alex.morin@example.com', job: 'Cashier', language: 'fr' }] },
};
const today = () => new Date().toLocaleDateString('en-CA', { timeZone: 'America/Toronto' });
const squash = s => s.replace(/\s+/g, ' ').trim();
const sleep = ms => new Promise(r => setTimeout(r, ms));

async function addEmployee(page, lang, person, startedOn) {
  await page.goto(`/${lang}/app/employees`);
  const form = 'form[action*="handler=Add"]';
  await page.fill(`${form} #FullName`, person.name);
  await page.fill(`${form} #Email`, person.email);
  await page.fill(`${form} #JobTitle`, person.job);
  await page.selectOption(`${form} #Language`, person.language);
  await page.fill(`${form} #StartedOn`, startedOn);
  await Promise.all([page.waitForNavigation(), page.locator(`${form} button[type=submit]`).click()]);
}

// The newest email to `to` sent after `after` (the test app writes them as .eml files).
async function mailTo(folder, to, after) {
  for (let i = 0; i < 60; i++) {
    const files = fs.readdirSync(folder).filter(f => f.endsWith('.eml')).map(f => path.join(folder, f))
      .filter(f => fs.statSync(f).mtimeMs >= after - 1000).sort((a, b) => fs.statSync(b).mtimeMs - fs.statSync(a).mtimeMs);
    for (const f of files) {
      const text = fs.readFileSync(f, 'utf8');
      if (new RegExp(`^To: ${to.replace(/[.+]/g, '\\$&')}\\s*$`, 'mi').test(text)) return text;
    }
    await sleep(500);
  }
  throw new Error(`No email to ${to}`);
}

function decodeSubject(raw) {
  return raw.replace(/=\?utf-8\?B\?([^?]+)\?=/gi, (_, b) => Buffer.from(b, 'base64').toString('utf8')).replace(/\s+/g, ' ').trim();
}

// A plain phone mail app showing the message.
function inboxHtml(mail, lang, recipient) {
  const subject = decodeSubject(mail.match(/^Subject: (.+(?:\n\s+.+)*)$/m)[1]);
  // The link's address (a test address with a personal token) is not shown: the button is enough.
  const html = mail.split(/Content-Type: text\/html; charset=utf-8\r?\n\r?\n/)[1].split(/\r?\n--complice-/)[0]
    .replace(/<p style="font-size:13px">https?:[^<]*<\/p>/, '');
  const t = lang === 'fr' ? { box: 'Boîte de réception', from: 'Café Beaubien par Complice', to: 'À' } : { box: 'Inbox', from: 'Café Beaubien via Complice', to: 'To' };
  return `<!doctype html><html lang="${lang}"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width">
  <style>body{margin:0;font-family:"Segoe UI",system-ui,sans-serif;background:#fff;color:#1d2330}
  .bar{padding:14px 16px;background:#f2f4f6;font-weight:600;font-size:17px;border-bottom:1px solid #e3e1db}
  .head{padding:18px 16px 10px;border-bottom:1px solid #eee} h1{font-size:21px;line-height:1.3;margin:0 0 12px}
  .from{display:flex;gap:10px;align-items:center;font-size:14px}.av{width:38px;height:38px;border-radius:50%;background:#a4461f;color:#fff;display:grid;place-items:center;font-weight:700}
  .muted{color:#565d68;font-size:13px}.body{padding:16px;font-size:16px;line-height:1.5}</style></head>
  <body><div class="bar">‹ ${t.box}</div><div class="head"><h1>${subject}</h1>
  <div class="from"><div class="av">C</div><div><div><b>${t.from}</b></div><div class="muted">${t.to} ${recipient.name}</div></div></div></div>
  <div class="body">${html}</div></body></html>`;
}

async function fillPolicy(page) {
  const values = { fr: ['Julie Tremblay', 'Propriétaire', 'Owner', 'Sam Gagnon', 'Comptable', 'Accountant', 'Julie Tremblay', 'Propriétaire', 'Owner'] };
  const names = page.locator('#policy-form input:not([lang]):not([type=date]):not([type=hidden])');
  const titles = page.locator('#policy-form input[lang]');
  for (let i = 0; i < await names.count(); i++) await names.nth(i).fill(['Julie Tremblay', 'Sam Gagnon', 'Julie Tremblay'][i] ?? 'Julie Tremblay');
  for (let i = 0; i < await titles.count(); i++) {
    const french = (await titles.nth(i).getAttribute('lang')) === 'fr';
    const person = Math.floor(i / 2);
    await titles.nth(i).fill(person === 1 ? (french ? 'Comptable' : 'Accountant') : (french ? 'Propriétaire' : 'Owner'));
  }
  for (const box of await page.locator('#policy-form textarea').all()) if (!(await box.inputValue())) await box.fill(values.fr[0]);
}

export default {
  async setup({ newContext, lang, mail }) {
    const { page } = await newDemoBusiness(newContext, lang, '03');
    // The harassment policy, adopted (video 2), and the two people already on the list.
    await page.goto(`/${lang}/app/policy/harassment_policy`);
    await fillPolicy(page);
    await Promise.all([page.waitForNavigation(), page.locator('#policy-form button[formaction*="handler=Adopt"]').click()]);
    if (!page.url().includes('/app/policydocument/harassment_policy')) throw new Error(`Adopting went to ${page.url()}`);
    for (const person of team[lang].others) await addEmployee(page, lang, person, today());

    // The quiz's right answers, as the owner's page lists them, in the signer's language (the video's).
    await page.goto(`/${lang}/app/policydocument/harassment_policy`);
    const answers = await page.$$eval('details ol li', items => items.map(li => {
      const span = li.querySelector('span');
      return { prompt: li.textContent.replace(span?.textContent ?? '', '').trim(), answer: (span?.textContent ?? '').replace(/^\(|\)$/g, '').split(/:\s*/).slice(1).join(': ').trim() };
    }));
    const phone = await newContext({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2.77, isMobile: true, hasTouch: true });
    const phonePage = await phone.newPage();
    const thumbnailShot = null;   // set after scene 10 (the list with a signature)
    return { lang, mail, answers, pages: { owner: page, phone: phonePage }, thumbnailShot, signer: team[lang].signer };
  },

  scenes: {
    3: {
      prepare: async (page, { lang }) => { await page.goto(`/${lang}/app/employees`); await page.mouse.move(900, 200); },
      run: async (act, { signer }) => {
        const form = 'form[action*="handler=Add"]';
        await act.wait(500);
        await act.type(`${form} #FullName`, signer.name, { delay: 55 });
        await act.type(`${form} #Email`, signer.email, { delay: 35 });
        await act.type(`${form} #JobTitle`, signer.job, { delay: 45 });
        await act.point(`${form} #Language`);
        await act.page.selectOption(`${form} #Language`, signer.language);
        await act.wait(300);
        await act.point(`${form} #StartedOn`);
        await act.page.fill(`${form} #StartedOn`, today());
        await act.wait(Math.max(300, act.remaining() * 1000 - 2200));
        await act.click(`${form} button[type=submit]`, { navigates: true });
      },
    },
    4: {
      prepare: async (page, { lang }) => { await page.goto(`/${lang}/app/employees`); },
      run: async act => { await act.wait(600); await act.point('#import-link', { ms: 1000 }); },
    },
    5: {
      prepare: async (page, { lang }) => { await page.goto(`/${lang}/app/policies`); },
      run: async act => {
        await act.wait(500);
        await act.click('main a[href*="/app/policydocument/harassment_policy"]', { navigates: true });
        await act.wait(500);
        const title = act.page.locator('section h2').filter({ hasText: /signature/i }).first();
        await act.scrollTo(title, { at: 0.15, ms: 1800 });
      },
    },
    6: {
      run: async (act, state) => {
        await act.wait(700);
        state.requested = Date.now();
        await act.click('form[action*="handler=RequestSignatures"] button[type=submit]', { navigates: true });
        const alert = act.page.locator('section .alert-success').first();
        await act.scrollTo(alert, { at: 0.3, ms: 700 });
        await act.point(alert);
      },
    },
    7: {
      on: 'phone',
      prepare: async (page, state) => {
        const mail = await mailTo(state.mail, state.signer.email, state.requested);
        await page.setContent(inboxHtml(mail, state.lang, state.signer), { waitUntil: 'load' });
        await page.evaluate(() => document.getElementById('__pointer')?.remove());
      },
      run: async act => {
        await act.wait(Math.max(1000, act.remaining() * 1000 - 2500));
        const button = act.page.locator('.body a').first();
        await act.page.evaluate(() => {
          const s = document.createElement('style');
          s.textContent = '#__pointer{transform-origin:0 0}';
          document.head.appendChild(s);
        });
        await act.click(button, { navigates: true });
      },
    },
    8: {
      on: 'phone',
      run: async (act, state) => {
        await act.wait(1200);
        await act.scrollBy(1800, 3500);
        const quiz = act.page.locator('form fieldset legend').first();
        await act.scrollTo(quiz, { at: 0.12, ms: 1500 });
        await act.wait(1500);
        for (const question of await act.page.locator('form [id^="q-"]:has(input[type=radio])').all()) {
          const prompt = squash((await question.locator('.fw-semibold').innerText()).replace(/^\d+\.\s*/, ''));
          const right = state.answers.find(a => squash(a.prompt) === prompt);
          if (!right) throw new Error(`No right answer for "${prompt}"`);
          const label = question.locator('label').filter({ hasText: new RegExp(`^\\s*${right.answer.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\s*$`) }).first();
          await act.click(label, { pause: 300 });
          await act.wait(600);
        }
      },
    },
    9: {
      on: 'phone',
      run: async (act, { signer }) => {
        await act.wait(400);
        await act.click('input[name=Confirmed]');
        await act.type('input[name=TypedName]', signer.name, { delay: 70 });
        await act.click('main form button[type=submit]', { navigates: true });
        const alert = act.page.locator('.alert').first();
        await act.scrollTo(alert, { at: 0.2, ms: 600 });
      },
    },
    10: {
      prepare: async page => {
        await page.reload({ waitUntil: 'load' });
        const title = page.locator('section h2').filter({ hasText: /signature/i }).first();
        await title.scrollIntoViewIfNeeded();
        await page.evaluate(() => scrollBy(0, -200));
      },
      run: async (act, state) => {
        await act.wait(600);
        const title = act.page.locator('section h2').filter({ hasText: /signature/i }).first();
        await act.scrollTo(title, { at: 0.15, ms: 900 });
        await act.point(act.page.locator('section li.list-group-item').filter({ hasText: state.signer.name }).locator('.badge').first(), { ms: 900 });
        await act.wait(2500);
        await act.point(act.page.locator('section li.list-group-item').filter({ hasNotText: state.signer.name }).first().locator('.text-muted, .badge').last(), { ms: 900 });
        await act.page.evaluate(() => document.getElementById('__pointer')?.style.setProperty('opacity', '0'));
        state.thumbnailShot = await act.page.screenshot({ clip: { x: 0, y: 0, width: 1280, height: 720 } });
        await act.page.evaluate(() => document.getElementById('__pointer')?.style.setProperty('opacity', '1'));
      },
    },
    11: {
      run: async act => {
        await act.wait(1200);
        await act.point('form[action*="handler=RequestSignatures"] button[type=submit]', { ms: 900 });
        await act.wait(Math.max(500, act.remaining() * 1000 - 3000));
        await act.click('form[action*="handler=RequestSignatures"] button[type=submit]', { navigates: true });
        const alert = act.page.locator('section .alert-success').first();
        await act.scrollTo(alert, { at: 0.3, ms: 600 });
      },
    },
    12: {
      prepare: async (page, { lang }) => { await page.goto(`/${lang}/app`); },
      run: async act => {
        await act.wait(500);
        const tile = act.page.locator('main').getByText(/Signatures (du personnel|des employés)|Employee signatures/).first();
        if (await tile.count()) { await act.scrollTo(tile, { at: 0.35, ms: 1500 }); await act.point(tile); }
        await act.wait(1500);
        const reminder = act.page.locator('main h2, main h3').filter({ hasText: /rappel|reminder/i }).first();
        if (await reminder.count()) { await act.scrollTo(reminder, { at: 0.3, ms: 1800 }); await act.point(reminder); }
      },
    },
  },
};
