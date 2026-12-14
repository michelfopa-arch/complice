// Line diff for the law watch report: common prefix and suffix are trimmed, the middle is compared with an LCS
// table when it is small enough, otherwise as sets of lines. Output is a unified-style excerpt.

function lcsOps(a, b) {
  const n = a.length, m = b.length;
  const w = m + 1;
  const t = new Uint32Array((n + 1) * w);
  for (let i = n - 1; i >= 0; i--)
    for (let j = m - 1; j >= 0; j--)
      t[i * w + j] = a[i] === b[j] ? t[(i + 1) * w + j + 1] + 1 : Math.max(t[(i + 1) * w + j], t[i * w + j + 1]);
  const ops = [];
  let i = 0, j = 0;
  while (i < n && j < m) {
    if (a[i] === b[j]) { ops.push([' ', a[i]]); i++; j++; }
    else if (t[(i + 1) * w + j] >= t[i * w + j + 1]) ops.push(['-', a[i++]]);
    else ops.push(['+', b[j++]]);
  }
  while (i < n) ops.push(['-', a[i++]]);
  while (j < m) ops.push(['+', b[j++]]);
  return ops;
}

function setOps(a, b) {
  const inB = new Set(b), inA = new Set(a);
  return [...a.filter((l) => !inB.has(l)).map((l) => ['-', l]), ...b.filter((l) => !inA.has(l)).map((l) => ['+', l])];
}

// Returns { added, removed, excerpt } where excerpt is at most maxLines lines.
export function diffLines(oldText, newText, { context = 2, maxLines = 40, maxLineLength = 300 } = {}) {
  const a = oldText.split('\n'), b = newText.split('\n');
  let p = 0;
  while (p < a.length && p < b.length && a[p] === b[p]) p++;
  let s = 0;
  while (s < a.length - p && s < b.length - p && a[a.length - 1 - s] === b[b.length - 1 - s]) s++;
  const midA = a.slice(p, a.length - s), midB = b.slice(p, b.length - s);
  const ops = midA.length * midB.length <= 6_000_000 ? lcsOps(midA, midB) : setOps(midA, midB);
  const all = [
    ...a.slice(Math.max(0, p - context), p).map((l) => [' ', l]),
    ...ops,
    ...a.slice(a.length - s, a.length - s + context).map((l) => [' ', l]),
  ];
  const added = ops.filter((o) => o[0] === '+').length;
  const removed = ops.filter((o) => o[0] === '-').length;
  // Keep changed lines with `context` lines around them; mark skipped runs with "…".
  const keep = new Array(all.length).fill(false);
  all.forEach((o, i) => {
    if (o[0] !== ' ') for (let k = Math.max(0, i - context); k <= Math.min(all.length - 1, i + context); k++) keep[k] = true;
  });
  const lines = [];
  let skipped = false;
  for (let i = 0; i < all.length; i++) {
    if (!keep[i]) { skipped = true; continue; }
    if (skipped && lines.length) lines.push('  …');
    skipped = false;
    const [op, l] = all[i];
    lines.push(op + ' ' + (l.length > maxLineLength ? l.slice(0, maxLineLength) + ' …' : l));
  }
  let excerpt = lines;
  if (lines.length > maxLines) {
    excerpt = lines.slice(0, maxLines);
    excerpt.push(`  … ${lines.length - maxLines} more diff lines (see the snapshot diff in the pull request)`);
  }
  return { added, removed, excerpt: excerpt.join('\n') };
}
