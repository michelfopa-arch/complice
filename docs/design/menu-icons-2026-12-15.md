# Do our menus need icons? (2026-12-15)

Question from the owner (a suggestion, not a decision). Advice only: no app code was changed. Sally (UX) gives the
view, Clio (creative director) challenges it, and the Director decides.

Evidence: the app run on its own port with its own database (Complice_Dev6, a throwaway Québec business in FR and EN,
deleted afterwards), Microsoft Edge through Playwright, Windows fonts. Screenshots in
[menu-icons-2026-12-15/](menu-icons-2026-12-15/). Markup: `src/Complice.Web/Pages/Shared/_Layout.cshtml`,
`wwwroot/css/site.css` (section 4 and the `.bi` rules), `Icons/IconTagHelper.cs`.

## What is there today

The menus already have icons (Bootstrap Icons, self-hosted sprite, added with the visual refresh #34). Each place
shows them differently:

| Place | Today | Screenshot |
|---|---|---|
| App menu, 1400 px and wider | One row, **text only**: the icons are hidden by CSS since QA-009 because the French row did not fit | `app-qc-fr-1440.webp`, `app-qc-en-1440.webp` |
| App menu, below 1400 px (so also a 1280 px laptop) | Folded behind a "Menu" button; opened, a full-width list with **icon plus label** | `app-qc-fr-1280-open.webp`, `app-qc-fr-390-open.webp` |
| Public site menu, 768 px and wider | One row of 5 links plus the language chip, **icon plus label** | `public-qc-fr-1440.webp`, `public-on-en-1440.webp` |
| Public site menu, phone | Folded, **icon plus label** | `public-qc-fr-390-open.webp` |
| Signing page (employee) | No menu: the word mark and the language link (translate icon plus "English") | markup only |
| Dashboard | **Icon plus label** on every card and row (KPI cards, binder, complaint kit, alerts), the same icon as the menu for the same thing (pen = signatures, mortarboard = training, pin = posters, folder = binder) | `dashboard-qc-fr-1440.webp` |
| Buttons | Icon plus label where used (`Ouvrir le PDF`, `Aide`); no icon-only control in the menus | |

Accessibility is already right: `<icon>` renders `aria-hidden="true" focusable="false"` unless a `label` is given,
so screen readers read the link text once and never an icon name. 32 different icons are used across the pages.

Measured (Edge, Windows fonts, 1440 × 900, Québec site, signed in as the owner):

| Menu at 1440 px | Links width | Header height | Rows |
|---|---|---|---|
| French, text only (today) | 957 px | 64 px | 1 |
| French, icons shown | 1,185 px | **104 px** | **2** (Aide and English drop below, see `app-qc-fr-1440-icons-test.png`) |
| English, text only (today) | 778 px | 64 px | 1 |
| English, icons shown | 1,013 px | 64 px | 1 |

Icons add about 230 px to the row (12 links × about 19 px). An accountant's account adds the "Clients" link, so even
less room. Link heights in the folded menu: 39 to 42 px.

Other things seen while looking (not about icons, but on the same screens):

1. At 1280 px, a common laptop width, the owner gets no menu row at all, only "Menu". The row opens at 1400 px.
2. In the folded menu "Se déconnecter" / "Sign out" starts about 12 px to the right of the other items (the form
   button keeps the row's side padding), and in the highlighted current item and the language chip the icon touches
   the left edge.
3. Calendar uses `calendar3` in the menu and `calendar-event` on the dashboard: the one mismatch in the shared icons.

## Step 1: Sally, UX designer

**Short answer: keep icons where we list things down the page (phone menu, folded menu, dashboard), never icons
alone, and no icons on a horizontal desktop row.** The labels do the work; icons only help when they cost nothing.

### The evidence

- **Recognition vs recall.** Our menu items are business concepts: Politiques, Personnel, Abonnement, Équipe, Cahier
  de preuves. None has a universal icon. A pen does not say "signatures", a person with a gear does not say "Équipe",
  a credit card might be "Abonnement" or "payments". Without the word, the owner must *recall* what each pictogram
  means, the opposite of what an icon is for. With the word, the word is what they recognize. So on these items an
  icon can only be a second cue, never the first.
- **Research.** Nielsen Norman Group's icon usability guidance (Harley, "Icon Usability", 2014; from memory, not
  re-read today) is plain: very few icons are universally understood (home, print, search, close), and "icons need a
  text label" beside them; icon-only navigation tested worse than labelled. Their later work on hidden navigation
  (Pernice and Budiu, 2016; from memory) found that hiding a desktop menu behind a button lowers how often people
  find and use it. Icon plus label does help one thing: scanning a *vertical* list, where the eye runs down a column of
  shapes. That is exactly our phone menu and dashboard.
- **French is longer.** Measured above: with icons, the French app row wraps to two rows at 1440 px (64 to 104 px of
  header, on every page, sticky). That is the QA-009 bug coming back. English would fit, but one language must not
  look different from the other.
- **Touch targets.** On the phone the whole row is the target (full width, 39 to 42 px tall). Icons do not change
  that. It meets WCAG 2.2 SC 2.5.8 (24 px minimum) but is a little under the 44 px of SC 2.5.5 and Apple's guideline;
  2 to 4 px more padding would fix it. Icons in the folded list cost no width, because the list has the whole screen.
- **Accessibility.** Already correct (decorative, `aria-hidden`). Never use icon-only links in the menu: they would
  need a translated `label` each, and a sighted owner still would not know what they mean.
- **Visual noise.** A row of 12 words plus 12 pictograms is 24 things to parse in a strip 60 px tall. In a vertical
  list each row has one icon and one word, and the icons line up in a column: calm, not noisy.
- **Brand kit.** `docs/design/visual-refresh.md`: "warm, calm, trustworthy", quiet outline icons in the text colour,
  the dashboard gives row icons "a soft brand tile". Icons are already part of the look; the question is only where.
  There is no real logo or brand kit yet (listed as later work).

### Recommendation per place

| Place | Recommendation | Why |
|---|---|---|
| Desktop top menu (app, 1400 px and wider) | **None** (keep text only) | French wraps to 2 rows with icons; the labels carry the meaning; 12 icons in a row is noise |
| Phone folded menu (and the folded menu below 1400 px) | **Icon plus label** (keep) | A vertical list: icons help scanning, cost no width, and repeat the dashboard's icons. Fix the Sign out offset and the icon touching the pill edge; raise rows to 44 px |
| Dashboard cards | **Icon plus label** (keep) | Cards are scanned, not read; same icon per concept as the menu (align Calendar) |
| Public site menu, desktop | **None** (text only, from 768 px) | Same rule as the app row, so the menu does not change style when the owner signs in. Five words read faster than five words with five generic pictograms (a journal, tools, a book, a newspaper) |
| Public site menu, phone | **Icon plus label** (keep) | Same as the app's folded menu |
| Signing page header | **No change** (no menu; the translate icon next to "English" stays) | The employee needs nothing else |
| Icon only | **Nowhere** in navigation | Recall, not recognition; fails non-technical owners |

The bigger UX finding is not icons: **a 1280 px laptop gets a folded menu.** A busy owner on a common laptop sees a
"Menu" button and must open it every time. Fixing that (fewer top-level items, for example "Mon compte",
"Abonnement", "Équipe" and "Se déconnecter" under one account menu, so the row fits from 1200 px) does more for
"find things fast" than any icon. That is a separate item for the Director.

## Step 2: Clio, creative director (brand and selling)

I agree with Sally on most of it, and disagree on one place. Point by point:

1. **Icon only nowhere: agree.** For a 6-person bakery owner, a row of pictograms is exactly what "enterprise
   software" looks like. Words are our voice.
2. **Phone menu and dashboard with icon plus label: agree, strongly.** These are the screens that sell. The YouTube
   explainers and thumbnails show the phone (owners "watch on their phones", videos README), and the dashboard cards
   with the soft brand tiles are the most "friendly app" screen we have. Keep them, and make the icons match exactly
   (Calendar) because the camera will show both.
3. **Desktop app row text only: agree, reluctantly.** A row of 12 grey words *does* read as a dense, office-like
   list, and icons would soften it. But a header that wraps to two rows in French looks broken, and a broken header in
   a Québec video is worse than a plain one. I accept text only. My real objection is to the number of items, not the
   icons: 12 links is what makes it look like enterprise software. Sally's grouping idea is the one I want.
4. **Videos: the question is mostly moot, and that is a finding.** Our video recorder films at 1280 × 720
   (`tools/video/make.mjs`), so every app scene in videos 01 to 03 shows the folded "Menu" button, never the row. That
   is clean on camera. But the moment a scene opens the menu, a full-width list of 12 rows covers the page: it looks
   unfinished. So either we film at 1440, or the 1280 fix Sally names happens. Either way, icons do not change what
   viewers see today.
5. **Public site desktop text only: disagree.** This is the first screen a stranger sees, on the home page and in
   the opening of every video. Five links with icons look like a *tool you use*, not a brochure; it is part of why the
   site reads "simple and friendly" rather than "law firm". It fits on one row in French (736 px, measured), so
   Sally's width argument does not apply here. The consistency argument is weak: visitors and signed-in owners are
   different moments; the public row has 5 items, the app row 12. Keep icon plus label on the public desktop menu.
   I would accept one change: make "Se connecter" / "Sign in" a small outlined button, so the one action that matters
   stands out more than any icon could.
6. **Warm voice: partly agree with Sally.** Bootstrap's outline icons are neutral, not warm; warmth comes from the
   words ("Personnel", "Cahier de preuves", "Aide") and the province colour. Icons help only as rhythm. So no new
   custom icon set before a real brand kit exists.
7. **Competitors (from memory, not checked today, to verify by Mary before any public claim):** Gusto, Wave and
   QuickBooks Online use a left sidebar with icon plus label; Agendrix (Québec scheduling) and Employment Hero likewise
   use a sidebar with icons; BambooHR used a top bar of text tabs. The "small business and friendly" end of the market
   is mostly icon plus label in a *vertical* list, which supports Sally: icons belong where things are stacked. None
   of them shows 12 text links in one horizontal bar, which again points at grouping, not at icons.

## Step 3: for the Director

- **Agree:** no icon-only navigation anywhere; keep icon plus label in the phone/folded menu and on the dashboard;
  keep the app's desktop row text only (with icons the French row wraps to 2 rows at 1440 px, measured).
- **Disagree:** public site desktop menu. Sally: text only, same rule as the app row (S, one CSS rule). Clio: keep
  icon plus label, it fits in French and looks friendly on the first screen, and make "Sign in" a button (S).
- **Option A, do nothing about icons:** cost 0; today already matches the agreed points.
- **Option B, polish only:** fix the Sign out offset and the icon touching the pill edge in the folded menu, 44 px
  rows on the phone, align the Calendar icon (S, about an hour with a browser path check).
- **Option C, the real gain both named:** group Account, Plan, Team and Sign out under one account menu so the app row
  fits from about 1200 px and a 1280 laptop (and the 1280 × 720 videos) show a menu row (M: markup, CSS, browser
  paths, user guide screenshots, video re-check).
- Owner's question answered: the menus already have icons where they help; adding them to the desktop row would hurt.
