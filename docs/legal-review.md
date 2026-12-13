# Legal texts: review before launch

Complice Ontario has three legal pages in English and French:

| Page | English | French |
|---|---|---|
| Terms of use | `/en/terms` | `/fr/terms` |
| Privacy policy | `/en/privacy` | `/fr/privacy` |
| Disclaimer | `/en/disclaimer` | `/fr/disclaimer` |

The texts were drafted without a lawyer. They are written for a one-time review before Complice opens to the public. Until `Legal:Reviewed` is set to `true`, each page shows a notice that the text is a draft.

The text is in `src/Complice.Web/Pages/Legal/`, with one file per page and language (for example `_TermsEn.cshtml` and `_TermsFr.cshtml`). Each page shows "Last updated" from `LegalInfo.Updated` in `src/Complice.Web/Legal/LegalInfo.cs`; change that date whenever the text changes.

## 1. Decisions to confirm

These are business choices written into the terms. Change any of them before review if you want something different.

| Topic | What the draft says | Where |
|---|---|---|
| Free trial | 14 days, no card needed | Terms §4 |
| Billing | Monthly or yearly (a year costs ten months), in Canadian dollars, through Stripe; no sales tax charged for now, prices exclude tax | Terms §4 |
| Cancelling | Any time; takes effect at the end of the paid month or year | Terms §4 |
| Refunds | No refund for a month or year already started | Terms §4 |
| One-time purchases | $49 a policy or $99 for every policy; new versions for 12 months; not refunded once paid | Terms §4 |
| Accountant plan | $149 a month for up to 25 client businesses, which pay nothing; the business owner can remove the accountant at any time; the business then goes back to its own trial or free plan | Terms §4 |
| Price changes | 30 days' notice by email | Terms §4 |
| Customer's employee data | Complice acts as the customer's service provider; the customer stays responsible for it | Terms §5, Privacy §1 |
| Shutting down the service | 60 days' notice, with time to download data | Terms §8 |
| Liability cap | Fees paid in the 12 months before the claim | Terms §9 |
| Closing an account | A copy of the data on request within 30 days; deletion within 90 days, except backups | Terms §10, Privacy §6 |
| Changes to the terms | 30 days' notice by email | Terms §11 |
| Governing law | Ontario law and Ontario courts | Terms §12 |
| Languages | Both versions have equal value | Terms §13 |

## 2. Facts to check

These were written from memory and have not been checked against a source.

