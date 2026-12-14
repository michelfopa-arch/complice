// The demo business every video films: "Café Beaubien" on the Québec site, a new account with an example.com address
// (made-up people only), in the test app started by make-video.ps1. Never the owner's account or real data.

export const business = 'Café Beaubien';
export const demoEmail = 'julie.tremblay@example.com';

// Answers of the set-up questions: a café of 10 to 19 people (the size the videos talk about).
export const answers = { all_in_province: 'yes', headcount: 'n10_19', sector: 'food', unionized: 'no', payroll_2m: 'no', subcontractors: 'no', ai_hiring: 'no', vehicles_equipment: 'no' };

// Signs a new demo owner in (the dev sign-in code is shown on the page in Development) and sets up the business.
export async function newDemoBusiness(newContext, lang, tag) {
  const context = await newContext();
  const page = await context.newPage();
  const email = demoEmail;   // make-video.ps1 deletes the previous demo business and account before each video
  await page.goto(`/${lang}/account/signin`);
  await page.fill('input[name=Email]', email);
  await Promise.all([page.waitForNavigation(), page.locator('main form button[type=submit]').first().click()]);
  const code = (await page.locator('.alert-warning strong').first().innerText()).replace(/\D/g, '');
  await page.fill('input[name=Code]', code);
  await Promise.all([page.waitForNavigation(), page.locator('main form button[type=submit]').first().click()]);
  if (!page.url().includes('/app/business')) throw new Error(`The demo sign-in went to ${page.url()}`);
  await page.fill('input[name=LegalName]', business);
  const questions = [...new Set(await page.$$eval('form input[type=radio][name^="Answers["]', inputs => inputs.map(i => i.name)))];
  for (const name of questions) {
    const code = name.match(/\[(.+)\]/)[1];
    const preferred = page.locator(`input[name="${name}"][value="${answers[code]}"]`);
    await (await preferred.count() ? preferred : page.locator(`input[name="${name}"]`).first()).check();
  }
  await Promise.all([page.waitForNavigation(), page.locator('main form button[type=submit]').first().click()]);
  if (!new URL(page.url()).pathname.endsWith('/app')) throw new Error(`The demo set-up went to ${page.url()}`);
  return { context, page, email };
}

// A screenshot of the dashboard's top, for the thumbnail.
export async function dashboardShot(page, lang) {
  await page.goto(`/${lang}/app`);
  await page.evaluate(() => document.getElementById('__pointer')?.remove());
  return page.screenshot({ clip: { x: 0, y: 0, width: 1280, height: 720 } });
}
