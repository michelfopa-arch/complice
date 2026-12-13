# Acquisition plan: 3 pilots, 10 paying customers, then 100

Owner of this plan: Clio (marketing). Written 2026-12-13. Claude drives the order and may change it (CLAUDE.md);
changes go in the change log at the bottom, with the reason.

**Targets.**

| Target | Date | Depends on |
|---|---|---|
| 3 pilot businesses (at least 1 in Québec) | start of R1, 2027-01-04 (2 is enough to start) | cold start: walk-ins, support networks, accountants (section 1) |
| 10 paying customers | 2027-03-31 | R2 public launch (week of 2027-02-01), Stripe live, the lawyer review |
| 100 paying customers | 2027-12-31 | search pages indexed from R2, accountants, word of mouth |

A "paying customer" is one paying Stripe account: a business on Essentials or Plus, a one-time purchase, or one
accountant practice (its client businesses are counted separately as "businesses served").

**Labels used in this file.** [ASSUMPTION] = our guess, to test. [TO VERIFY] = a fact to check before acting on it.
[ESTIMATE] = a number we made up to plan with, no source. "From memory" = a legal point not re-read on the official
source; it is also listed in section 9 for docs/legal-review.md.

**Facts from the repo this plan relies on.**
- Prices (scripts/stripe-setup.ps1, same in Québec and Ontario, tax excluded): Essentials $29/month (fewer than 25
  employees), Plus $59/month (25 to 99), accountant plan $149/month (up to 25 client businesses, which pay nothing).
  Yearly = 10 months ($290, $590, $1,490). One policy bought once $49, every policy $99, new versions for 12 months.