- **Information, not advice: is that what Complice really does? (added 2026-12-13)** The site says it gives information and tools, not legal advice, but a court looks at what the product does. Complice gives ready policies that a business adopts as its own (harassment policy, prevention program, privacy policy), fills them with the business's details, and tells the business which obligations apply to it. Please confirm this stays outside the acts reserved to lawyers in Québec (from memory: Act respecting the Barreau du Québec, s. 128, legal opinions and preparing certain documents for others) and in Ontario (Law Society Act, s. 26.1, unauthorized practice), and whether the disclaimer, the terms' liability cap (Terms §9) and the wording of the obligation results are enough, or what must change. Sources: none checked; all from memory.
- **Database region changed (2026-12-13):** Azure refused new databases in Canada Central, so the database is in Canada East (Québec City); the web app, files and email stay in Canada Central (Toronto). The privacy policy (Privacy §5, EN and FR) now says so; please confirm the wording, including the Québec sentence on information communicated outside Québec. Source: the provisioning scripts (scripts/azure/AzureNames.ps1).
- **Where the data is stored:** the draft says Azure Canada Central, in Toronto. Confirm the region when the Azure account is set up.
- **Email service:** the draft says emails are sent by Azure from the same Canada Central region (Privacy §5). If another provider is chosen, change that section.
- **Stripe:** the draft says payment data may be processed in the United States. Confirm this in Stripe's privacy notice for Canada.
- **PIPEDA:** the draft says access requests are answered within 30 days. It also says that a breach creating a real risk of significant harm is reported to the Office of the Privacy Commissioner and to the people affected.
- **Backups:** the draft says backups are kept up to 7 years. Azure SQL keeps long-term backups only if that is set up, so make the setting and the text match.
- **Backups on Azure (desk audit, 2026-12-13):** the scripts keep point-in-time database backups 7 days and long-term ones weekly 5 weeks, monthly 12 months, yearly 7 years, with geo-redundant copies in Canada East; uploaded files keep deleted copies and old versions 30 days. So a closed business's data can remain in backups up to 7 years and its files up to 30 days after deletion. The privacy policy says backups are kept up to 7 years and used only to restore the service: ask whether that is enough for PIPEDA and Law 25 (deletion on request, s. 28 P-39.1), and whether a shorter yearly retention is wiser. Retention figures come from the scripts; the Azure behaviour is from memory.
- **Logs:** the draft says 30 days. Make it match the logging setting when hosting is chosen.
- **CASL:** the draft treats "Email me this result" as an email the visitor asked for, not a commercial message. Ask the lawyer to confirm this.
- **Harassment complaint kit:** the forms and the timeline page say the law requires an appropriate investigation and written results (OHSA s. 32.0.7), and present the 90-day and 10-day times as the Code of Practice's guidance. Ask the lawyer to check the wording of the forms, especially the results letters. Complaint cases hold only a reference and dates (AD-31).
- **Québec (roadmap #28):** the Québec site uses the same terms, privacy policy and disclaimer, which name Ontario law and PIPEDA. Before Québec customers sign up for real, these need Québec versions: Québec law and courts, French as the version that prevails (Charter of the French language), and Law 25 (person in charge of personal information, incident register, privacy impact assessment for data sent outside Québec). This is planned in roadmap #32. Ask the lawyer to check the 12 Québec obligations as well: who each applies to (number of employees, $2M payroll), the dates in force (prevention mechanisms 2025-10-01, OQLF registration at 25 employees 2025-06-01) and the official sources listed for each.
- **Québec templates (roadmap #29):** the harassment policy follows the 9 elements of LNT s. 81.19 as the CNESST lists them, checked on the CNESST page, not on the Act itself (Légis Québec refused automated reading). Its definition of psychological harassment paraphrases s. 81.18 from memory. Ask the lawyer to compare both with the Act, and to check the 2-year limit for a CNESST complaint and the 2-year keeping of case documents. The action plan and the prevention program follow the CNESST content pages; check that a small business can rely on them as written.
- **Québec posters, training and new hires (roadmap #30):** from CNESST pages, checked December 2026. Posting the names of the first aiders and the 3-year renewal of the first aid certificate come from the CNESST first aid training page. The signs to the first aid kits come from s. 13 of the first aid regulation, as a Montréal public health guide quotes it; the regulation itself was not read. Posting pay equity results for 60 days comes from the CNESST pay equity page. The harassment policy is listed because it must be "available" to employees, not because the law asks to post it. The new-hire step "health and safety information by the first day" applies LSST s. 51 (inform and train workers about the risks of their work); the law sets no date, and "by the first day" is Complice's reading. Ask the lawyer whether other notices must be posted (for example the names of the health and safety committee members or representative), and whether the construction course (Santé et sécurité générale sur les chantiers de construction, 30 hours) should be added for construction businesses.
- **Québec calculators and guides (roadmap #31):** the vacation, statutory holiday and notice rules follow the CNESST pages (checked December 2026), not the Act itself. Ask the lawyer to check: the vacation table (3 weeks and 6% from 3 years, since the 2018 amendment); the holiday indemnity of 1/20 of the 4 complete pay weeks without overtime, and the day off within 3 weeks; the notice table and its exceptions; the 2-year recourse against a dismissal without good and sufficient cause (s. 124, from memory: the complaint is filed within 45 days, not shown on the pages); and the 2-year limit for a harassment complaint (s. 123.7, from memory). The pay equity guide says the DEMES is filed every year, also from memory. The Québec site's guides are in French and English; Ontario's stay on the Ontario site.
- **Law 25 and the French language (roadmap #32):** written from the private-sector privacy act (P-39.1) and the Charter of the French language as I know them; the texts were not re-read for this item. Ask the lawyer to check:
  - **Our own Québec pages.** The terms say the French version prevails and that the English one is given at the customer's request (Charter s. 55, as amended by Bill 96, for contracts of adhesion). The privacy policy says we assess the protection of information before it leaves Québec (s. 17), since the data sits in Azure Canada Central (Toronto). It names, as the person in charge, the person with the highest authority at the operator (s. 3.1). It also mentions portability (in force since September 2024) and complaints to the CAI.
  - **The incident register.** Entries are kept 5 years after the business learned of the incident. This comes from the confidentiality incident regulation, from memory. The fields follow what I recall the register must hold: the circumstances, the kinds of information, the number of people, the risk assessment, the dates of notice to the CAI and to the people concerned, and the measures taken. Should the register also hold the time of the incident and its description as sent to the CAI?
  - **The privacy policy template.** It states 30 days to answer an access request (s. 32), the right to have dissemination stopped or a link de-indexed (s. 28.1), and portability (s. 27). The "6 years" in the retention example for payroll records is from memory (Revenu Québec). Ask whether the template should also cover the privacy impact assessment for new systems (s. 3.3) and the consent rules for minors under 14.
  - **The French at work guide.** It covers French for written communications to staff, job offers and contracts (s. 41), the posting of offers in French at the same time and with comparable reach, the limit on requiring another language (s. 46 and 46.1), and the OQLF registration from 25 employees. It also says a contract may be in another language only if the person asks after seeing the French version. Check this against s. 41 and s. 55.
- **Your own policy (roadmap #40):** a business can add a policy it wrote itself. Complice does not read or check its content, and the policy page says so ("Written by your business: Complice did not review its content"). No new source was read for this item. Ask the lawyer to check:
  - **Replacing a template.** The owner may say the policy replaces one of our templates by ticking "I checked that my policy covers everything the rule asks for". Complice then marks that obligation done, with the note "Own policy: <title>". Is this tick enough to show the check was the owner's, not ours? Should the page list the required parts of the rule (for example OHSA s. 32.0.6 for the harassment program) next to the tick?
  - **Removing it.** When an own policy is removed, the obligation it marked done stays done. Should the app warn the owner, or reopen the obligation?
  - **Language.** In Québec, the French title and text are required, from the Charter's rule on written communications to staff (s. 41, from memory, the same reading as the French at work guide). In Ontario, one language is enough and the French page shows the English text when there is no French. This assumes Ontario private employers have no French-language duty, from memory.
  - **Signatures.** Employees sign an own policy by link like a template, without a quiz. A signature still counts after a new save with the same wording in the language read, as for templates.
- **Trial emails (roadmap #50):** three emails to the owner during the 14-day trial (welcome, day 7, 2 days before it ends), with no unsubscribe link. I treat them as messages about the account the owner opened, which CASL exempts from the unsubscribe rule (from memory, CASL s. 6(6)). The ending email names what the free plan keeps and links to the plans: ask whether that makes it a commercial message that needs an unsubscribe link.
- **Poster pack (roadmap #36):** a PDF with a cover and one page per poster that applies, from the same poster and obligation data as the Posters page (sources listed there and in roadmap #30); no new source was read. It does not copy any government poster: each page gives the official link and a QR code to it, because the right to redistribute the posters is not verified yet (roadmap #37). For a document the business prepares itself and that has no link of its own (its policies, the pay equity results in English), the page says there is no government poster and links to the obligation's first official source. Ask the lawyer to check that "why it is required" (the obligation's title and summary) is accurate for each poster, and whether the Québec harassment policy, which must be "available" rather than posted, should be presented as something to display.
- **Disclaimer:** check that the wording "general information, not legal advice" is enough, for example for the termination and vacation pay calculators.
- **Gender-neutral French (roadmap #54):** the French texts now use epicene or collective forms ("membre du personnel", "personne employée", "personne propriétaire", "travailleuses et travailleurs"). Wording only; no meaning was meant to change. To check: (1) the French terms and privacy policy and the disclaimer ("une personne juriste" for "un avocat"; "la personne propriétaire"; "les membres du personnel"); (2) the Ontario guides now say "personnes employées" where the ESA French says "employés", and "travailleuses et travailleurs" where the OHSA French says "travailleurs"; whether a quote of a threshold should keep the statute's word. Official titles were kept as written in the law: "délégué à la santé et à la sécurité" (OHSA), "agent de liaison" and "représentant en santé et en sécurité" (LSST), "relation avocat-client", and the titles of official courses and guides ("Sensibilisation des travailleurs à la santé et à la sécurité", "renseignements obligatoires pour les employés"). From memory, not checked against the statutes today: that these are the exact official titles. The policy template texts were changed afterwards by new versions (next item).
- **Gender-neutral policy templates (follow-up of roadmap #54):** new template versions 2026.2, published 2026-12-13, for Ontario `ohs_policy`, `violence_policy`, `harassment_policy`, `disconnect_policy`, `monitoring_policy` and Québec `harassment_policy`, `prevention_program` (folders in `src/Complice.Database/LawChanges`). Only the French text and French field labels and hints changed; English and the blanks are the same as 2026.1. The lawyer should review these versions before real businesses adopt them, in particular: (1) the OHSA definitions of workplace violence and harassment, now "une travailleuse ou un travailleur" where the OHSA French says "un travailleur", and "à cette personne" in the sexual-solicitation part; (2) "la personne mise en cause" for "l'auteur présumé du harcèlement" (Ontario and the Québec "peu importe la personne qui les commet"); (3) "de refuser un travail en ayant des raisons de croire qu'il est dangereux" (OHSA s. 43, from memory); (4) "afin de pouvoir se libérer de l'exécution du travail" for the ESA s. 21.1.1 definition "afin d'être libéré de l'exécution du travail" (from memory); (5) "secouristes ayant reçu la formation requise" in the Québec prevention program. Kept as in the law: "délégué à la santé et à la sécurité", "comité mixte sur la santé et la sécurité", "agent de liaison en santé et en sécurité", "l'employeur". No source was re-read for this change; the statute wording cited above is from memory.

## 3. Settings to fill in

Until each value is set, the pages show a highlighted *[to be completed: …]* placeholder.

| Setting | What it is | Example |
|---|---|---|
| `Legal:OperatorName` | The legal name of the business that runs Complice | "9999-9999 Québec inc." or your name |
| `Legal:PrivacyEmail` | The address for privacy requests | privacy@ your domain |
| `Legal:PrivacyEmails:QC` | The privacy address shown on the Québec site (its own domain); without it, the Québec site shows `Legal:PrivacyEmail` | confidentialite@complicequebec.ca |
| `Newsletter:MailingAddress` | The postal address shown on the pages and in every newsletter (CASL) | A street address or PO box |
| `Support:Email` | Where contact-form messages are sent (they are also stored in the database) | support@ your domain |
| `Legal:Reviewed` | Set to `true` after the lawyer's review; this hides the draft notice | `true` |

In development, set them with user-secrets. In production, set them as app settings.

## 4. What the app already does to match the texts

- **Deleting old data:** a daily job (`ops.Retention_Purge`) deletes:
  - sign-in codes 30 days after they expire;
  - sent or failed emails after 90 days;
  - newsletter sign-ups never confirmed after 30 days;
  - tool-email counters after 30 days;
  - contact-form messages after 1 year;
  - the app's error log (`ops.AppError`) 30 days after an error was last seen, matching the 30 days the privacy policy gives for logs.
- **Usage counts:** `ops.UsageDaily` counts events per day (tool results, accounts, adopted policies, signatures, subscriptions) with no person or business attached. Privacy §2 says so.
- **Email contents:** sign-in codes and tool results lose their body as soon as they are sent.
- **Data separation:** each business's data is separated in the database by row-level security.
- **Newsletter:** sign-up uses double opt-in and keeps a record of consent. Every email has an unsubscribe link and the one-click unsubscribe headers.
- **Sign-in page:** it states that continuing means accepting the terms and the privacy policy.
- **Employee import (roadmap #42):** the uploaded spreadsheet is read in memory and never stored; only the people the owner confirms are saved, with the same fields as the add form.
- **Report a problem (roadmap #43):** the contact form also keeps the page the person wrote from and, after a crash, a short reference code (`E-` plus 6 characters, derived from the error type and place, never from personal data). The privacy policy now lists both; they are deleted with the message after 1 year.
- **Name "Complice" (Director decision 2026-12-13):** before the public launch (R2), check that no registered Canadian trademark conflicts with "Complice" for software or compliance services (CIPO trademarks database). Nothing was searched yet; the French meaning "accomplice" was weighed and accepted. If there is a conflict, rename before launch.
- **Marketing and pilot recruiting (docs/marketing/acquisition-plan.md, 2026-12-13):** to check before any outreach is sent: CASL rules for the cold emails to accounting firms and the newsletter (personal/business relationship exemptions, s. 6(5); content of a commercial message, s. 6(2); penalties, s. 20); B2B phone calls and the National Do Not Call List rules; using names and images of pilot businesses in testimonials (Civil Code of Québec art. 36) and testimonials under the Competition Act; CPA ethics rules before any referral reward to accountants (#49); the OHSA s. 32.0.1 threshold quoted in the English pitch. All from memory (Clio); sources from the repo: ObligationsQuebec.sql, docs/marketing/videos.
