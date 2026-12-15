# Should the site title have an icon? (2026-12-15)

Question from the owner (a suggestion, not a decision), clarified through the Director: "title" means what shows on
the **browser tab**, so the main subject is the tab icon (favicon) and the tab title text. Other places get a few
lines. Advice only: no app code was changed. Sally (UX) gives the view, Clio (creative director) challenges it, the
Director decides.

Evidence: the app run on its own port (5266) with its own database (Complice_Dev6, a throwaway Québec business
"Café Beaubien" with a made-up logo, deleted afterwards), Microsoft Edge through Playwright, Windows fonts. Screenshots
in [site-title-icon-2026-12-15/](site-title-icon-2026-12-15/). Markup: `Pages/Shared/_Layout.cshtml`,
`Pages/Shared/_SeoHead.cshtml`, `wwwroot/css/site.css` (`.navbar-brand`), `Core/Seo/SeoRules.cs` (`PageTitle`),
`tools/video/slides.mjs`.

## What is there today

**The tab.** `wwwroot/favicon.ico` is the untouched file from the ASP.NET project template (5,430 bytes, first commit).
No page links any icon: measured on every page checked, there is no `rel="icon"`, `apple-touch-icon`, manifest,
`theme-color` or `og:image`; `/apple-touch-icon.png`, `/manifest.webmanifest`, `/icon.svg` all answer 404. So every
tab shows the template's grey document icon (`favicon-today.webp`), and a phone's "Add to home screen" shows a letter
or a page snapshot.

**The mark already exists.** The header shows a CSS-only logo mark next to the word "Complice": a 28 px rounded square
in the province colour (Québec terracotta `#a4461f`, Ontario teal `#0f6e6a`, gradient to the dark shade) with a white
check (`site.css` `.navbar-brand::before/::after`). It is not green: it follows the province. The same mark, drawn
the same way, heads every video slide and thumbnail (`slides.mjs`). `docs/design/visual-refresh.md` calls it "a
placeholder that films well"; there is no logo file anywhere.

**Tab titles** (measured, `document.title`, both provinces and languages):

| Page | FR | EN |
|---|---|---|
| Home | Complice Québec : règles du travail pour petites entreprises | Complice Québec: workplace rules for small businesses |
| Guides, tools, pricing | Guides pour les employeurs du Québec · Complice | Québec employer guides · Complice |
| Sign in | **Connexion à Complice · Complice** | **Sign in to Complice · Complice** |
| App (dashboard, staff, policies, signatures, training, plan) | Tableau de bord · Complice, Personnel · Complice, … | Dashboard · Complice, Employees · Complice, … |
| Signing page (employee) | Lire et signer · Complice | Read and sign · Complice |

The rule (`SeoRules.PageTitle`): "Page · Complice", or the page title alone when that would pass about 65 characters.

**Other places, in short.** The header mark shows on the public site, the app and the signing page (the signing page
uses a `<span class="navbar-brand">`, so it gets the same mark, not plain text: `sign-qc-fr-390.webp`). Emails have
no brand header: the employee's signing email names the business in the subject and first line and ends "Sent by
Complice for {business}". PDFs (binder, receipt, certificate, poster pack) carry the business name and the document
title in the page header, the business's logo on the binder cover, and "Complice" only in the file's Creator field.
The YouTube channel (@Complice-ca) has no avatar from us yet.

## Step 1: Sally, UX designer

**Short answer: yes, the tab needs an icon, and it should be the mark we already show in the header, in the province
colour, as a small file set. Keep the tab text as "Page · Complice". Do not put anything new next to the name in the
header.**

### The evidence

- **The tab is how people find us again.** A busy owner has many tabs open; with the template icon our tab looks like
  any blank page (`favicon-tabs-16px.webp`, right column). The icon is the only part of a narrow tab that stays
  visible when the title is cut to a few letters, and it is what shows in bookmarks, history and the phone's home
  screen. Today all of these say nothing about us.
- **Use the existing mark, not a new one.** The rounded square with a check is already on every page header, every
  video slide and every thumbnail. Making the tab icon the same shape means the user sees the same thing in the tab,
  in the header and in the video: one link, no learning. A check also says "done, in order", our promise.
