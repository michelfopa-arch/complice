// Video 01: the free "which rules apply" quiz (scene 12) and the demo business's dashboard (scene 13).
import { newDemoBusiness, dashboardShot } from './demo.mjs';

const quiz = { all_in_province: 'yes', headcount: 'n10_19', sector: 'food', unionized: 'no', payroll_2m: 'no', subcontractors: 'no' };

export default {
  async setup({ newContext, lang }) {
    const { page } = await newDemoBusiness(newContext, lang, '01');
    const thumbnailShot = await dashboardShot(page, lang);
    return { lang, pages: { owner: page }, thumbnailShot };
  },

  scenes: {
    12: {
      prepare: async (page, { lang }) => { await page.goto(`/${lang}/tools/which-rules-apply`); await page.mouse.move(900, 500); },
      run: async act => {
        await act.wait(600);
        for (const [question, answer] of Object.entries(quiz)) {
          await act.click(`label[for="q-${question}-${answer}"]`, { pause: 200 });
        }
        await act.click('main form button[type=submit]', { navigates: true });
        await act.page.evaluate(() => document.getElementById('result')?.scrollIntoView());
        await act.wait(700);
        await act.scrollBy(520, Math.max(1500, act.remaining() * 1000 - 800));
      },
    },
    13: {
      prepare: async (page, { lang }) => { await page.goto(`/${lang}/app`); await page.mouse.move(1100, 650); },
      run: async act => {
        await act.wait(700);
        // The set-up steps, then the list of obligations ("each rule becomes a task").
        const total = Math.max(2400, act.remaining() * 1000 - 600);
        await act.scrollBy(380, total * 0.4);
        const obligation = act.page.locator('main a[href*="/app/obligation/"]').first();
        if (await obligation.count()) await act.scrollTo(obligation, { at: 0.25, ms: total * 0.6 });
        else await act.scrollBy(900, total * 0.6);
      },
    },
  },
};
