# Law watch

Roadmap #79. Every Monday a GitHub workflow reads the official sources behind our guides, rules and templates and
compares them with last week's copy. It is deterministic and cheap: no AI, no secrets, no account. It never changes
legal content by itself; a person reviews every change.

| File | What it is |
|---|---|
| `sources.json` | The sources watched: what of ours depends on each one and how its meaningful text is taken. |
| `snapshots/<id>.txt` | The last text seen for each source, in Git so the history and every diff can be reviewed. |
| `state.json` | Per source: last fetch OK, last change, failing since. |
| `report-latest.md` | The last report: changed sources with a diff excerpt, new feed items, failed sources. |
| `tools/law-watch/` | The tool (Node 20+, no dependencies): `build-sources.mjs` and `law-watch.mjs`. |
| `.github/workflows/law-watch.yml` | Monday 10:00 UTC and by hand (Actions > Law watch > Run workflow). |

## What it watches

1. **Every official page our content cites**, collected by `tools/law-watch/build-sources.mjs` from the guides
   (`src/Complice.Core/Guides/Content`), the news (`src/Complice.Core/News/Content`), the rules, their sources and
   posters (`src/Complice.Database/Seed/Obligations*.sql`, `Posters*.sql`; templates are linked through their
   obligation in `Templates*.sql`), template and rule changes (`src/Complice.Database/LawChanges`), the calculators
   and pages of `src/Complice.Web`, and `docs/legal-review.md`. An English and a French link cited together are one
   source: the French page is watched for Québec, the English page for Ontario (`urlAlt` keeps the other). Home pages
   and contact pages are left out: they change for reasons that have nothing to do with the law.
2. **The official "what's new" feeds**, checked by fetching in December 2026:

   | Province | Feed | How |
   |---|---|---|
   | QC | CNESST news releases (cnesst.gouv.qc.ca/fr/salle-presse/communiques) | links on the page (no RSS) |
   | QC | Gazette officielle du Québec, Partie 2 (publicationsduquebec.gouv.qc.ca) | tables of contents of the 3 latest issues |
   | QC | LégisQuébec (legisquebec.gouv.qc.ca) | blocked, see below |
   | ON | e-Laws, most recently amended regulations and statutes (ontario.ca/laws) | the e-Laws site's own search API |
   | ON | Ontario Regulatory Registry news (regulatoryregistry.gov.on.ca, was ontariocanada.com/registry) | RSS |
   | ON | Ministry of Labour, Immigration, Training and Skills Development news (news.ontario.ca/mlitsd) | RSS |
   | ON | WSIB newsroom (wsib.ca/en/newsroom) | links on the page (no RSS) |

   A new feed item is flagged "may concern us" when its title matches one of the feed's `match` words (labour
   standards, health and safety, pay equity, French language, minimum wage, employer, workplace ...); the CNESST,
   WSIB and ministry feeds flag every new item. Other new items are listed in a folded section.

### How the text is taken

Each source has an `extract` setting, so a new menu, banner or "last updated" date does not raise an alarm:

- `html`: the first element found among `select` (for example `main`), without the `drop` elements (menus, header,
  footer, forms), turned into text; lines matching the default ignore list ("Date de mise à jour", "Updated:",
  "Published:", cookie banners) or the source's `ignore` patterns are removed.
- `elaws-versions`: for an Ontario statute or regulation, the list of its consolidated versions from e-Laws (a new
  version means the law or regulation was amended). The full text is not compared.
- `hash`: for a PDF, its SHA-256. A PDF regenerated with the same words still shows as changed: open it and compare.
- `rss`, `html-links`, `gazette-qc`, `elaws-recent`: feeds; the snapshot is the list of items seen.

Selectors understood: `tag`, `#id`, `.class`, `tag.class`, `tag#id`, `[attr=value]`, tried in order.

## How a change is handled

1. **The workflow** commits the new snapshots and the report on a branch `law-watch/<date>`, opens a pull request to
   main and an issue "Law watch <date>: N changes" with the report. Nothing changed and no new failure: it does
   nothing. It never pushes to main, so it never starts the deploy.
2. **The Director triages** each item in the issue: cosmetic (no action), information only, or a change to our
   content. Write the decision in the issue.
3. **The content writer or Winston updates what depends on it**: the guide JSON (its `updated` date and sources), the
   rule (a new rule version with `scripts/law-change.ps1 new-rule`, never changing a row businesses relied on) or the
   template (a new template version with `scripts/law-change.ps1 new-template`, published versions never change),
   with the official source cited. Anything a lawyer should check one day goes into `docs/legal-review.md`.
4. **The new template version** reaches the businesses through #72: the email to the businesses whose policy is
   affected, with the change summary.
5. **The Director merges the snapshot pull request** once the item is handled (or judged cosmetic), so next week
   compares against the reviewed text, and closes the issue. If several weeks pile up, merge the latest and close the
   older pull requests.

## When a source fails

The report lists failed sources with the HTTP status. A failure is new when the source worked last time or failed
differently; only new failures open an issue, known ones are listed each time. A failed source is not checked that
week: look at it by hand.

- **LégisQuébec answers 403 to the law watch** (December 2026: its CloudFront firewall blocks automated requests
  with our honest user agent, the same as with curl). The watch does not disguise itself as a browser. Until a way
  is agreed with the Publications du Québec (or an official open-data copy is used), the Québec laws and regulations
  are covered through the Gazette officielle Partie 2 (every new regulation and law is published there) and the
  CNESST pages, and the LégisQuébec texts are checked by hand when the Gazette shows something about our subjects.
- **The CNESST answers 403 to GitHub's servers** since 2026-12-21, but reads normally from the laptops with the same honest user
  agent. After each Monday run, the Director reruns the failed sources on the `law-watch/<date>` branch from a laptop
  (`node tools/law-watch/law-watch.mjs --only <ids>`) and commits the snapshots. That partial run overwrites
  `report-latest.md`: restore the Monday report before committing. LégisQuébec and Revenu Québec refuse both.
- A page that moved returns 404: find its new address, update the citation in our content, rebuild the list.
- A page whose layout changed may give almost no text ("almost no text extracted"): adjust its `extract.select`.

## How to add a source

- **A page our content cites**: cite it in the guide, rule, template or news as usual, then run
  `node tools/law-watch/build-sources.mjs` and commit `docs/law-watch/sources.json`. Ids, extract settings and manual
  entries are kept; `--reset-extract` resets every extract setting to the site default.
- **A feed or a page we do not cite**: add an entry to `sources.json` with `"manual": true` (kept by the rebuild):

  ```json
  { "id": "qc-example", "province": "QC", "kind": "guidance", "manual": true, "title": "...",
    "url": "https://www.cnesst.gouv.qc.ca/fr/...", "dependsOn": { "guides": ["quebec-sick-days"] },
    "extract": { "type": "html", "select": ["main"], "drop": ["nav", "footer"] } }
  ```

  A new official feed can also be added to `FEEDS` in `build-sources.mjs`.
- Try it: `node tools/law-watch/law-watch.mjs --only qc-example` (the first run only takes the baseline snapshot;
  `--no-save` writes the report without touching snapshots and state).

The fetch is polite: one request at a time, 1.5 s between two requests to the same site, a 30 s timeout, one retry
on a timeout or a server error, user agent `Complice law watch (+https://complicequebec.ca)`.
