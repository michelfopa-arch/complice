// Draws the YouTube channel banner (2048 x 1152, YouTube's recommended size). Everything that matters sits inside the
// 1235 x 338 centre area that YouTube shows on every device; the rest is plain colour. Run: node make-banner.mjs
// Writes docs/marketing/youtube-banner.png. Same mark and terracotta as the avatar (make-icons.mjs).
import { chromium } from 'playwright';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const out = path.join(root, 'docs/marketing/youtube-banner.png');

const mark =
  `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32" width="150" height="150">` +
  `<rect width="32" height="32" rx="8" fill="#fff"/>` +
  `<g transform="translate(16 16) translate(0 -2.8) rotate(45)">` +
  `<path d="M-4 7.5H4V-7.5" fill="none" stroke="#a4461f" stroke-width="4" stroke-linecap="square"/></g></svg>`;

const html = `<!DOCTYPE html><html><head><meta charset="utf-8"><style>
  html,body{margin:0;width:2048px;height:1152px}
  body{background:linear-gradient(135deg,#a4461f,#7d3214);display:flex;align-items:center;justify-content:center;
       font-family:"Segoe UI",system-ui,sans-serif;color:#fff}
  .safe{width:1235px;height:338px;display:flex;align-items:center;gap:48px}
  h1{margin:0;font-size:120px;font-weight:700;letter-spacing:-2px;line-height:1}
  p{margin:18px 0 0;font-size:38px;line-height:1.25;opacity:.95}
</style></head><body><div class="safe">${mark}<div>
  <h1>Complice</h1>
  <p>Politiques, signatures et preuves pour les petites entreprises<br>Policies, signatures and proof for small businesses</p>
</div></div></body></html>`;

const browser = await chromium.launch({ channel: 'msedge' }).catch(() => chromium.launch());
const page = await browser.newPage({ viewport: { width: 2048, height: 1152 } });
await page.setContent(html);
await page.screenshot({ path: out });
await browser.close();
console.log('wrote', out);
