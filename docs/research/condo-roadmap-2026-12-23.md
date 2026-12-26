# CondoNote roadmap (2026-12-23)

John (product). Built on Mary's [condo-saas-2026-12-23.md](condo-saas-2026-12-23.md). Separate product from Complice:
own repository, own free Azure SQL database (Canada), hosted on Complice's App Service plan until it has paying
customers. Complice stays first: nothing here may delay the Complice launch (not before 2027-02-01). Dates marked
*(guess)* depend on Complice work and on the Phase 0 result.

## 1. Goal and who it is for

Help the volunteer board of a **small self-managed condo building** (about 3 to 25 units, no manager) prepare and run
its annual meeting: the right notice dates, proxies, a live vote counted by the province's rules with the article
shown, and draft minutes, for **one flat yearly price per building**. Québec (French) and Ontario (English) first,
Alberta later. Information and tools only: we never say a meeting or a vote is valid; the chair and board decide.

## 2. Phase 0: demand test (January 2027)

**What each landing page contains** (condonote.ca/qc in French, condonote.ca/on in English; one bilingual brand):
- One line on the problem ("Your AGM without a manager, by the rules of your province") and 3 features: notice
  calendar, proxy, live vote with the article shown.
- **The free template** (download, email not required): Québec: procuration model + notice calendar (10–45 days,
  5-day agenda window, 30-day minutes, 90-day contest window, arts. 346, 1088, 1102.1, 1103 C.c.Q.). Ontario: CAO proxy
  form checklist + calendar (preliminary notice 20 days before, notice 15 days, record date; ss. 45.1, 47). Each rule
  links to its official source; "no guarantee, not legal advice" on the page and on the template.
- **Price**: CA$149/year up to 25 units, CA$299 for 26–90, CA$499 above; one-meeting pass CA$79; free for 1 meeting at
  5 units or fewer.
- **"Reserve at this price" button, no card**: email, province, number of units, expected AGM month. Confirmation email
  (a reservation counts only once confirmed). Privacy notice (Law 25 / PIPEDA). We keep the email only for this offer.
- Measurement: a source label on every ad link (`?src=gads-qc-procuration` etc.), counted by our own server. No ad
  cookies, no Google tag.

**Ad budget and dates**

| What | Québec | Ontario |
|---|---|---|
| Words (from Mary) | modèle procuration copropriété, délai convocation assemblée copropriétaires, procès-verbal assemblée copropriété modèle | condo proxy form ontario, condo agm notice, self managed condo |
| Targeting | Québec only, French, Québec words (syndicat, AGA, quote-part); exclude France terms (article 24/25) | Ontario only, English |
| Budget | CA$200 over 14 days (about CA$14/day) | CA$200 over 14 days |
| Live | 2027-01-11 to 2027-01-24 | same |

Alberta: **no ad spend in Phase 0.** Mary did not read the Alberta statute; we do not publish Alberta rules until the
legal checker reads it. An English /ab page with only "tell me when Alberta is ready" may go up if the statute is read
by 2027-01-08.

**Stop / go rule (written before the first click):**
- Per province after 14 days: **≥ 8 confirmed reservations: keep. ≤ 2: drop.** 3 to 7: one more week at CA$100, then
  ≥ 5 total keeps, otherwise drop.
- Early stop: pause a province's ads if CA$100 is spent with 0 reservations and fewer than 20 template downloads, or if
  the cost per click is above CA$8 for 3 days in a row.
