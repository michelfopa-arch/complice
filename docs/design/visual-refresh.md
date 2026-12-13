# Visual refresh (Sally, 2026-12-13)

The owner found the interface old. Marketing videos will film these screens, so the look comes first. This is a
re-skin only: no page changes what it does, its text, its URL or its form field names. Everything lives in
`src/Complice.Web/wwwroot/css/site.css` (tokens at the top) plus one class (`hero`) on the home page.

## What made it look dated

1. **Stock Bootstrap 5, untouched.** Pure white page, 1px `#dee2e6` boxes everywhere, 6px corners, no depth. Every
   section looked like a form from 2015.
2. **Two blues fighting the brand.** Links were Bootstrap blue `#0a58ca` and the focus ring `#1b6ec2`, next to the
   Ontario teal and the Québec terracotta: the province accent from #34 read as an accident, not a brand.
3. **Flat header.** A white bar with a bold word, nav links in default grey, no "you are here" state, the language
   switch indistinguishable from page links.
4. **Home page with nothing on it.** A centred `display-5` heading in weight 300-ish rendering, a lead and a button on
   a white void.
5. **Saturated alert blocks.** The dashboard stacks four or five Bootstrap alerts (yellow, red) with full borders: it
   shouted. Status badges were solid green/red/yellow blocks.
6. **Weak hierarchy.** Page titles (`h1.h3`) at 1.75rem weight 500, section titles (`h2.h5`) barely bigger than body,
   KPI numbers in proportional digits that jump.
7. **Faint form fields.** Input borders `#dee2e6` (1.3:1 on white, below WCAG 1.4.11's 3:1).
8. **Footer** as grey small print stuck under the content with a 60px margin left over from the template's
   absolute footer.

## Direction

Warm, calm, trustworthy small-business tool: off-white page, white cards with soft shadows, one accent colour per
province, generous radius, clear type hierarchy. Close in spirit to current tools such as Gusto, Wave or Notion's
settings pages, without copying any.

### Type

- **System font stack**, no download and nothing sent to a font service (privacy, CSP, speed):
  `"Segoe UI Variable Text", system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", "Noto Sans", …`.
  Headings use the `Display` optical size of Segoe UI Variable where it exists. A self-hosted open font (Inter) was
  considered and dropped: the system fonts are already modern on Windows 11, macOS and Android, and cost 0 KB.
- Scale (`--fs-*`): 13 / 14 / **16 body** / 18 section / 22 / 24-30 page title (fluid) / 34-52 home (fluid).
- Headings weight 700 (home 800), slight negative letter-spacing; body line-height 1.6; tabular numbers on KPIs,
  tables and progress.

### Spacing, radius, depth

- Spacing on a 4px grid: `--space-1` 4px … `--space-8` 64px.
- Radius: `--radius-sm` 8px (buttons, inputs), `--radius` 10px, `--radius-lg` 14px (cards, alerts, lists),
  `--radius-xl` 20px (home hero). Bootstrap's `--bs-border-radius*` point at them.
- Shadows: `--shadow-sm` (cards, inputs, secondary buttons), `--shadow` (hero, onboarding card), `--shadow-lg`
  (skip link).

### Colour tokens (all checked, WCAG AA)

| Token | Value | Checked against |
|---|---|---|
| `--ink` | `#1d2330` | white 15.7:1 |
| `--ink-2` | `#3f4651` | white 9.5:1, page 8.8:1 |
| `--muted` (`.text-muted`, `.form-text`) | `#565d68` | white 6.6, page 6.2, every tint and alert ≥ 5.8 |
| `--page` | `#f7f6f3` | page background |
| `--border` / `--border-strong` | `#e3e1db` / `#cfccc4` | decorative only |
| `--border-input` | `#868c95` | white 3.4:1 (1.4.11) |
| Ontario `--brand` | `#0f6e6a` (teal) | white 6.07, page 5.62, soft tint 5.35, alerts ≥ 5.39 |
| Québec `--brand` | `#a4461f` (terracotta) | white 6.04, page 5.59, soft tint 5.32, alerts ≥ 5.37 |
| `--brand-dark` | `#0b5653` / `#843513` | hover, white text 8.5 / 8.4 |
| Alerts (info, success, warning, danger, neutral) | text on own tint | 10.4, 8.9, 9.3, 9.2, 11.9 |
| Status badges | text on own tint | ≥ 8.0 |

The province switch is unchanged: `<html data-province="qc">` swaps `--brand`, `--brand-dark`, `--brand-soft`,
`--brand-panel` and the new `--brand-rgb` / `--brand-dark-rgb` (used for links and the focus ring). Links, the focus
ring, the current nav item, primary buttons, progress bars, checked radios and the logo mark all follow it. Neither
colour is a government colour (LookTests still checks it).

### Components

- **Header**: sticky, translucent white with blur, hairline border; CSS-only logo mark (rounded square in the brand
  colour with a check, nothing for screen readers); nav links as 8px pills, hover grey, current page
  (`aria-current="page"`) in the brand tint; the language switch as an outlined chip; the collapsed menu scrolls when
  taller than the screen. `scroll-padding-top` keeps anchors and focus below the header (2.4.11).
- **Buttons**: weight 600, 8px radius. Primary = `.bg-brand` (and `.btn-primary`, `.btn-outline-primary` mapped to the
  brand). Secondary (`.btn-outline-secondary`, `.btn-outline-dark`) = white with a quiet border, so they look the same
  on cards and inside alerts.
- **Inputs**: white, 8px radius, 3.4:1 border, brand border and ring on focus; radios and checkboxes checked in the
  brand colour.
- **Cards**: `.card`, `.list-group`, and every `.border.rounded` box or `fieldset.border` in `main` become white cards
  with a soft shadow (through `:where()`, so `.bg-brand-soft` and `.bg-panel` still win). Quiz legends sit inside the
  card instead of cutting its border. Row icons on the dashboard get a soft brand tile.
- **Tables**: transparent background, small uppercase muted headings, lighter row lines, tabular numbers.
- **Alerts**: soft tint, thin border, 4px left accent in the status colour, dark text; links inside take the text
  colour, underlined.
- **Badges**: pills with soft tints and dark text instead of solid blocks.
- **Home**: `.hero` panel, brand-tint gradient with a faint dot grid (CSS gradients only, no image), large tight
  heading, primary and white secondary button; buttons full width on phones.
- **Footer**: white band with a top border, pushed to the bottom by a flex body (no more 60px margin hack).

### Accessibility and motion

- Focus: 3px brand outline on links and nav, `0 0 0 2px #fff, 0 0 0 4px brand` ring on buttons and fields.
- Contrast: every pair above; axe-core (WCAG 2.2 AA) on 25 representative pages in both provinces, desktop and 390px
  phone, found no violations and no horizontal overflow.
- `prefers-reduced-motion: reduce` turns off every transition and animation (only 150ms colour transitions exist).
- Print: unchanged rules plus white background, no shadows, hero flattened.

## Not done (later)

- Dark mode (Bootstrap is used in light mode only).
- A real logo and brand kit: the CSS mark is a placeholder that films well.
- Page-by-page layout work (e.g. a dashboard grid with a sidebar) would change markup; out of scope here.