- **At 16 px it holds (rendered, Edge, `favicon-tabs-16px.webp`).** The filled square with a white check reads on a
  light tab strip and on a dark one, in both colours. The gradient is invisible at 16 px, so the small sizes should be
  flat colour with the check drawn a little thicker (about 2 px at 16 px). A neutral dark ink version, tested too,
  almost disappears on a dark tab strip: rejected.
- **Per province: yes, follow the header.** Each province is its own domain and the header mark already changes
  colour with it; a teal tab on the Québec site would be the only teal thing there. The layout already knows the
  province (`data-province`), so choosing the icon is one attribute. An owner rarely has both sites open; if they
  do, the colour tells the two apart.
- **Phones.** iOS uses `apple-touch-icon` (180 × 180, no transparency, iOS rounds the corners itself) for "Add to
  Home Screen"; without it, a letter or a snapshot (`home-screen-60px.webp`). Android Chrome reads a web manifest's
  192 and 512 px icons, and otherwise falls back to the touch icon (from memory, not re-checked today).
- **File set I recommend now** (per province, under `wwwroot/icons/qc/` and `wwwroot/icons/on/`):
  1. `icon.svg`: the mark, flat, for current browsers (scales to any size and any screen density);
  2. `favicon.ico` with 16 and 32 px inside, for older browsers and for tools that ask for `/favicon.ico` without
     reading the page (the root `/favicon.ico` must answer with the province's file for that host, a few lines in
     the request pipeline, or one shared file if the Director prefers);
  3. `apple-touch-icon.png`, 180 px, full-bleed square;
  4. three `<link>` tags in `_Layout.cshtml` chosen by province, plus `<meta name="theme-color">` in the province
     colour (Android colours the browser bar; one line).
  **No manifest yet**: it only adds the Android home-screen name and the 192/512 icons; we are not an installable app
  and nobody has asked. Add it (two files of JSON and two PNGs per province) when the pilots show owners saving the
  app to their phone.
- **Tab title order: keep "Page · Complice".** Tabs cut from the right, so the page name must come first: with five
  tabs open the owner sees "Tableau de b…" and "Personnel ·…", which tells them apart; "Complice · …" would make every
  tab read "Complice ·…". The icon now carries the brand, so it no longer needs to be first in the text. The home page
  starting with "Complice Québec" is right (that page *is* the brand). French spacing before the colon is correct.
  One fix: the sign-in page says the name twice ("Connexion à Complice · Complice"); make its title "Connexion" /
  "Sign in" so it reads "Connexion · Complice".
- **The employee on a phone: is this real or phishing?** What actually protects the employee is the address bar (our
  domain), their own name and the business name in the first lines, and the business's own logo on the document
  (`sign-qc-fr-390.webp`). A logo, ours or theirs, proves nothing on its own: anyone can copy an image. What helps is
  *consistency*: the email says "Sent by Complice for Café Beaubien", the page header says Complice with the same mark
  as the tab, and the document carries the business's logo. A favicon adds one more matching piece in the tab. Putting
  the business logo *next to* "Complice" in the header would hurt: two brands side by side blur who is asking, and a
  co-branded header is exactly what phishing kits imitate. Keep our mark in the header and their logo on the document.

### Recommendation per place

| Place | Recommendation | Why |
|---|---|---|
| Browser tab (favicon) | **Add it**: the header's check-square mark, flat, in the province colour; SVG + ICO + 180 px touch icon; `theme-color` | Today a template icon; the mark already exists; readable at 16 px light and dark |
| Phone home screen | **180 px touch icon now**, manifest (192/512) later when pilots show the need | Covers iOS; no installable app yet |
| Tab title text | **Keep "Page · Complice"**; fix the sign-in title that repeats the name | Tabs cut from the right |
| Header (public, app, signing page) | **No change**: the mark is already there | The tab will now match it |
| Signing page | **No change**; never the business logo beside "Complice" | Their logo belongs on the document; consistency, not more logos, builds trust |
| Emails | **No image logo** (many mail apps block images until the reader allows them, from memory); the text "Complice" is already in the footer | Low value, a broken-image box looks worse |
| PDFs | **No change**: they are the business's documents for an inspector | Business name and logo come first |
| YouTube | Clio's call (below) | |

