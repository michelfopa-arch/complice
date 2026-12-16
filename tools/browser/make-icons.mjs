// Draws the tab icons and the YouTube avatar from the header's check-square mark (roadmap #98, design in
// docs/design/site-title-icon-2026-12-15.md). Run it again only when the mark or a province colour changes:
//
//   node make-icons.mjs
//
// Writes, per province (qc terracotta #a4461f, on teal #0f6e6a), under src/Complice.Web/wwwroot/icons/<province>/:
// icon.svg (flat, any size), favicon.ico (16 and 32 px PNGs inside) and apple-touch-icon.png (180 px, full-bleed, no
// transparency: iOS rounds the corners itself). And docs/marketing/youtube-avatar.png: 800 x 800 terracotta (one colour
// outside the two sites, Québec first), the check inside the circle YouTube shows. Rendered by Edge (or Chromium).
import { chromium } from 'playwright';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const provinces = { qc: '#a4461f', on: '#0f6e6a' };

// The white check of the header mark (site.css .navbar-brand::after): an L turned 45 degrees, a short leg and a long
// one, square ends. Drawn a little thicker than in the header so it holds at 16 px. viewBox 32 x 32.
const check = (scale = 1) =>
  `<g transform="translate(16 16)${scale === 1 ? '' : ` scale(${scale})`} translate(0 -2.8) rotate(45)">` +
  `<path d="M-4 7.5H4V-7.5" fill="none" stroke="#fff" stroke-width="4" stroke-linecap="square"/></g>`;

// The tab icon: the rounded square in the province colour, flat (a gradient is invisible at 16 px).
const tabIcon = colour =>
  `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32">` +
  `<rect width="32" height="32" rx="8" fill="${colour}"/>${check()}</svg>\n`;

// Full-bleed square (phone home screen, YouTube): the platform rounds or circles it; the check is smaller so it stays
// well inside a circle.
const fullBleed = (colour, scale) =>
  `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32">` +
  `<rect width="32" height="32" fill="${colour}"/>${check(scale)}</svg>\n`;

const browser = await chromium.launch({ channel: 'msedge' }).catch(() => chromium.launch());
const page = await browser.newPage();

async function png(svg, size, transparent) {
  await page.setViewportSize({ width: size, height: size });
  await page.setContent(`<!DOCTYPE html><html><body style="margin:0;background:transparent">` +
    `<img src="data:image/svg+xml;base64,${Buffer.from(svg).toString('base64')}" width="${size}" height="${size}" style="display:block"></body></html>`);
  await page.locator('img').evaluate(img => img.decode());
  return page.screenshot({ omitBackground: transparent, clip: { x: 0, y: 0, width: size, height: size } });
}

// An .ico file holding PNG images (read by every current browser and by Windows since Vista).
function ico(images) {
  const header = Buffer.alloc(6 + 16 * images.length);
  header.writeUInt16LE(0, 0);
  header.writeUInt16LE(1, 2);
  header.writeUInt16LE(images.length, 4);
  let offset = header.length;
  images.forEach(({ size, data }, i) => {
    const entry = 6 + 16 * i;
    header.writeUInt8(size % 256, entry);
    header.writeUInt8(size % 256, entry + 1);
    header.writeUInt16LE(1, entry + 4);      // colour planes
    header.writeUInt16LE(32, entry + 6);     // bits per pixel
    header.writeUInt32LE(data.length, entry + 8);
    header.writeUInt32LE(offset, entry + 12);
    offset += data.length;
  });
  return Buffer.concat([header, ...images.map(i => i.data)]);
}

for (const [province, colour] of Object.entries(provinces)) {
  const folder = path.join(root, 'src/Complice.Web/wwwroot/icons', province);
  fs.mkdirSync(folder, { recursive: true });
  const svg = tabIcon(colour);
  fs.writeFileSync(path.join(folder, 'icon.svg'), svg);
  fs.writeFileSync(path.join(folder, 'favicon.ico'), ico([
    { size: 16, data: await png(svg, 16, true) },
    { size: 32, data: await png(svg, 32, true) },
  ]));
  fs.writeFileSync(path.join(folder, 'apple-touch-icon.png'), await png(fullBleed(colour, 0.8), 180, false));
}
fs.writeFileSync(path.join(root, 'docs/marketing/youtube-avatar.png'), await png(fullBleed(provinces.qc, 0.62), 800, false));
await browser.close();
console.log('Icons written.');
