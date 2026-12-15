// Browser path step: the site before the public launch (Director decision 2026-12-14, docs/seo/search-console-steps.md).
// Run by scripts/e2e-check.ps1 against an app started as on Azure before the launch: Seo:NoIndex=true and
// Seo:IndexAllowList:QC=home,pilot,guides,tools,pricing,accountants,user-guide.
//
//   node seo-preview.mjs <baseUrl> <report.json>
//
// On the Québec host (quebec.dev.localhost) the allowed pages can be listed: no noindex header or tag, a canonical
// and hreflang alternates on the Québec domain only, listed in the sitemap, open in robots.txt. Every other Québec page
// says noindex and is not in the sitemap. On the Ontario host (localhost) every page says noindex, robots.txt closes
// everything and there is no sitemap. Exits with 1 when a check fails; a screenshot goes to failures/.
import { chromium } from 'playwright';
import fs from 'node:fs';
import path from 'node:path';

const [base, outFile] = process.argv.slice(2);
const ontario = new URL(base).origin;
const quebec = (() => { const url = new URL(base); url.hostname = 'quebec.dev.localhost'; return url.origin; })();
const failDir = path.join(path.dirname(outFile), 'failures');
const name = 'Before launch: only the Québec public pages can be listed';

class PathError extends Error {}
function check(condition, message) { if (!condition) throw new PathError(message); }

const browser = await chromium.launch({ channel: 'chrome' }).catch(() => chromium.launch());
const context = await browser.newContext({ ignoreHTTPSErrors: true });
const page = await context.newPage();
const head = () => page.evaluate(() => ({
  robots: document.querySelector('meta[name=robots]')?.content ?? '',
  canonical: document.querySelector('link[rel=canonical]')?.href ?? '',
  alternates: [...document.querySelectorAll('link[rel=alternate][hreflang]')].map(l => l.href),
}));
const noIndexHeader = response => (response.headers()['x-robots-tag'] ?? '').includes('noindex');

async function run() {
  const listed = ['/fr', '/en', '/fr/pilot', '/en/pilot', '/fr/guides', '/fr/guides/indemnite-de-vacances-quebec',
    '/en/guides/quebec-vacation-pay', '/fr/tools', '/fr/tools/which-rules-apply', '/fr/tools/quebec-vacation-pay-calculator',
    '/fr/pricing', '/fr/for-accountants', '/fr/guide-utilisation', '/en/user-guide'];
  for (const p of listed) {
    const url = quebec + p;
    const response = await page.goto(url);
    check(response.status() === 200, `${url} answered ${response.status()}`);
    check(!noIndexHeader(response), `${url}: X-Robots-Tag ${response.headers()['x-robots-tag']}`);
    const tags = await head();
    check(!tags.robots.includes('noindex'), `${url} says noindex`);
    check(tags.canonical === url, `${url}: canonical is ${tags.canonical}`);
    check(tags.alternates.length === 3 && tags.alternates.every(h => h.startsWith(quebec + '/')), `${url}: hreflang ${tags.alternates.join(' ')}`);
  }

  const unlisted = ['/fr/obligations', '/fr/help', '/fr/terms', '/fr/privacy', '/fr/for-business-support', '/fr/account/signin'];
  for (const p of unlisted) {
    const url = quebec + p;
    const response = await page.goto(url);
    const tags = await head();
    check(noIndexHeader(response) && tags.robots.includes('noindex') && !tags.canonical, `${url} can be listed before the launch`);
  }

  const robots = await (await page.goto(quebec + '/robots.txt')).text();
  check(!/^Disallow: \/$/m.test(robots) && robots.includes(`Sitemap: ${quebec}/sitemap.xml`) && robots.includes('Disallow: /fr/app'),
    `${quebec}/robots.txt: ${robots}`);
  const sitemapResponse = await page.goto(quebec + '/sitemap.xml');
  check(sitemapResponse.status() === 200, `${quebec}/sitemap.xml answered ${sitemapResponse.status()}`);
  const sitemap = await sitemapResponse.text();
  for (const p of listed) check(sitemap.includes(`<loc>${quebec}${p}</loc>`), `the Québec sitemap does not list ${p}`);
  for (const p of unlisted) check(!['<', '"', '/'].some(end => sitemap.includes(`${quebec}${p}${end}`)), `the Québec sitemap lists ${p}`);
  check(!sitemap.includes(`${ontario}/`), 'the Québec sitemap names the Ontario site');

  // The files for crawlers: no X-Robots-Tag, and HEAD answers 200 with the same headers and no body.
  // Asked from the page (the browser resolves quebec.dev.localhost; Node does not).
  const headOf = file => page.evaluate(async f => {
    const r = await fetch(f, { method: 'HEAD' });
    return { status: r.status, type: r.headers.get('content-type'), length: r.headers.get('content-length'), robots: r.headers.get('x-robots-tag') };
  }, file);
  for (const file of ['/robots.txt', '/sitemap.xml']) {
    const url = quebec + file;
    const get = await page.goto(url);
    const getHeaders = get.headers();
    const answer = await headOf(file);
    check(!getHeaders['x-robots-tag'], `${url}: X-Robots-Tag ${getHeaders['x-robots-tag']}`);
    check(answer.status === 200 && !answer.robots, `HEAD ${url} answered ${answer.status}, X-Robots-Tag ${answer.robots}`);
    check(answer.type === getHeaders['content-type'] && answer.length === getHeaders['content-length'],
      `HEAD ${url}: ${answer.type} ${answer.length}, GET: ${getHeaders['content-type']} ${getHeaders['content-length']}`);
  }
  await page.goto(ontario + '/robots.txt');
  const ontarioHead = await headOf('/robots.txt');
  check(ontarioHead.status === 200, `HEAD ${ontario}/robots.txt answered ${ontarioHead.status}`);

  for (const p of ['/en', '/fr', '/en/guides/vacation-pay', '/en/pricing', '/en/pilot', '/en/tools/which-rules-apply', '/en/for-accountants']) {
    const url = ontario + p;
    const response = await page.goto(url);
    check(noIndexHeader(response) && (await head()).robots.includes('noindex'), `${url} can be listed before the launch`);
  }
  const ontarioRobots = await (await page.goto(ontario + '/robots.txt')).text();
  check(ontarioRobots.replace(/\r/g, '') === 'User-agent: *\nDisallow: /\n', `${ontario}/robots.txt: ${ontarioRobots}`);
  const ontarioSitemap = await page.goto(ontario + '/sitemap.xml');
  check(ontarioSitemap.status() === 404, `${ontario}/sitemap.xml answered ${ontarioSitemap.status()}`);
}

let result;
const started = Date.now();
try {
  await run();
  result = { name, status: 'passed', seconds: (Date.now() - started) / 1000 };
  console.log(`  ok ${name}`);
} catch (error) {
  fs.mkdirSync(failDir, { recursive: true });
  const shot = path.join(failDir, 'before-launch-search-engines.png');
  await page.screenshot({ path: shot, fullPage: true }).catch(() => {});
  const message = error instanceof PathError ? error.message : String(error.message ?? error).split('\n')[0];
  result = { name, status: 'failed', message, screenshot: shot };
  console.log(`  XX ${name}: ${message}`);
}
await browser.close();
fs.writeFileSync(outFile, JSON.stringify({ base, when: new Date().toISOString(), results: [result] }, null, 2));
process.exit(result.status === 'passed' ? 0 : 1);
