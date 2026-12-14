// Video 02: adopt the Québec harassment policy in the demo business (no policy adopted yet).
import { newDemoBusiness, dashboardShot } from './demo.mjs';

// The form's boxes, in order: the person who receives complaints, the second person, who adopts (name, then job
// title in the page's language box and the other language's box).
const people = {
  fr: [['Julie Tremblay', 'Propriétaire', 'Owner'], ['Sam Gagnon', 'Comptable', 'Accountant'], ['Julie Tremblay', 'Propriétaire', 'Owner']],
  en: [['Julie Tremblay', 'Owner', 'Propriétaire'], ['Sam Gagnon', 'Accountant', 'Comptable'], ['Julie Tremblay', 'Owner', 'Propriétaire']],
};

// The name box of person i and its two title boxes (page language first), found by the form's order.
async function boxes(page, i) {
  const names = page.locator('#policy-form input:not([lang]):not([type=date]):not([type=hidden])');
  const titles = page.locator('#policy-form input[lang]');
  return { name: names.nth(i), title: titles.nth(i * 2), other: titles.nth(i * 2 + 1) };
}

async function fill(act, i, lang, fast = false) {
  const [name, title, other] = people[lang][i];
  const b = await boxes(act.page, i);
  await act.type(b.name, name, { delay: fast ? 45 : 70 });
  await act.type(b.title, title, { delay: fast ? 45 : 70 });
  await act.type(b.other, other, { delay: fast ? 45 : 70 });
}

export default {
  async setup({ newContext, lang }) {
    const { page } = await newDemoBusiness(newContext, lang, '02');
    const thumbnailShot = await (async () => {
      await page.goto(`/${lang}/app/policy/harassment_policy`);
      await page.evaluate(() => document.getElementById('__pointer')?.remove());
      return page.screenshot({ clip: { x: 0, y: 0, width: 1280, height: 720 } });
    })();
    return { lang, pages: { owner: page }, thumbnailShot };
  },

  scenes: {
    3: {
      prepare: async (page, { lang }) => { await page.goto(`/${lang}/app/policies`); await page.mouse.move(900, 300); },
      run: async (act, { lang }) => {
        const link = act.page.locator('main a[href*="/app/policy/harassment_policy"]').first();
        await act.wait(1200);
        await act.scrollTo(link, { at: 0.55, ms: 1200 });
        await act.wait(Math.max(500, act.remaining() * 1000 - 3500));
        await act.click(link, { navigates: true });
      },
    },
    4: {
      prepare: async page => { await page.evaluate(() => scrollTo(0, 0)); await page.mouse.move(1000, 400); },
      run: async act => {
        await act.wait(800);
        await act.scrollBy(2600, Math.max(3000, act.remaining() * 1000 - 2600));
        await act.wait(500);
        await act.scrollBy(-99999, 1000);
      },
    },
    5: { run: async (act, { lang }) => { await act.wait(600); await fill(act, 0, lang); } },
    6: { run: async (act, { lang }) => { await act.wait(400); await fill(act, 1, lang); } },
    7: {
      run: async (act, { lang }) => {
        await act.wait(300);
        await fill(act, 2, lang, true);
        await act.point('#policy-form input[type=date]');
      },
    },
    8: {
      run: async act => {
        await act.wait(500);
        await act.click('#policy-form button[formaction*="handler=Preview"]', { navigates: true });
        const heading = act.page.locator('main .col-lg-8 h2, main .col-lg-8 h3').filter({ hasText: /désign|Designat|plainte|complain/i }).first();
        if (await heading.count()) await act.scrollTo(heading, { at: 0.25, ms: 1200 });
        await act.wait(Math.max(800, act.remaining() * 1000 / 2 - 1500));
        await act.scrollBy(-99999, 700);
        await act.click('main .col-lg-8 button[form="policy-form"]', { navigates: true });
        await act.wait(Math.max(600, act.remaining() * 1000 - 2400));
        await act.click('main .col-lg-8 button[form="policy-form"]', { navigates: true });
      },
    },
    9: {
      run: async act => {
        await act.wait(700);
        await act.click('#policy-form button[formaction*="handler=Adopt"]', { navigates: true });
        await act.point('.alert-success', { ms: 800 });
      },
    },
    10: {
      prepare: async page => { await page.evaluate(() => { window.print = () => {}; }); },
      run: async act => {
        await act.wait(800);
        const print = act.page.locator('main button, main a').filter({ hasText: /Imprimer|Print/ }).first();
        await act.click(print);
        // Headless Chrome has no print dialog: show the printed page instead.
        await act.page.emulateMedia({ media: 'print' });
        await act.page.evaluate(() => scrollTo(0, 0));
        await act.page.mouse.move(-50, -50);
        await act.hold();
        await act.page.emulateMedia({ media: 'screen' });
      },
    },
    11: {
      run: async act => {
        await act.wait(500);
        const signatures = act.page.locator('main h2, main h3').filter({ hasText: /signature/i }).first();
        await act.scrollTo(signatures, { at: 0.2, ms: 2000 });
      },
    },
  },
};
