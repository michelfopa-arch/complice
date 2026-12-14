// Branded slides, end screen and thumbnail as HTML, rendered to PNG with Playwright. Colours and fonts are the app's
// own tokens (src/Complice.Web/wwwroot/css/site.css); the Québec site's colour is terracotta, Ontario's is teal, and a
// Québec video never shows Ontario's look.
const brands = {
  qc: { brand: '#a4461f', dark: '#843513', soft: '#fbeee8', panel: '#fdf6f2', place: 'Québec' },
  on: { brand: '#0f6e6a', dark: '#0b5653', soft: '#e6f2f1', panel: '#f5f8f7', place: 'Ontario' },
};

const words = {
  fr: { source: 'Source officielle', sources: 'Sources officielles', link: 'Lien dans la description', next: 'Vidéo suivante' },
  en: { source: 'Official source', sources: 'Official sources', link: 'Link in the description', next: 'Next video' },
};

// Escapes for HTML, with the typography of print: curly apostrophes, "1er" with a raised "er".
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
  .replace(/'/g, '’').replace(/(\d) (?=\S)/g, '$1&nbsp;').replace(/\b1er\b/g, '1<sup style="font-size:.6em">er</sup>');
const isAddress = s => /\[(ADRESSE|QUÉBEC SITE|ONTARIO SITE)[^\]]*\]/i.test(s);

function css(b) {
  return `
  * { box-sizing: border-box; margin: 0; padding: 0; }
  html, body { width: 1920px; height: 1080px; overflow: hidden; }
  body { font-family: "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif; color: #1d2330; background: #f7f6f3;
         -webkit-font-smoothing: antialiased; }
  .display { font-family: "Segoe UI Variable Display", "Segoe UI", system-ui, sans-serif; letter-spacing: -0.02em; }
  .mark { display: inline-flex; align-items: center; gap: 18px; font-family: "Segoe UI Variable Display", "Segoe UI", sans-serif;
          font-weight: 800; font-size: 44px; letter-spacing: -0.03em; }
  .badge { position: relative; width: 56px; height: 56px; border-radius: 16px; flex: none;
           background: linear-gradient(145deg, ${b.brand} 0%, ${b.dark} 100%); box-shadow: inset 0 0 0 2px rgba(255,255,255,.12); }
  .badge::after { content: ""; position: absolute; left: 20px; top: 10px; width: 14px; height: 26px; border: solid #fff;
                  border-width: 0 6px 6px 0; transform: rotate(45deg); }
  .on-brand .badge { background: #fff; }
  .on-brand .badge::after { border-color: ${b.brand}; }
  .place { font-size: 30px; font-weight: 600; padding: 10px 26px; border-radius: 999px; background: ${b.soft}; color: ${b.dark}; }
  .on-brand .place { background: rgba(255,255,255,.16); color: #fff; }
  header { position: absolute; left: 120px; right: 120px; top: 72px; display: flex; justify-content: space-between; align-items: center; }
  `;
}

function header(b) {
  return `<header><span class="mark"><span class="badge"></span>Complice</span><span class="place">${esc(b.place)}</span></header>`;
}

