// A small HTML-to-text step for the law watch: no DOM library, enough for the official pages we watch.
// Selectors understood: "tag", "#id", ".class", "tag#id", "tag.class", "[attr=value]" (one simple selector, no
// descendants). A list of selectors is tried in order; the first one found wins.

const ENTITIES = {
  amp: '&', lt: '<', gt: '>', quot: '"', apos: "'", nbsp: ' ', laquo: '«', raquo: '»', rsquo: '’', lsquo: '‘',
  rdquo: '”', ldquo: '“', ndash: '–', mdash: '—', hellip: '…', eacute: 'é', egrave: 'è', ecirc: 'ê', euml: 'ë',
  agrave: 'à', acirc: 'â', ccedil: 'ç', icirc: 'î', iuml: 'ï', ocirc: 'ô', ugrave: 'ù', ucirc: 'û', uuml: 'ü',
  Eacute: 'É', Egrave: 'È', Ecirc: 'Ê', Agrave: 'À', Acirc: 'Â', Ccedil: 'Ç', Ocirc: 'Ô', oelig: 'œ', OElig: 'Œ',
  sect: '§', deg: '°', middot: '·', bull: '•', copy: '©', reg: '®', shy: '', zwnj: '', zwj: '', thinsp: ' ',
  ensp: ' ', emsp: ' ', '#039': "'",
};

export function decodeEntities(s) {
  return s.replace(/&(#x[0-9a-f]+|#\d+|[a-z0-9]+);/gi, (m, e) => {
    if (e[0] === '#') {
      const code = e[1] === 'x' || e[1] === 'X' ? parseInt(e.slice(2), 16) : parseInt(e.slice(1), 10);
      return Number.isFinite(code) && code > 0 ? String.fromCodePoint(code) : m;
    }
    return Object.prototype.hasOwnProperty.call(ENTITIES, e) ? ENTITIES[e] : m;
  });
}

function parseSelector(sel) {
  sel = sel.trim();
  const m = sel.match(/^([a-z][a-z0-9-]*)?(?:#([\w:-]+))?(?:\.([\w-]+))?(?:\[([\w-]+)(?:=["']?([^"'\]]*)["']?)?\])?$/i);
  if (!m) throw new Error(`Unsupported selector: ${sel}`);
  return { tag: m[1]?.toLowerCase(), id: m[2], cls: m[3], attr: m[4], attrValue: m[5] };
}

function attrValue(tagText, name) {
  const m = tagText.match(new RegExp(`\\s${name}\\s*=\\s*(?:"([^"]*)"|'([^']*)'|([^\\s>]+))`, 'i'));
  return m ? (m[1] ?? m[2] ?? m[3]) : undefined;
}

function matchesTag(tagText, tagName, s) {
  if (s.tag && tagName !== s.tag) return false;
  if (s.id && attrValue(tagText, 'id') !== s.id) return false;
  if (s.cls) {
    const c = attrValue(tagText, 'class');
    if (!c || !c.split(/\s+/).includes(s.cls)) return false;
  }
  if (s.attr) {
    const v = attrValue(tagText, s.attr);
    if (v === undefined || (s.attrValue !== undefined && v !== s.attrValue)) return false;
  }
  return true;
}

// Finds every element matching one simple selector; returns { start, end, innerStart, innerEnd } ranges.
export function findElements(html, selector, max = Infinity) {
  const s = parseSelector(selector);
  const out = [];
  const open = /<([a-z][a-z0-9-]*)\b[^>]*>/gi;
  let m;
  while ((m = open.exec(html)) && out.length < max) {
    const tagName = m[1].toLowerCase();
    if (!matchesTag(m[0], tagName, s)) continue;
    const innerStart = m.index + m[0].length;
    // Walk to the matching closing tag, counting nested tags of the same name.
    const re = new RegExp(`<(/?)${tagName}\\b[^>]*>`, 'gi');
    re.lastIndex = innerStart;
    let depth = 1, t, innerEnd = html.length, end = html.length;
    while ((t = re.exec(html))) {
      if (t[0].endsWith('/>')) continue;
      depth += t[1] ? -1 : 1;
      if (depth === 0) { innerEnd = t.index; end = t.index + t[0].length; break; }
    }
    out.push({ start: m.index, end, innerStart, innerEnd });
    open.lastIndex = end; // do not report nested matches inside this one
  }
  return out;
}

export function selectFirst(html, selectors) {
  for (const sel of [].concat(selectors || [])) {
    const [el] = findElements(html, sel, 1);
    if (el) return { selector: sel, html: html.slice(el.innerStart, el.innerEnd) };
  }
  return null;
}

export function removeElements(html, selectors) {
  for (const sel of [].concat(selectors || [])) {
    // Remove from the end so earlier ranges stay valid.
    const els = findElements(html, sel);
    for (let i = els.length - 1; i >= 0; i--) html = html.slice(0, els[i].start) + html.slice(els[i].end);
  }
  return html;
}

export function stripNoise(html) {
  return html
    .replace(/<!--[\s\S]*?-->/g, '')
    .replace(/<(script|style|noscript|svg|template|iframe|object|canvas)\b[\s\S]*?<\/\1\s*>/gi, '');
}

const BLOCK = /<\/?(p|div|section|article|main|aside|header|footer|nav|ul|ol|li|dl|dt|dd|table|thead|tbody|tfoot|tr|td|th|h[1-6]|blockquote|pre|figure|figcaption|details|summary|form|fieldset|legend|address|hr)\b[^>]*>/gi;

export function htmlToText(html) {
  let s = html
    .replace(/<br\s*\/?>/gi, '\n')
    .replace(/<li\b[^>]*>/gi, '\n- ')
    .replace(/<h([1-6])\b[^>]*>/gi, (m, n) => '\n' + '#'.repeat(Number(n)) + ' ')
    .replace(/<t[dh]\b[^>]*>/gi, ' | ')
    .replace(BLOCK, '\n')
    .replace(/<[^>]+>/g, '');
  s = decodeEntities(s);
  return s
    .split('\n')
    .map((l) => l.replace(/[  -​ \t ]+/g, ' ').trim())
    .filter((l) => l && !/^[-#|\s]+$/.test(l))
    .join('\n');
}

// Absolute links (href and text) inside an HTML fragment.
export function links(html, baseUrl) {
  const out = [];
  for (const m of html.matchAll(/<a\b([^>]*)>([\s\S]*?)<\/a>/gi)) {
    const href = attrValue(' ' + m[1], 'href');
    if (!href || href.startsWith('#') || href.startsWith('javascript:') || href.startsWith('mailto:')) continue;
    let abs;
    try { abs = new URL(decodeEntities(href), baseUrl).toString(); } catch { continue; }
    const text = htmlToText(m[2]).replace(/\n/g, ' ').trim();
    out.push({ href: abs, text });
  }
  return out;
}