Seen while testing, not about icons (for QA, not verified beyond one run): the employee's signing page opened scrolled
down to the quiz at 1440 px (scrollY 2,896, no `#` in the address), so the greeting, the business name and the logo
were above the fold. If real, that hurts the "is this real?" check more than any icon could.

## Step 2: Clio, creative director (brand, recognition, selling)

I agree with Sally on the tab icon and the title order, and disagree on two places. Point by point:

1. **A tab icon now: agree, strongly.** The template icon is the one thing on our site that says "unfinished". Every
   video ends on the site address; a viewer who opens it should see our mark in the tab, the same one they just saw on
   the thumbnail. This is the cheapest brand repetition we will ever buy.
2. **Use the check-square mark: agree.** It is already in every thumbnail and slide, so recognition starts at zero cost.
   I would not commission a new logo for this; when a real brand kit comes, the icon set is a five-minute swap.
3. **Per province: disagree.** Recognition comes from repetition of one thing. The YouTube avatar, a Google result's
   small icon, a bookmark, a support email signature, a partner's link list: these are one brand, not two. My
   proposal: **one Complice icon in Québec terracotta everywhere** (Québec is the first market, the channel is Québec
   first), or, if Ontario must not wear the Québec colour, keep per-province icons on the two sites but pick one
   colour for everything outside them (channel avatar, social, partner page). Sally's "a teal tab on the Québec site"
   point is fair; the reverse (terracotta on Ontario) is less of a problem while Ontario has no videos.
4. **Title order: agree.** "Page · Complice" is right for tabs. On search results the brand at the end is normal too.
   The sign-in title fix is good.
5. **Signing page, no business logo next to ours: agree.** Their logo on the document is the right place; it sells
   *their* seriousness, and ours sits quietly above.
6. **PDFs: disagree in part.** The binder and the receipt are the only things of ours that leave the screen and land in
   front of an inspector, an accountant or another employer. A small line in the footer, "Préparé avec Complice ·
   [site address]" / "Prepared with Complice", is how accounting and HR tools are discovered (from memory: Wave
   invoices and many e-signature receipts carry such a line; not checked today, Mary to confirm before we rely on it).
   It is free word of mouth. Text only, muted, after the disclaimer, never above the business's name. It does not
   need the icon.
7. **Emails: agree, no image.** The footer line already names Complice. A coloured text wordmark at the top is enough
   if anything; not now.
8. **YouTube: the mark as the channel avatar, now.** YouTube asks for a square image (at least 98 × 98, upload 800 ×
   800, shown as a circle, from memory). The check-square sits well inside a circle if the square is drawn smaller
   with padding. The owner uploads it with the banner; we make the PNG. Thumbnails already carry the mark: keep.
9. **Search results (from memory, for the SEO specialist to verify):** Google shows a site's favicon next to mobile
   results and wants it square, a multiple of 48 px. The site is noindex until launch, so there is time; the 180 px
   touch icon or an SVG covers it.

## Step 3: for the Director

- **Agree:** add a tab icon now, made from the existing check-square header mark, flat at small sizes (readable at 16 px
  on light and dark tabs, rendered); keep "Page · Complice" (tabs cut from the right) and fix "Connexion à Complice ·
  Complice"; no business logo beside "Complice" on the signing page; no image logo in emails; no manifest yet.
- **Disagree 1, colour:** Sally: per province, matching each site's header (S). Clio: one Complice colour outside the
  sites (channel avatar, social), ideally one icon everywhere (S, same work).
- **Disagree 2, PDFs:** Sally: no change. Clio: a muted text line "Prepared with Complice" in the binder and receipt
  footer (S; legal checker to read it, it must not suggest we approved the content).
- **Option A, tab icon set:** SVG + ICO (16/32) + 180 px touch icon + `theme-color`, per province or one, link tags in
  the layout, `/favicon.ico` answered per host, a test that each page links them (S, about 2 hours).
- **Option B, add the manifest (192/512) now:** S, but no user need seen yet.
- **Option C, YouTube avatar PNG from the same mark:** S for us, then one upload by the owner.
- Seen in passing: the signing page may open scrolled to the quiz, hiding the business name (QA to confirm).