// One slide. `revealed`: how many of the lines after the title are shown (the others keep their place, hidden).
export function slideHtml(slide, { lang, province = 'qc', revealed = Infinity }) {
  const b = brands[province];
  const w = words[lang];
  if (slide.end) return endHtml(slide, { lang, province });
  const [title, ...rest] = slide.lines;
  const hero = !slide.footer && slide.lines.length <= 2;
  if (hero) {
    return `<!doctype html><html lang="${lang}"><head><meta charset="utf-8"><style>${css(b)}
      body { background: linear-gradient(150deg, ${b.brand} 0%, ${b.dark} 100%); color: #fff; }
      main { position: absolute; left: 120px; right: 220px; top: 330px; }
      h1 { font-size: 112px; line-height: 1.05; font-weight: 800; }
      p { margin-top: 44px; font-size: 60px; line-height: 1.2; font-weight: 500; opacity: .92; }
      .rule { width: 160px; height: 10px; border-radius: 5px; background: rgba(255,255,255,.55); margin-bottom: 56px; }
    </style></head><body class="on-brand">${header(b)}<main><div class="rule"></div>
      <h1 class="display">${esc(title)}</h1>${rest.length ? `<p>${esc(rest.join(' '))}</p>` : ''}</main></body></html>`;
  }

  const number = title.match(/^(\d+)\.\s+(.*)$/);
  const heading = number ? number[2] : title;
  const items = rest.map((line, i) => {
    const colon = line.match(/^(.+?)\s:\s(.+)$/) ?? line.match(/^(.+?):\s(.+)$/);
    const content = colon ? `<strong>${esc(colon[1])}</strong> <span class="sep">→</span> ${esc(colon[2])}` : esc(line);
    return `<li style="visibility:${i < revealed ? 'visible' : 'hidden'}"><span class="tick"></span><span>${content}</span></li>`;
  }).join('');
  const many = rest.length >= 4 || rest.some(l => l.length > 60);
  const sources = slide.footer ? slide.footer.split(/\s+·\s+/) : [];
  return `<!doctype html><html lang="${lang}"><head><meta charset="utf-8"><style>${css(b)}
    body::before { content: ""; position: absolute; left: 0; top: 0; bottom: 0; width: 24px; background: ${b.brand}; }
    main { position: absolute; left: 120px; right: 140px; top: 220px; bottom: 200px; display: flex; flex-direction: column; justify-content: center; }
    .title { display: flex; align-items: flex-start; gap: 36px; }
    .num { flex: none; width: 116px; height: 116px; border-radius: 30px; background: ${b.brand}; color: #fff; font-size: 70px;
           font-weight: 800; display: flex; align-items: center; justify-content: center; margin-top: 4px; }
    h1 { font-size: ${heading.length > 48 ? 70 : 84}px; line-height: 1.1; font-weight: 800; padding-top: 10px; }
    ul { list-style: none; margin-top: ${many ? 52 : 70}px; display: grid; gap: ${many ? 26 : 38}px; ${number ? 'margin-left: 152px;' : ''} }
    li { display: flex; gap: 30px; align-items: flex-start; font-size: ${many ? 44 : 52}px; line-height: 1.25; }
    li strong { font-weight: 700; color: ${b.dark}; }
    li .sep { color: ${b.brand}; font-weight: 700; }
    .tick { flex: none; position: relative; width: 48px; height: 48px; margin-top: ${many ? 4 : 8}px; border-radius: 14px; background: ${b.soft}; }
    .tick::after { content: ""; position: absolute; left: 17px; top: 8px; width: 11px; height: 22px; border: solid ${b.brand};
                   border-width: 0 6px 6px 0; transform: rotate(45deg); }
    footer { position: absolute; left: 120px; right: 140px; bottom: 70px; padding-top: 26px; border-top: 3px solid #e3e1db;
             font-size: 30px; line-height: 1.35; color: #565d68; }
    footer b { color: #1d2330; font-weight: 600; }
  </style></head><body>${header(b)}<main>
    <div class="title">${number ? `<span class="num">${number[1]}</span>` : ''}<h1 class="display">${esc(heading)}</h1></div>
    ${items ? `<ul>${items}</ul>` : ''}</main>
    ${sources.length ? `<footer><b>${sources.length > 1 ? w.sources : w.source}${lang === 'fr' ? ' :' : ':'}</b> ${sources.map(esc).join(' · ')}</footer>` : ''}
  </body></html>`;
}

