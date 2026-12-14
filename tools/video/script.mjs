// Reads a video script from docs/marketing/videos (<video-id>.<lang>.md): its title, thumbnail text and the scene
// table (| # | Sec | On screen | Narration |). Each scene's "On screen" cell says what kind of visual it is:
//   DIAPO / SLIDE: « Title / line / line » / pied | footer: « source » / petit | small: « small print »
//   APP: path → actions          (a recipe in recipes/<video-id>.mjs films it)
//   TÉLÉPHONE / PHONE: ...       (a recipe films it in a phone-sized window)
import fs from 'node:fs';
import path from 'node:path';

export function readScript(file) {
  const text = fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n');
  const name = path.basename(file, '.md');
  const match = name.match(/^(.+)\.(fr|en)$/);
  if (!match) throw new Error(`${file}: the file name must end with .fr.md or .en.md`);
  const [, id, lang] = match;

  const field = labels => {
    for (const label of labels) {
      const m = text.match(new RegExp(`\\*\\*${label}\\s*:\\*\\*\\s*(.+)`));
      if (m) return m[1].trim();
    }
    return null;
  };

  const scenes = [];
  for (const line of text.split('\n')) {
    const m = line.match(/^\|\s*(\d+)\s*\|\s*(\d+)\s*\|(.*)\|\s*$/);
    if (!m) continue;
    const cells = m[3].split('|').map(c => c.trim());
    const narration = cells.pop();
    const screen = cells.join(' | ');
    scenes.push({ number: Number(m[1]), estimate: Number(m[2]), screen, narration, ...describe(screen) });
  }
  if (!scenes.length) throw new Error(`${file}: no scene table found`);

  return {
    id, lang, file,
    title: field(['Titre YouTube', 'YouTube title']),
    thumbnail: field(['Texte de la miniature', 'Thumbnail text']),
    scenes,
  };
}

// Kind of visual and, for a slide, its text.
function describe(screen) {
  const head = screen.match(/^([^:«"]+?)\s*:/)?.[1] ?? '';
  const word = head.replace(/\(.*\)/, '').trim().toUpperCase();
  if (/^(DIAPO|SLIDE)/.test(word)) {
    const end = /écran de fin|end screen/i.test(head);
    const quotes = [...screen.matchAll(/(?:(pied|footer|petit|small)\s*:\s*)?(?:«\s*([^»]*?)\s*»|"([^"]*)")/gi)];
    const slide = { lines: [], footer: null, small: null, end };
    for (const q of quotes) {
      const label = (q[1] ?? '').toLowerCase();
      const value = (q[2] ?? q[3] ?? '').trim();
      if (label === 'pied' || label === 'footer') slide.footer = value;
      else if (label === 'petit' || label === 'small') slide.small = value;
      else if (!slide.lines.length) slide.lines = value.split(/\s+\/\s+/).map(s => s.trim()).filter(Boolean);
    }
    return { kind: 'slide', slide };
  }
  if (/^(TÉLÉPHONE|TELEPHONE|PHONE)/.test(word)) return { kind: 'phone' };
  if (/^APP/.test(word)) return { kind: 'app' };
  throw new Error(`Unknown scene kind: ${screen.slice(0, 40)}`);
}

// Splits narration into sentences (one subtitle cue and one speech request each).
// A very short sentence ("Un.", "Two.") goes with the next one, so the voice does not say it alone.
export function sentences(narration) {
  const parts = narration.match(/[^.!?]+[.!?]+(?=\s|$)|[^.!?]+$/g).map(s => s.trim()).filter(Boolean);
  const out = [];
  for (let i = 0; i < parts.length; i++) {
    if (parts[i].length < 12 && i + 1 < parts.length) { parts[i + 1] = `${parts[i]} ${parts[i + 1]}`; continue; }
    out.push(parts[i]);
  }
  return out;
}

// Text to show on screen: initials spelled for the voice ("C N E S S T") are written as one word again.
export function displayText(text) {
  return text.replace(/\b([A-Z](?: [A-Z])+)\b/g, m => m.replace(/ /g, ''));
}