- If both pass, the province with more reservations goes first (Mary's tie-break: Québec, more buyers).
- If both fail: stop the product, keep the two templates as free pages, total loss about CA$400 + domains.
- Decision written into the roadmap on **2027-01-26**.

**What the owner must do** (by 2027-01-04):
- Buy **condonote.ca** and **condonote.com** (about CA$40/year together, guess).
- The Google Ads account is already on the owner's tasks; add a CA$500 limit and the two campaigns' payment.

**What the team builds** (2027-01-04 to 2027-01-08, after the deploy freeze; size S):
- New repository and Razor Pages site with the two landing pages, the reservation form, confirmation email, a
  reservation table (free Azure SQL), source-label counting, a private count page for the Director.
- The two templates (Word/PDF), checked by the legal checker and the Québec French editor before going live.
- Ad texts (Clio), campaign settings (John), noindex off only for the landing pages.

## 3. Phase 1: MVP "meeting kit" for the winning province (only if Phase 0 passes)

Ranked; **[P]** = per-province rules (one rules profile per province, the engine is shared).

| # | Feature | Acceptance (one line) | Size |
|---|---|---|---|
| 1 | Building and owners list | Board imports a CSV (unit, name, email, weight); totals check to 100% (QC quote-parts) or count units (ON) **[P]** | S |
| 2 | Notice calendar | From the meeting date, the app lists each legal date with its article and source, and emails the board 3 days before each **[P]** | S |
| 3 | Notice and agenda | Board writes the agenda, sends the notice by email from the app; sent date is recorded for each owner | S |
| 4 | Proxy form | Owner fills the proxy by link (QC written mandate; ON the prescribed CAO form) and the board sees who holds which votes **[P]** | M |
| 5 | Attendance and quorum | Chair marks present / by proxy / arrears; quorum shown live with its article (QC 1089, ON s. 50) **[P]** | M |
| 6 | **Live vote with the article shown** | Owners vote by link on their phone, no account; each result shows voters counted, weights, excluded voters (arrears), the majority used and its article (QC 1091, 1094/1099, 1096–1098; ON 51, 53); the chair confirms before it is final **[P]** | L |
| 7 | Secret ballot on request | A vote can be secret: the result is verifiable but never shows who voted what | M |
| 8 | Draft minutes | After the meeting, a Word draft with attendance, quorum, each resolution and tally; deadline to send shown (QC 30 days) **[P]** | M |
| 9 | Flat yearly price via Stripe | Board pays CA$149/299/499 per year or CA$79 per meeting; no card for the first meeting test; taxes as Complice | S |
| 10 | Québec small-building mode | For 3–8 units: a written resolution every co-owner signs (art. 354), only after the e-signature question is checked | S |

Not in the MVP for Québec: any vote outside a live meeting. Ontario only: advance electronic vote (s. 45(9)) can be
feature 11 once the rest works.

**Size: L overall (about 4–5 weeks of agent work, guess).** Start after the Complice launch is stable:
build 2027-02-15 to 2027-03-26, **first pilot meetings from 2027-04-01** *(guess)*, aimed at the spring AGM season
(QC and ON: AGM within 6 months of a December year end). The Phase 0 reservations are invited as pilots, free for
their first meeting.

## 4. Later phases and what unlocks them

| Phase | What | Unlocked when |
|---|---|---|
| 2 | Second province (rules profile, templates, ads) | 5 paying buildings in the first province, and the second passed Phase 0 (or a new 2-week CA$200 test passes) *(target 2027-06, guess)* |
| 3a | Ontario 2026-12-31 changes: non-leased voting units, reserved seat window, new requisition form | Ontario is live; O. Reg. 236/26 read by the legal checker |
| 3b | Alberta profile: owner vote vs unit factor, 75%/75% special resolution, 14-day notice, 60-day minutes | Ontario live, the Alberta statute and regulation read, a CA$200 Alberta ad test with ≥ 8 reservations |
| 3c | Loi 16 dates (carnet d'entretien, fonds de prévoyance study), attestation du syndicat | 20 paying Québec buildings ask for it (crowded: CondoAide, Carnet Condo, Kohabit) |
| 3d | Documents and register (art. 1070: minutes, by-law, statements) | Customers ask; storage cost stays inside the plan |
| — | Own App Service plan and database tier | First paying customers (planned split from Complice) |

## 5. What we commit to, and what we will not build

**Differentiators (from Mary):** one flat yearly price per building with unlimited meetings (vs CA$450–600 per
meeting in Ontario, per-unit pricing in Québec); a legal calendar per province from the meeting date; every count shows
its article and the voter list it used; vote by link without an account, phone-friendly, large text; free templates;
bilingual in every province; one engine for three provinces (nobody found doing all three).

**We will not build:** full property management, accounting or common-charge collection, work orders, a resident
portal, video conferencing (boards use Zoom/Teams; we give the link and the vote), legal advice or a "your vote is
valid" stamp, a run-for-you meeting service.

## 6. Risks and how each is handled

| Risk | Handling |
|---|---|
| A vote is challenged (QC art. 1103: counting error = 90 days to annul; ON tribunal hears notice disputes from 2027-07-01) | Every result shows weights, exclusions, denominator and article; the chair confirms; tests for each rule (1091, 1094/1099, 1096–1098); terms say no guarantee, board checks the declaration and by-laws; E&O insurance before first revenue |
| Québec has no vote over several days outside a meeting (only 1089.1 live, or 354 signed by all) | No such feature in Québec; never in Québec ads or pages; the legal checker reviews each Québec claim |
| Privacy (Law 25, PIPEDA, Alberta PIPA): names, units, votes, arrears, secret ballots | Data in Canada; secret ballots stored unlinkable from voters; retention limits per province; privacy officer and incident log as in Complice |
| Time taken from Complice | Max 1–2 agents at a time on CondoNote; nothing before 2027-01-04; MVP only after the Complice launch is stable; the Director may pause it any week |
| Crowded Québec (Kohabit does weighted live voting) | Phase 0 decides with real reservations; win on price for small buildings, calendar and templates, not features |
| Rule churn (ON 2026-12-31, new CAO proxy form, AB 2026) | Monthly law watch adds CondoNote sources; rules profiles are data, one place to change |
| Slow, seasonal sales | Yearly billing only; ads around AGM season; templates bring searchers all year |

## 7. Open questions to verify before building

1. Alberta Condominium Property Act and Regulation: not read (all Alberta rules are secondary).
2. Ontario O. Reg. 48/01 and 236/26: proxy form contents, how long ballots and proxies are kept, new forms; whether the
   CAO "Proxy Form Prototype 3.0" replaces the current form.
3. Whether Québec arts. 345–354 apply to every syndicate as Mary read them, and whether an e-signature meets art. 354.
4. Keyword volumes and real cost per click (answered by Phase 0 itself).
5. CIPO trademark search for "CondoNote" before the domain is bought (owner buys only after this check, by 2027-01-04).
6. Competitor prices not on vendors' own pages (UpperBee, GetQuorum, CondoVoter, Condo Control).
7. Number of Alberta condo corporations.