// End screen: the offer on the left, a frame on the right where YouTube's "next video" element goes.
function endHtml(slide, { lang, province }) {
  const b = brands[province];
  const w = words[lang];
  const lines = slide.lines.filter(l => !isAddress(l));
  const [offer, ...more] = lines;
  return `<!doctype html><html lang="${lang}"><head><meta charset="utf-8"><style>${css(b)}
    body { background: linear-gradient(150deg, ${b.brand} 0%, ${b.dark} 100%); color: #fff; }
    main { position: absolute; left: 120px; top: 300px; width: 860px; }
    h1 { font-size: 92px; line-height: 1.05; font-weight: 800; }
    p { margin-top: 30px; font-size: 56px; font-weight: 500; }
    .link { display: inline-block; margin-top: 64px; padding: 22px 40px; border-radius: 999px; background: #fff; color: ${b.dark};
            font-size: 42px; font-weight: 700; }
    .small { position: absolute; left: 120px; bottom: 80px; font-size: 32px; opacity: .9; }
    .frame { position: absolute; right: 120px; top: 360px; width: 720px; height: 405px; border-radius: 28px;
             border: 4px dashed rgba(255,255,255,.45); }
    .frame span { position: absolute; left: 0; top: -66px; font-size: 36px; font-weight: 600; opacity: .9; }
  </style></head><body class="on-brand">${header(b)}<main>
    <h1 class="display">${esc(offer)}</h1>${more.map(l => `<p>${esc(l)}</p>`).join('')}
    <span class="link">${w.link}</span></main>
    <div class="frame"><span>${w.next} →</span></div>
    ${slide.small ? `<div class="small">${esc(slide.small)}</div>` : ''}
  </body></html>`;
}

// 1280 x 720 thumbnail: at most 5 words on two lines, large, on the brand colour, with one app screenshot.
export function thumbnailHtml(text, { lang, province = 'qc', screenshot }) {
  const b = brands[province];
  const [first, second] = splitTwo(text);
  const longest = Math.max(first.length, (second ?? '').length);
  const size = Math.min(120, Math.floor(700 / (longest * 0.5)));
  return `<!doctype html><html lang="${lang}"><head><meta charset="utf-8"><style>${css(b)}
    html, body { width: 1280px; height: 720px; }
    body { background: linear-gradient(150deg, ${b.brand} 0%, ${b.dark} 100%); color: #fff; }
    header { left: 60px; right: auto; top: 48px; } .mark { font-size: 40px; } .badge { width: 50px; height: 50px; }
    .badge::after { left: 18px; top: 8px; width: 12px; height: 24px; }
    h1 { position: absolute; left: 60px; top: 50%; transform: translateY(-40%); width: 720px; font-size: ${size}px; line-height: 1.02; font-weight: 900; }
    h1 span { display: block; white-space: nowrap; } .place { display: none; } h1 span + span { color: #ffe3d6; }
    .shot { position: absolute; left: 790px; top: 190px; width: 700px; border-radius: 18px; overflow: hidden;
            box-shadow: 0 30px 60px rgba(0,0,0,.35); border: 6px solid #fff; transform: rotate(-3deg); }
    .shot img { display: block; width: 100%; }
  </style></head><body class="on-brand">${header(b)}
    <h1 class="display"><span>${esc(first)}</span>${second ? `<span>${esc(second)}</span>` : ''}</h1>
    ${screenshot ? `<div class="shot"><img src="data:image/png;base64,${screenshot.toString('base64')}"></div>` : ''}
  </body></html>`;
}

function splitTwo(text) {
  const colon = text.split(/\s*:\s*/);
  if (colon.length === 2) return colon;
  const parts = text.split(' ');
  if (parts.length < 2) return [text];
  let best = 1, bestDiff = Infinity;
  for (let i = 1; i < parts.length; i++) {
    const diff = Math.abs(parts.slice(0, i).join(' ').length - parts.slice(i).join(' ').length);
    if (diff < bestDiff) { best = i; bestDiff = diff; }
  }
  return [parts.slice(0, best).join(' '), parts.slice(best).join(' ')];
}

export async function renderHtml(browser, html, file, size = { width: 1920, height: 1080 }) {
  const page = await browser.newPage({ viewport: size });
  await page.setContent(html, { waitUntil: 'load' });
  await page.screenshot({ path: file });
  await page.close();
}