- Trial: 14 days, no card (`TrialDays = 14`), with three emails: welcome, day 7, 2 days before the end (#50).
  The free plan keeps one policy (`Policy_Adopt.sql`). The operator can extend a trial from the admin page (#56, to do).
- The site is private (noindex, #55) until R2. Search Console is set up at R2 (L6). The newsletter sends from R2
  (it needs the CASL mailing address).
- Québec site: 12 Québec obligations with sources, 3 Québec templates (harassment policy, action plan, prevention
  program), personal information policy and incident register (Law 25), 3 Québec calculators (notice, vacation, holidays),
  8 Québec guides, the "which rules apply to me" quiz. Three video scripts in docs/marketing/videos/.

**The one hard truth for the first 10.** Search is our main channel, but the sites are hidden from Google until R2
(February) and new pages usually take months to rank [ASSUMPTION]. So the first 10 paying customers come from people:
the pilots, conversations the owner starts from zero, accountants and local associations. Search is built now so it
carries the next 90.

---

## 1. Where to find the 3 pilot businesses: a cold start (do this first)

The owner starts with no personal network. So the pilots come from strangers, and the plan is built for that: the
team (Clio, Sally) prepares every flyer, message and list; **the owner only has the conversations**.

### Who qualifies

| Must have | Why |
|---|---|
| At least 1 of the 3 in Québec (the release plan requires it), ideally 2 | Québec is our first market; the Québec site must be proven in French |
| 5 to 49 employees | Enough staff to need signatures and policies; small enough to have no HR person |
| No HR department (the owner or an office manager does HR) | That is our customer |
| Independent, not a franchise | A franchisor often supplies the policies; the owner cannot decide alone |
| Willing to give 2 short feedback calls at minimum (ideally 15 minutes a week for 4 weeks) | We need their feedback more than their money |
| Uses email and a phone at work | Employees sign by link |
| Agrees in writing to the pilot terms (release plan R1: free, drafts marked as drafts, information not legal advice, how to delete the data) | Required before R1 starts |

Nice to have: a new hire coming in January (tests the new-hire pack), 20 or more workers in Québec (tests the
prevention program), staff who read French and English.

### The realistic funnel [ASSUMPTION]

About **1 yes per 10 to 20 real conversations** with a business owner or manager. For 3 pilots: **30 to 60
conversations**, plus the cold emails and posts that start some of them. Walk-ins give the most conversations per
hour (about 4 to 6 an hour in a commercial street, at quiet hours) [ESTIMATE]. Expect 1 of the 3 to drop out: aim for
4 yeses. If by 2027-01-04 there are only 2, the pilot starts with 2 and the third joins later (release plan).

December is a bad month for restaurants and shops (holiday rush) [ASSUMPTION]: walk in at quiet hours (2 p.m. to
4 p.m., Monday to Wednesday), and favour clinics, garages, offices and trades in the holiday week.

### Where, in order of yeses per hour [ESTIMATE]

1. **Walk into local businesses with a flyer and the free poster pack (best for a cold start).**
   - Streets: one or two commercial streets in the owner's area, Québec first. Sectors: independent restaurants and
     cafés, shops, dental, physio and vet clinics, garages, small offices; construction subcontractors by phone
     (they are rarely at a counter).
   - The door-opener: a printed **Québec poster pack** (#36: one page per poster to display, each with its official
     link and QR code; printed from a demo Québec business on Complice, so it is general and not about them), with the
     one-page flyer on top. "This is free, it lists what a Québec employer has to post, with the official sources."
     The poster pack is free with a free account [TO VERIFY on the free plan before printing the flyer's promise].
   - Ask for the owner or manager; if absent, leave the pack and flyer, write down a name and call back 2 days later.
   - Use the 30-second pitch (A2). End with the offer of the free 15-minute check (below).
2. **The free 15-minute "bilan express" by video (or at the counter on a phone).** The owner opens the public
   "which rules apply to me" quiz on complicequebec.ca with the business owner (until the Québec domain is live, Claude
   runs azure-domain.ps1 for Québec early if possible [TO VERIFY with DevOps]; otherwise the owner shows a printed list of
   the 12 Québec obligations with their sources, from ObligationsQuebec.sql), answers the questions together, and
   shows the list of obligations with their sources. It is **information, not a legal opinion**: the owner reads what
   the site shows, never says "you are compliant" or "you must", and does not look at their documents. At the end:
   "Would you try it free for 4 weeks in January?" This is the step that turns a conversation into a yes.
3. **New-business support networks (where new employers are).** Organisations that coach new or small businesses
   often run newsletters, cohorts or events, and their advisers meet owners who are hiring their first people. Ask an
   adviser for 10 minutes: "Could I offer your entrepreneurs a free 15-minute check of their employer obligations, and
   a free pilot in January?" Never ask for their member list. To contact, Québec first [all TO VERIFY: exact program
   names, who they serve, whether they accept such offers, and any fee]:
   - PME MTL (Montréal's business support network, by territory),
   - SAJE Accompagnateur d'entrepreneurs (Montréal),
   - the local economic development office of the owner's MRC or city (often called "développement économique"),
   - SADC (Sociétés d'aide au développement des collectivités) and CAE (Centres d'aide aux entreprises) in the regions,
   - Futurpreneur Canada (young entrepreneurs, national),
   - the local chamber of commerce or SDC (société de développement commercial): ask the director for 2 or 3
     member names and one line in their member newsletter. Membership cost if needed [TO VERIFY; do not join before a
     director says it helps].
4. **Cold emails to 20 small accounting and bookkeeping firms.** One accountant with small-employer clients can bring
   2 or 3 pilots and later uses the accountant plan ($149, up to 25 clients). Clio and Sally build the list from the
   firms' own websites (small firms in the owner's area, a published business email, a page about small-business
   clients). CASL: a cold commercial email to a business address is allowed, from memory, when the address is
   published, the publication does not say "no unsolicited messages", and the message is about the person's business
   role (CASL, S.C. 2010, c. 23, s. 10(9)(b), https://laws-lois.justice.gc.ca/eng/acts/E-1.6/) [TO VERIFY]. Each email
   names the sender, gives a mailing address and a way to say no (s. 6(2), from memory) [TO VERIFY]; a "no" is noted in
   the tracking table and never written to again. Message A3. Sent by the owner from the Complice domain address,
   5 a day, never in bulk.
5. **Helpful organic posts in Québec entrepreneur groups (Facebook, LinkedIn).** First be useful: one short post a
   week with one obligation, its official source and a link to the matching guide (Clio writes). Then, in groups that
   allow it, the pilot call-out (A4). Read the group rules first [TO VERIFY per group]. Never message members who did
   not write first. Never answer a member's own legal situation: give the official source.

Phone calls and talking in person are not electronic messages under CASL; business-to-business calls are, from
memory, outside the National Do Not Call List rules (https://crtc.gc.ca/eng/phone/telemar/) [TO VERIFY].

### Three weeks for the owner, about 5 hours a week

The team prepares everything the week before; the owner only talks.

| Week | Team prepares (Clio, Sally) | Owner does (about 5 h) | Goal at the end of the week |
|---|---|---|---|
| 1: Dec 14 to 18 | Flyer FR/EN (Sally lays it out, Clio writes); 40 printed poster packs from the demo Québec business; list of 2 commercial streets and 30 businesses with 5 to 49 staff; list of 20 accounting firms with published emails; list of 6 support networks with a named adviser where public; the tracking sheet | 2 walk-in sessions of 1.5 h (about 15 conversations); send 10 accountant emails (20 min); 3 calls or emails to support networks (40 min); 1 group post (10 min) | 15 conversations, 3 "bilan express" booked |
| 2: Dec 21 to 23, Dec 28 to 30 | Follow-up messages (A5) ready per contact; a 1-page pilot agreement in plain words (John, with the release plan terms) | Bilans express by video (4 × 15 min); call-backs to businesses visited (1 h); 10 more accountant emails (20 min); 1 walk-in session in clinics, garages, offices (1.5 h); follow-ups (30 min) | 25 to 30 conversations in total, 2 yeses, agreements sent |
| 3: Jan 4 to 8 (R1 starts) | Setup checklist per pilot; demo data cleared | Last walk-in session (1.5 h) or bilans for late replies; setup screen shares with each pilot (3 × 30 min); first 15-minute check-ins; signed agreements collected | 3 pilots (at least 1 in Québec) set up, or 2 and a named third |

If week 2 brings no yes, the team readjusts: more support networks (they reach new employers in bulk) and fewer
cold walk-ins, and the pilot starts with whoever said yes.

### What the pilots get

- Complice free for the 4-week pilot (trial extended with #56), with every paid feature.
- Help setting up: a 30-minute screen share in the first week to import the employee list, answer the questions and
  adopt the first policy.
- After the pilot: a thank-you price, **50% off the first 3 months** of Essentials or Plus, or the yearly plan (already
  2 months free) [proposal for John (PM): needs a Stripe coupon added by script before R2; if the team says no, the
  yearly plan is the offer].
- Their suggestions go first in the roadmap.

### What we ask of them

- A 15-minute check-in each week for 4 weeks (the owner makes the call, John writes the notes); at minimum 2 calls,
  end of week 1 and end of week 4.
- Use the "Report a problem" link when something is wrong.
- Reach the R1 exit steps: questions answered, one policy adopted, employees added, one signature collected.
- If they are happy: permission, in writing, for a short testimonial or case study (section 4.10). Optional; it never
  conditions the free pilot or the discount.

### The flyer (one page, prepared by Sally and Clio)

Layout: Complice name and Québec colour (never a government look), the headline, 4 lines, the offer, a QR code to
complicequebec.ca, the owner's first name and work email at the Complice domain (no personal phone or address on
printed material), the disclaimer. French on the front, English on the back.

**Québec French (front)**

> **Vous avez du personnel au Québec? Savez-vous ce que la loi vous demande?**
>
> Tout employeur au Québec doit avoir une politique de prévention et de prise en charge du harcèlement psychologique
> (Loi sur les normes du travail, art. 81.19). Selon votre taille, la CNESST demande aussi un plan d'action ou un
> programme de prévention, une personne responsable des renseignements personnels (Loi 25), et plus.
>
> **Complice vous aide à :**
> - voir les obligations qui s'appliquent à votre entreprise, avec la source officielle de chacune;
> - adopter vos politiques à partir de modèles en français;
> - les faire signer par votre personnel sur son téléphone, sans compte à créer;
> - garder la preuve dans un seul PDF, à jour quand la loi change.
>
> **Offert gratuitement :** un bilan express de 15 minutes par vidéo, et un essai de 4 semaines en janvier pour
> 3 entreprises de 5 à 49 personnes.
>
> [Code QR] complicequebec.ca · [prénom] · [courriel @complicequebec.ca]
>
> *Information et outils, et non avis juridiques. Complice n'est pas affilié au gouvernement du Québec ni à la
> CNESST.*

**English (back)**

> **You have staff in Québec. Do you know what the law asks of you?**
>
> Every employer in Québec must have a psychological harassment prevention and complaint policy (Act respecting
> labour standards, s. 81.19). Depending on your size, the CNESST also asks for an action plan or a prevention program,
> a person in charge of personal information (Law 25), and more.
>
> **Complice helps you:**
> - see which obligations apply to your business, each with its official source;
> - adopt your policies from ready templates;
> - get your team to sign them on their phones, with no account to create;
> - keep the proof in one PDF, up to date when the law changes.
>
> **Free:** a 15-minute check by video, and a 4-week pilot in January for 3 businesses with 5 to 49 people.
>
> [QR code] complicequebec.ca · [first name] · [email @complicequebec.ca]
>
> *Information and tools, not legal advice. Complice is not affiliated with the Government of Québec or the CNESST.*

Sources for the flyer's facts: LNT art. 81.19 (https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-1.1); action plan
or prevention program and the person in charge of personal information as listed, with their CNESST and LégisQuébec
sources, in src/Complice.Database/Seed/ObligationsQuebec.sql. The flyer is printed only once the Québec domain is
live (R1 entry); until then the QR code points nowhere, so week 1 walk-ins use the flyer without the QR code and the
owner's email only [the domain script runs at the start of R1; TO VERIFY whether it can run earlier].

### Ready-to-send messages

Replace the blanks. Never promise "compliance" or "approved by the CNESST".

**A1. Short email or private message after a walk-in or a reply, Québec French**

> Objet : Suite à notre rencontre : Complice
>
> Bonjour [prénom],
>
> Merci de m'avoir reçu aujourd'hui. Comme promis : Complice indique les obligations d'employeur qui s'appliquent à
> votre entreprise (politique contre le harcèlement, CNESST, Loi 25…), avec la source officielle, fournit les
> politiques à remplir et les fait signer par votre équipe sur leur téléphone.
>
> Je cherche 3 entreprises de 5 à 49 personnes pour l'essayer gratuitement pendant 4 semaines en janvier. Je vous aide
> à le configurer, et je vous demande seulement 15 minutes par semaine pour me dire ce qui accroche.
>
> Voulez-vous qu'on prenne 15 minutes par vidéo pour faire le bilan express? Voici deux moments possibles : [date 1],
> [date 2].
>
> [prénom], Complice · [adresse postale] · Pour ne plus recevoir de messages, répondez « non merci ».
>
> Information et outils, et non avis juridiques.

**A1. English**

> Subject: Following our chat: Complice
>
> Hi [first name],
>
> Thanks for your time today. As promised: Complice shows which employer obligations apply to your business
> (harassment policy, health and safety, privacy…), each with its official source, gives you the policies to fill in,
> and gets your team to sign them on their phones.
>
> I'm looking for 3 businesses with 5 to 49 people to try it free for 4 weeks in January. I'll help you set it up; all
> I ask is 15 minutes a week to tell me what gets in the way.
>
> Shall we take 15 minutes by video for the quick check? Two possible times: [date 1], [date 2].
>
> [first name], Complice · [mailing address] · To get no more messages, reply "no thanks".
>
> Information and tools, not legal advice.

**A2. 30-second walk-in or phone pitch, Québec French**

> « Bonjour, je m'appelle [prénom]. Je ne vends rien aujourd'hui : je vous laisse la liste des affiches qu'un employeur
> doit afficher au Québec, avec les liens officiels. Je lance Complice, un outil pour les petites entreprises qui ont
> du personnel. Tout employeur au Québec doit avoir une politique contre le harcèlement psychologique, et la CNESST
> demande aussi un plan d'action ou un programme de prévention selon la taille. Complice vous dit ce qui s'applique à
> vous, vous donne les politiques à remplir et les fait signer par votre équipe sur leur téléphone. Je cherche trois
> entreprises pour l'essayer gratuitement en janvier. Est-ce que je peux vous proposer quinze minutes par vidéo cette
> semaine pour voir ce qui s'applique à vous? »

**A2. English**

> "Hi, I'm [first name]. I'm not selling anything today: here's the list of posters a Québec employer has to display,
> with the official links. I'm launching Complice, a tool for small businesses with staff. Every employer in Québec
> needs a harassment policy, and the CNESST also asks for an action plan or a prevention program depending on size.
> Complice tells you what applies to you, gives you the policies to fill in, and gets your team to sign on their
> phones. I'm looking for three businesses to try it free in January. Could we take fifteen minutes by video this week
> to see what applies to you?"

Say the CNESST facts only to Québec businesses. For an Ontario business, keep it general ("every employer needs some
written policies"); Ontario facts come from the Ontario guides only.

**A3. Cold email to an accounting or bookkeeping firm, Québec French**

> Objet : Vos clients employeurs et la CNESST
>
> Bonjour [prénom ou Madame, Monsieur],
>
> J'ai trouvé votre cabinet sur votre site, qui mentionne vos services aux petites entreprises. Vos clients qui ont du
> personnel vous posent sûrement des questions sur la politique contre le harcèlement, la CNESST ou la Loi 25.
>
> Je lance Complice : la liste des obligations de chaque entreprise avec les sources officielles, les politiques à
> adopter et les signatures du personnel. Une formule cabinet permet de suivre jusqu'à 25 entreprises clientes avec une
> seule connexion.
>
> Je cherche 2 ou 3 de vos clients de 5 à 49 personnes pour un essai gratuit de 4 semaines en janvier, et vous pourriez
> essayer la formule cabinet gratuitement en même temps. Auriez-vous 15 minutes pour en parler?
>
> [prénom], Complice · [adresse postale] · [courriel]
> Si vous ne souhaitez plus recevoir de messages de ma part, répondez simplement « non merci ».

**A3. English**

> Subject: Your employer clients and their workplace policies
>
> Hello [first name],
>
> I found your firm on your website, which mentions your services to small businesses. Your clients with staff
> probably ask you about harassment policies, health and safety or privacy rules.
>
> I'm launching Complice: each business's list of obligations with official sources, the policies to adopt and the
> staff's signatures. An accountant plan follows up to 25 client businesses with one sign-in.
>
> I'm looking for 2 or 3 of your clients with 5 to 49 people for a free 4-week pilot in January, and you could try the
> accountant plan free at the same time. Do you have 15 minutes to talk?
>
> [first name], Complice · [mailing address] · [email]
> If you'd rather not hear from me again, just reply "no thanks".

**A4. Group post, Québec French (only where the group rules allow it, after a few useful posts)**

> Je cherche 3 PME du Québec (5 à 49 personnes, sans service RH) pour tester gratuitement en janvier un outil qui
> indique vos obligations d'employeur (harcèlement, CNESST, Loi 25), avec la source officielle, et fait signer vos
> politiques par votre équipe. Je vous aide à l'installer; je demande 15 minutes par semaine de commentaires. J'offre
> aussi un bilan express de 15 minutes par vidéo. Écrivez-moi en privé si ça vous intéresse. (Information et outils,
> et non avis juridiques.)

**A4. English**

> Looking for 3 small Québec businesses (5 to 49 people, no HR department) to try free in January a tool that shows
> your employer obligations (harassment, health and safety, privacy) with the official source, and gets your policies
> signed by your team. I'll help set it up; I ask 15 minutes a week of feedback. I also offer a free 15-minute check by
> video. Message me if you're interested. (Information and tools, not legal advice.)

**A5. Follow-up, 4 to 5 days later, Québec French**

> Bonjour [prénom], je reviens rapidement sur mon message de [jour] au sujet de l'essai gratuit de Complice en janvier.
> Il me reste [nombre] places. Si ce n'est pas le bon moment, aucun souci : dites-le-moi et je ne vous relancerai pas.
> Bonne journée!

**A5. English**

> Hi [first name], a quick follow-up on my note from [day] about the free Complice pilot in January. I have [number]
> spots left. If now isn't a good time, no problem: just say so and I won't follow up again. Have a good day!

One follow-up only. No answer after that means no.

### Tracking table

Keep it in a private spreadsheet, not in the repo (it holds names of real people). Sally and Clio set it up; the owner
fills a row after each conversation (1 minute).

| Business | Contact (first name) | Province | Staff | Sector | Source (walk-in / bilan / support network / accountant email / group) | Date | Status (contacted, replied, bilan booked, bilan done, yes, agreement signed, set up, active, finished, declined, no-contact) | Next step and date |
|---|---|---|---|---|---|---|---|---|
| (example) Café X | Julie | QC | 12 | restaurant | walk-in | 2026-12-15 | bilan booked | video 2026-12-17 10:00 |

---

## 2. Ideal first customers

**Québec first** (the release plan pilots Québec on its own domain; Québec content only from the Québec domain).

| Who | Size | Why the pain is now |
|---|---|---|
| Independent restaurants, cafés, bakeries | 10 to 49 | Constant hiring: each new person needs health and safety information from the start (LSST s. 51, Complice's reading "by the first day", legal-review.md); high staff turnover makes signature tracking painful |
| Clinics (dental, physio, optometry, vet) | 5 to 30 | Office manager does HR; handles health information, so Law 25 (person in charge, incident register) feels close (*Act respecting the protection of personal information in the private sector*, P-39.1, https://www.legisquebec.gouv.qc.ca/fr/document/lc/P-39.1) |
| Construction subcontractors, garages, small manufacturing | 5 to 49 | Physical risks; the prevention mechanisms in force from 2025-10-01 (action plan under 20 workers, prevention program from 20) per the CNESST sources in ObligationsQuebec.sql; CNESST visits in these sectors are frequent [ASSUMPTION, TO VERIFY] |
| Independent retail | 5 to 30 | Part-time staff, frequent hires, harassment policy required for every employer (LNT art. 81.19) |
| Offices (agencies, small professional firms) | 10 to 49 | Growing past 25: OQLF registration after 6 months at 25 or more (dates per ObligationsQuebec.sql, lawyer to check); pay equity from 10 on average |

**Triggers that make someone search or say yes today:** a new hire; a complaint or a conflict between staff; a
CNESST visit or letter; an accountant mentioning Law 25 or pay equity; crossing 10, 20 or 25 employees; a client or
insurer asking for a harassment policy [ASSUMPTION].

**Ontario second** (from R2, written from the Ontario rules only): the same sectors with 5 to 99 employees. Triggers:
the job-posting rules from 2026-01-01 for 25 or more employees, right-to-disconnect and electronic monitoring policies
at 25 or more, written harassment and violence policies from more than 5 workers (all from the content plan and
guides; thresholds marked to verify on e-Laws there).

**Not first:** franchises, businesses with an HR department, businesses over 99 employees, sole proprietors with no
staff.

---

## 3. Positioning and the one-sentence promise

**Positioning.** For the owner of a small business with staff and no HR department, Complice is the tool that turns
employer obligations into a short list of things done, with the proof kept and updated when the law changes. Unlike
a free template, it stays current and collects signatures; unlike an HR consultant, it costs about the price of a
phone plan ($29/month); unlike full HR software, it does only this [ASSUMPTION: competitor scan still open, brief
"Open questions"; do not name or compare competitors in public until Mary's scan is done].

**Promise, Québec French:** « Sachez ce que la loi vous demande comme employeur, adoptez vos politiques, faites-les
signer par votre personnel et gardez la preuve, à jour quand la loi change. »

**Promise, English:** "Know what the law asks of you as an employer, adopt your policies, get your team's signatures
and keep the proof, up to date when the law changes."

**Short line (ads-free places: profiles, video end screens):** FR « Vos obligations d'employeur, en ordre et à jour. »
EN "Your employer obligations, in order and up to date."

**Words we never use:** "conforme à 100 %", "compliant", "approuvé par la CNESST", "valid", any government look
(brief). Always: "Information et outils, et non avis juridiques" / "Information and tools, not legal advice".

---

## 4. Channels, ranked by expected customers per hour (tiny team)

Ranking is for the first 10 customers [ESTIMATE]; by late 2027 search moves to first place.

| Rank | Channel | Customers per hour (first 10) | Customers per hour (2027) | Cash cost |
|---|---|---|---|---|
| 1 | Pilot recruiting: walk-ins, 15-minute checks, support networks | high | low (one-off) | printing about $50 [ESTIMATE] |
| 2 | Accountants and payroll or HR consultants (#24 now, #49 later) | high | high | $0 (referral reward later) |
| 3 | Chambers of commerce, SDC, sector associations | medium | medium | membership fee if needed [TO VERIFY] |
| 4 | Search (guides and free tools) | low until indexed | highest | $0 |
| 5 | YouTube | low | medium | $0 |
| 6 | Newsletter (CASL) | converts, does not find | medium | $0 |
| 7 | LinkedIn and Facebook groups, organic | low | low | $0 |
| 8 | Directories and software listings | very low | low | $0 |
| 9 | Google Business Profile | probably not eligible | — | $0 |

### 4.1 Pilot recruiting from a cold start (section 1)

- Actions: section 1; at R2, ask each pilot to continue on a plan (Claude drafts, owner sends); ask each happy pilot
  for one introduction to another business owner.
- Who: Clio and Sally (flyer, poster packs, lists, messages), owner (conversations, bilans, calls), John (check-in notes,
  pilot agreement), Claude (setup prep, fixes).
- Metric: 3 pilots active by 2027-01-11; 2 of 3 paying by end of February [ASSUMPTION].

### 4.2 Accountants, bookkeepers, payroll and HR consultants (#24 built, #49 proposed)

The accountant plan ($149, 25 clients) already exists; that is the offer today. #49 adds a referral link and reward.
- Actions:
  - Clio writes a one-page bilingual sheet "Complice pour les cabinets" (what it does for their clients, the plan,
    the limit: information not legal advice).
  - Owner: 2 conversations a week from January, starting with the firms that replied to the
    section 1 emails and the pilots' own accountants.
  - Free accountant plan during a 4-week trial for any practice that brings a pilot (#56).
  - Claude: move #49 earlier if 2 or more practices use the plan by March (readjust the roadmap then).
  - Check the professional rules before offering any reward: CPA codes of ethics may limit commissions or referral
    fees (Ordre des CPA du Québec, Code de déontologie des comptables professionnels agréés; CPA Ontario code)
    [TO VERIFY before #49 is designed]. A reward as a discount on their own subscription may avoid the issue
    [ASSUMPTION, lawyer to check].
  - Payroll bureaus and independent HR consultants (who could use "Your own policy" #40 for their clients) get the
    same sheet.
- Cost: $0 now; rewards later from revenue.
- Metric: practices on the accountant plan; client businesses per practice; businesses whose first sign-in came
  from an accountant invitation (exists: the accountant sets up the client, #24).

### 4.3 Local chambers of commerce, SDC and sector associations

- Actions:
  - Owner: one local chamber or SDC event a month from January (networking, 2 to 3 hours with travel).
  - Offer a free 30-minute talk (Clio writes, owner presents): « Vos obligations d'employeur au Québec en 2027 :
    la liste, en 30 minutes », from video 01 and the guides, each point with its source, no product pitch beyond the
    last slide. Information only.
  - Sector associations to approach for a newsletter article or a talk, Québec: restaurants, retail, construction
    contractors' groups [TO VERIFY names, contact and conditions; no partnership is claimed until signed].
- Cost: membership fees if required [TO VERIFY]; $0 for talks.
- Metric: talks given, sign-ups in the 14 days after each talk (admin page "new this week").

### 4.4 Search: guides and free tools (phase B)

Built: 20 Ontario guides, 8 Québec guides, 5 Ontario tools, 3 Québec calculators, the rules quiz, news. Indexed
only from R2. Before R2, Clio and Claude write the next Québec pages so they are indexed at launch.

**Next Québec guides (French slug first; demand is a relative [ESTIMATE], no volume data yet; Search Console at R2
gives real numbers):**

| # | French title (target query) | English title (target query) | Leads to | Demand [ESTIMATE] |
|---|---|---|---|---|
| Q1 | Embaucher une première personne au Québec : la liste (« embaucher premier employé Québec obligations ») | Hiring your first employee in Québec: the checklist ("hiring first employee quebec") | quiz + free account | high |
| Q2 | Inscription à la CNESST : qui doit s'inscrire et quand (« inscription CNESST employeur ») | Registering with the CNESST as an employer ("cnesst employer registration") | quiz | high |
| Q3 | Premiers secours au travail : trousses et secouristes (« secouriste obligatoire au travail Québec ») | First aid at work in Québec: kits and first aiders ("first aid requirements workplace quebec") | posters + training | medium |
| Q4 | Agent de liaison ou comité en santé et sécurité : lequel? (« agent de liaison santé sécurité ») | Health and safety liaison officer or committee in Québec ("health and safety liaison officer quebec") | quiz | medium, rising since 2025-10-01 |
| Q5 | Plainte pour harcèlement psychologique : les étapes pour l'employeur (« plainte harcèlement psychologique employeur ») | A harassment complaint in Québec: what the employer does next | harassment policy | medium; Québec sources only (the complaint kit #25 cites Ontario guidance) |
| Q6 | Registre des incidents de confidentialité : modèle pour PME (« registre incidents de confidentialité modèle ») | Confidentiality incident register for a small business | free incident register | medium |
| Q7 | Inscription à l'OQLF à 25 personnes (« OQLF 25 employés inscription ») | OQLF registration at 25 employees | quiz | low to medium |
| Q8 | La loi du 1 % : la formation à 2 M$ de masse salariale (« loi 1 % formation masse salariale ») | Québec's 1% training rule | quiz | low to medium |

**Improve the existing pages (Clio, Claude):** each Québec guide ends with the matching calculator or template and a
"try free for 14 days, no card" line; titles start with the question as typed; each guide links to two related guides;
add a short FAQ block of 3 questions from the "Suggest a question" inbox (admin page) once R2 brings questions.

**Free tool ideas for Québec (to discuss with Winston and John; Québec sources only):** a "harassment policy check"
that lists the 9 required parts (LNT art. 81.19 as the CNESST lists them) for a policy someone already has; a
"what changes at 10, 20, 25 employees" tool from the Québec obligations data.

**Ontario (after Québec pages, from R2):** keep the content plan's 20 pages; add news on each Ontario change.

- Who: Clio drafts, Claude builds and checks the sources, lawyer list for anything from memory.
- Cost: $0. Metric: Search Console impressions, clicks, pages with a top-10 query (from R2); tool uses
  (`tool.used`, exists); sign-ups.

### 4.5 YouTube (#53)

- The 3 scripted videos (docs/marketing/videos/): 01 what a Québec employer must have in place, 02 the harassment
  policy in 5 minutes, 03 team signatures. Recorded in R1 on demo businesses, unlisted, public at R2, FR and EN
  the same day.
- The next 6 (Québec, one pair every 2 weeks after R2; Clio writes from the Québec sources only):
  04 « Programme de prévention ou plan d'action : lequel pour vous? »; 05 « Loi 25 pour une PME : les 3 premiers gestes »
  (person in charge, policy, incident register); 06 « Accueillir une nouvelle personne salariée : la trousse d'accueil »;
  07 « Calculer l'indemnité de vacances au Québec » (calculator); 08 « Quel préavis pour mettre fin à un emploi? »
  (calculator); 09 « Le classeur de preuves : tout en un PDF » (binder). Ontario videos after these, from Ontario rules.
- Who: Clio (scripts, recording, subtitles, descriptions with sources); owner creates the channel (Google sign-in)
  and uploads, 20 minutes a week. Optional, if the owner wants: a 20-second face intro per video; not required.
- Cost: $0. Metric: views, clicks to the site from descriptions (YouTube Studio), sign-ups in the same week.

### 4.6 Newsletter (CASL)

Built (#9, #11): double opt-in by email, one-click unsubscribe, consent records, unchecked box on tool emails.
- Actions: at R2, monthly Québec issue (FR first, EN), what changed with sources, one guide, one tip. Clio writes,
  Claude publishes as a news item (it is emailed once).
- Rules: send only to confirmed subscribers; sender name, mailing address and unsubscribe in every email (from
  memory, CASL s. 6(2) and the CRTC regulations, https://laws-lois.justice.gc.ca/eng/acts/E-1.6/ [TO VERIFY]); never
  import contacts from the pilot list or business cards.
- Cost: $0. Metric: subscribers (admin page), unsubscribes, sign-ups from news pages.

### 4.7 LinkedIn and Facebook groups (organic)

- Actions: owner posts once a week on their own LinkedIn (Clio drafts: one obligation, its source, the guide link);
  one useful answer a week in groups where the rules allow, with a guide link, never an individual legal opinion
  (information, not legal advice; a fact plus the official source).
- Cost: $0. Time: 30 minutes a week (owner). Metric: clicks are hard to see without cookies; ask at sign-up (section 8).

### 4.8 Directories and listings

- Actions (after R2): the chamber's member directory if the owner joins; Québec and Canadian software listings and
  review sites where a free listing exists [TO VERIFY which, and their terms]. One afternoon, once.
- Metric: referral sign-ups (ask at sign-up).

### 4.9 Google Business Profile

Google's guidelines, as we recall them, exclude businesses with no in-person contact with customers
(https://support.google.com/business/answer/3038177) [TO VERIFY]. Complice is online only, and the operator has no
public address yet. Do not create a profile unless the guidelines allow it; revisit if the operator gets an office.

### 4.10 The pilot as proof: case studies and testimonials

- With written consent only, naming what will be used (name, business name, logo, quote, photo), where, and how to
  withdraw it. In Québec, using a person's name or image needs their consent (from memory, *Civil Code of Québec*,
  art. 36, https://www.legisquebec.gouv.qc.ca/fr/document/lc/CCQ-1991 [TO VERIFY]).
- Quotes are their own words, unedited in meaning; never write one for them; disclose the free pilot and the discount
  next to the quote (from memory, misleading testimonials are covered by the *Competition Act*, R.S.C. 1985, c. C-34,
  https://laws-lois.justice.gc.ca/eng/acts/C-34/ [TO VERIFY]).
- Case study format (Clio): the business, the starting point, what they did in Complice, the time it took, what
  they say. No claim that they are "compliant".
- Metric: 2 consented testimonials by R2, used on the home page and in the accountant sheet.

---

## 5. 12-week calendar (from 2026-12-14)

| Week | Dates | Owner (person-only) | Team |
|---|---|---|---|
| 1 | Dec 14 | Section 1 week 1: 2 walk-in sessions, 10 accountant emails, 3 support networks, 1 group post (5 h) | Clio, Sally: flyer, 40 poster packs, lists, tracking sheet; Claude: R0, #56 |
| 2 | Dec 21 | Section 1 week 2 (first half): bilans express, call-backs, follow-ups (3 h) | Clio: Q1, Q2 drafts; videos 01 to 03 recording on demo businesses; John: pilot agreement |
| 3 | Dec 28 | Section 1 week 2 (second half): 10 more accountant emails, 1 walk-in in clinics, garages, offices, agreements sent (2 to 3 h) | No deploy (release plan); Clio: Q3, Q4 drafts |
| 4 | Jan 4 | Section 1 week 3: R1 starts, setup screen shares, first check-ins, signed agreements; create YouTube channel (5 h) | John: pilot notes; Claude: domains, fixes |
| 5 | Jan 11 | 3 check-in calls (45 min); 2 accountant conversations (1 h) | Clio: talk deck; Q5, Q6 |
| 6 | Jan 18 | Check-ins (45 min); 1 chamber or SDC event (2.5 h) | Clio: videos EN done, unlisted |
| 7 | Jan 25 | Check-ins (45 min); ask for testimonials (30 min); 2 accountants (1 h) | Clio: case studies drafted for consent |
| 8 | Feb 1 | R2: Search Console sign-in, Stripe live; send pilot conversion offer (1.5 h) | Claude: indexing on, Q1 to Q6 live; Clio: videos public, launch news |
| 9 | Feb 8 | First LinkedIn post; 2 accountants (1.5 h) | Clio: first newsletter, video 04 |
| 10 | Feb 15 | 1 chamber talk (if booked) or event (2.5 h) | Clio: Q7, Q8; John: review trial→paid of first trials |
| 11 | Feb 22 | Upload video 05; 2 accountants; LinkedIn post (1.5 h) | Claude: readjust roadmap from funnel numbers |
| 12 | Mar 1 | Call each trial that did not convert, 3 short calls (1 h) | R3 (#47, #48); plan review of this file |

Owner time: about 5 hours a week in weeks 1 to 4 (pilot recruiting from zero), then 2 to 3 hours a week [ESTIMATE].

---

## 6. What NOT to do, and why

- **No paid ads.** Owner's constraint; and search plus word of mouth build an asset that ads do not.
- **No cold email blasts, no bought lists, no scraped emails.** CASL requires consent for commercial electronic
  messages, with large penalties (from memory, CASL ss. 6 and 20 [TO VERIFY]); one complaint hurts a compliance brand
  more than any other.
- **No "100% compliant", "approved by the CNESST", government colours or logos.** Information and tools, not legal
  advice; the brief forbids a government look.
- **No answering individual legal questions** in groups, calls or support. Point to the guide and the official
  source (brief; Québec rules on acts reserved to lawyers, open question in the brief).
- **No Ontario content on the Québec site, or translated across.** CLAUDE.md rule.
- **No Ontario marketing before Québec is proven.** Two provinces at once halves a tiny team's effort; Ontario goes
  live at R2 but active outreach waits until the first 10.
- **No fake reviews, team members posing as customers, or testimonials without consent.**
- **No referral fees to lawyers; no reward to accountants before their ethics rules are checked.**
- **No announcing before R2.** The sites are noindex for a reason (#55); the legal pages are drafts.
- **No promising features not built** (training #39, printed posters #37).
- **No big launch platforms aimed at tech audiences** (for example Product Hunt): our buyer is a restaurant owner,
  not a developer [ASSUMPTION].
- **No discounts beyond the pilot offer and the yearly plan.** Price cuts teach customers to wait.

---

## 7. Measures

| Measure | Definition | Exists in the app? |
|---|---|---|
| Free tool use | `tool.used` per day | Yes, admin page usage (#19) |
| Trial sign-ups | `account.created`; admin "new this week", "trial" | Yes |
| Activation | business with at least one `policy.adopted` within its trial | Event yes; per-business activation rate no (to add) |
| Team engaged | at least one `ack.signed` | Event yes; rate no |
| Trial → paid | trials ended in a period that reached `subscription.started` | Counts yes (paid, trial, free); cohort rate no (to add) |
| Churn | `subscription.canceled` | Yes |
| Newsletter subscribers | confirmed subscribers | Yes, admin overview |
| Where they came from | sign-up source | No: no cookies by design; Search Console at R2 for search |
| Cost per customer | (cash spent + owner hours × $[owner's chosen hourly value]) ÷ new paying customers, per month | No; Clio keeps it in the monthly review |

**Small additions proposed (for John to weigh, each size S):**
1. Admin "funnel" box: per month, trials started, activated (policy adopted in trial), converted, as rates.
2. Optional question at sign-up, « Comment avez-vous connu Complice? » / "How did you hear about Complice?"
   (search, YouTube, accountant, chamber or association, someone I know, other). No cookies, no tracking.

**Targets to watch [ASSUMPTION, to replace by real numbers after R2]:** activation 50% of trials; trial→paid 20%;
so 10 paying needs about 50 trials, or fewer with pilots and accountants converting at a higher rate.

**Path to 100 by end of 2027 [ESTIMATE]:** pilots and walk-in conversations 5; accountants 20 (including practices and their
paying clients who stay after a handover); associations and talks 15; search 45; YouTube 10; other 5. At $29 to $59,
that is roughly $3,000 to $4,000 a month, the brief's 12-month goal.

---

## 8. Roles

| Who | Does |
|---|---|
| Owner (person-only) | Contacts and calls, setup screen shares, chamber events and talks, YouTube channel and uploads, LinkedIn posts under their name, sign-ins (Search Console, Stripe) |
| Clio (marketing) | This plan, messages, guides drafts, videos, newsletter, case studies, talk deck, accountant sheet |
| John (PM) | Pilot check-in notes, funnel review, decides the pilot discount and the measures additions |
| Mary (analyst) | Competitor scan (brief open question) before any public comparison |
| Winston (architect) | Reviews new free tools and any tracking change |
| Claude | Builds pages and tools, checks sources, readjusts the roadmap order from the numbers |

---

## 9. For the lawyer list (Claude adds these to docs/legal-review.md)

From memory, not re-read on the source: CASL personal-relationship exemption (s. 6(5)(a)), the content of a commercial
message (s. 6(2)), penalties (s. 20); B2B calls outside the National DNCL rules; Civil Code of Québec art. 36 for
using names and images in testimonials; Competition Act on testimonials; CPA ethics rules on referral rewards;
OHSA s. 32.0.1 threshold used in the English pitch; Google Business Profile eligibility (not legal, to check).
Sources used from the repo: ObligationsQuebec.sql (CNESST, LNT art. 81.19, prevention mechanisms 2025-10-01, OQLF
25 employees), docs/marketing/videos, legal-review.md (LSST s. 51 reading).

## Change log

- 2026-12-13: plan written by Clio. Section 1 (where to find the pilots) added first at the owner's request, then
  rewritten for a cold start: the owner has no personal network, so pilots come from walk-ins with a flyer and the
  poster pack, a free 15-minute check, new-business support networks, cold emails to 20 accounting firms and group posts.
