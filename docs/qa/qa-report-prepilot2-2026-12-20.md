# QA report: second pass before the pilots (2026-12-20)

QA tester, own worktree and database (`Complice_Dev7`, published with `db-publish.ps1`; checked first: no leftover
template versions, no businesses), app built to `%TEMP%\complice-qa7-build` and run on https://localhost:5407 (Québec
site: `quebec.dev.localhost:5407`), File email provider in a private mail folder, Playwright with Chrome. Port 7180 and
the database `Complice` untouched. Code at `0403b02`. Time box about 60 minutes.

Played as two brand-new owners, from the home page to the proof binder:

- **Québec, French, desktop (1366x768)**: a small convenience store (1-5 people), harassment policy **2026.5** adopted,
  two people added (Camille, French, existing staff; Jordan, English, first day today = new hire), sent, both signed on
  a **phone (390x844)** from the emailed link (Jordan through the new-hire pack). Then the adopted policy and the
  dashboard in English.
- **Ontario, English, phone (390x844)**: a small bakery, harassment policy adopted, two people (Sam, English, existing;
  Marie, French, new hire), sent, both signed on a phone. Then the adopted policy and the dashboard in French.

No HTTP errors, no console errors, no horizontal overflow at 390 px on any screen of either path. Sign-in email
arrived with the code and a link in both languages. Binder PDF made in under 1.5 s (QC 104 KB, 8 pages, both signatures
listed with the quiz and the email link; ON 75 KB). No Québec content on the Ontario site and no Ontario content on the
Québec site in the screens seen.

**Québec harassment policy 2026.5: adopting works, in both languages.** The new lines read well in French and English:
the right to be accompanied, the written information on sexual violence risks, secondary victimization, training by
May 27, 2028 then every 3 years. Version label "2026.5" shows on the form, the adopted page, the binder and the
signature. See M-02 and m-01 for what to fix around it.

## Status (Director, 2026-12-20 evening, laptop 2)

Fixed: M-01, M-02, m-02 (laptop 1); m-01 (the regulation is now the third official source of the Québec harassment
policy obligation), m-03 (training not yet recorded is a yellow "Training to record"; red only when one expired), m-04
(after a refused continue, a link opens the document in the same tab, then Back), p-01 ("program"), p-02 (sentence case).
Left for the next Québec harassment template version (January, with #118): p-03 (French sentence) and p-05
("(facultatif)" on the second person). p-04 stays as is (the page already tells the owner). m-04 still to try once on a
real iPhone with pop-ups blocked.

## Summary

| Severity | Count |
|---|---|
| Blocker | 0 |
| Major | 2 |
| Minor | 4 |
| Polish | 5 |

### Measure: home to first signed policy

| | Québec, FR, desktop | Ontario, EN, phone |
|---|---|---|
| Route | home → pricing → trial sign-in → code → terms → set-up (6 questions) → harassment policy form (opened by itself after set-up) → adopted page (add a person right there) → send | same; set-up has 7 questions and opens the **violence** policy first, I went to harassment from the policy list (+1 screen) |
| Owner screens | 10 | 11 |
| Owner clicks | 19 (6 set-up answers) | 20 (7 set-up answers) |
| Fields typed | 12 (email, code, business name, 4 policy blanks, 2 x name and email, 1 first day) | 14 (6 policy blanks, the second person is required in Ontario) |
| Employee, existing staff | 1 email link, 1 screen, 4 quiz answers + box + name + submit (6 clicks, 1 field) | 1 screen, 3 quiz answers (5 clicks, 1 field) |
| Employee, new hire | 3 screens (steps, rights step, policy), 8 clicks, 1 field | same |

Script time to "sent": 9 s (QC), 12 s (ON). With the quality loop's model (7 s a field, 2 s a click, 45 s for the
email code, reading at 200 words a minute) a person needs about 5-6 minutes of typing and clicking plus the time to
read the policy preview; in line with the 2026-12-18 timed pass. Nothing was added to the path since.

---

## Major

**M-01. After "Send to staff", the owner sees no confirmation where they are looking** (both provinces, both languages,
desktop and phone; [qc-sent.png](shots-prepilot2-2026-12-20/qc-sent.png), [on-sent.png](shots-prepilot2-2026-12-20/on-sent.png))
- Steps: adopt a policy, add two people, on the policy page click "Envoyer toutes les politiques non signées à votre
  personnel (2 personnes)" / "Send all unsigned policies to your staff (2 people)".
- Expected: a clear message at the top ("Signing links sent: 2") and the button changed or hidden.
- Happened: the page reloads at the top looking the same: the same button with "(2 personnes)" and "0 sur 2 a signé".
  The message "Liens de signature envoyés : 2." is at the very bottom, under the whole policy text (about 180 lines
  down). Emails were sent. On a phone the owner is likely to think nothing happened and press again (more emails to
  the staff).

**M-02. Québec quiz asks about a "second designated person" the policy does not have** (QC, FR and EN, phone)
- Steps: QC harassment policy, fill only the required blanks (one designated person; the "Deuxième personne désignée"
  box is optional), adopt, send, open the employee's link.
- Expected: quiz questions that match the adopted text.
- Happened: question 1 "La personne désignée pour recevoir les plaintes est visée par la situation. Que faites-vous?"
  has the right answer "S'adresser à la deuxième personne désignée", but the policy names only "Dominique Essai,
  Propriétaire". Same in English. A small business with one person in charge (the common case, and the owner is often
  that person) teaches its staff to go to someone who does not exist, and the policy says nothing about what to do
  when the only designated person is involved (the CNESST complaint is mentioned elsewhere). Either require a second
  person, ask the quiz question only when one is named, or add a fallback line (for example the CNESST recourse).

## Minor

**m-01. The 2026.5 lines on sexual violence cite no source for the new obligations** (QC, FR and EN, desktop)
- The adopted policy lists "Sources officielles : Loi sur les normes du travail, article 81.19 · CNESST : Politique…".
  The new lines (written information on sexual violence risks, training "au plus tard le 27 mai 2028, puis au moins
  tous les 3 ans", by "une personne capable d'identifier et d'analyser les risques") come from the new regulation,
  which is not in the source list on the form, the adopted page or the binder. For the legal checker: confirm the
  dates and add the regulation to the sources (CLAUDE.md: every legal statement cites an official source).

**m-02. Ontario accepts the same person as the "second person, if the first is the alleged harasser"** (ON, EN, phone)
- Steps: harassment policy, type the same name in "Who receives reports" and "Second person".
- Happened: adopted; the policy reads "report to Riley Test, Owner. If that person is the alleged harasser, report to
  Riley Test, Owner." Expected: a warning that the second person must be someone else.

**m-03. Ontario dashboard shows a red "Training needs attention: 2 missing" on day one** (ON, EN, phone;
[on-dashboard-after.png](shots-prepilot2-2026-12-20/on-dashboard-after.png))
- Right after adding two people, the first card is a red alarm, above the new hires and signatures that just
  succeeded. Likely correct (worker awareness training), but red on the first minute of a trial reads as "you are
  failing". Expected a yellow "to do" like the posters card, or a short "new staff: record their training" line.

**m-04. New-hire rights step cannot be skipped if the link opens nowhere** (QC, EN, phone)
- Steps: new hire opens the link, "Your rights at work" step; go to the continue address without opening the CNESST
  page (as a phone that blocks the new tab would).
- Happened: "The CNESST page has not opened yet. Tap 'Open the CNESST page, then continue'." in a loop. With a normal
  tap it works (the page opens in a new tab and the step completes). Worth a check on an iPhone with pop-ups blocked
  before the pilots: an employee stuck here cannot sign at all.

## Polish

- **p-01.** English footer and banner say "Pilot programme" (British); Canadian English uses "program", as the rest of
  the site does ("prevention program"). Both provinces, EN.
- **p-02.** Footer titles mix cases: "Privacy policy", "Terms of use" but "Information Security Policy", "Data Retention
  and Disposal Policy". Both provinces, EN.
- **p-03.** QC policy, French: "Une seule conduite grave peut aussi en être, si elle a un effet nocif continu." reads
  awkwardly; suggest "Une seule conduite grave peut aussi constituer du harcèlement si elle a un effet nocif continu."
  (for the Québec French editor).
- **p-04.** QC, English version of the adopted policy shows the job title in French ("Dominique Essai, Propriétaire")
  when the owner filled only French. The owner is told on the page ("Ajouter les réponses en anglais"); fine, but the
  box "Son poste" could offer the English for common titles (Propriétaire → Owner, Gestionnaire → Manager).
- **p-05.** QC: "Deuxième personne désignée, si la première est visée (nom)" is optional but not marked "(facultatif)"
  as "Poste (facultatif)" is on the staff form. Ties in with M-02.

## French wording check

Every French screen of the Québec path and the French screens of the Ontario path were read for gender-neutral wording:
"personne propriétaire", "du personnel", "membre du personnel", "une ou un collègue", "travailleuse ou travailleur"
(doublet only, never "travailleurs" alone), "avocate ou avocat". Nothing to report. No English left in the French
screens seen.

## Not covered this pass

Billing, accountants, subcontractors, posters with a photo, training records, the export ZIP and the calendar (covered
on 2026-12-17). The binder was read as text, not looked at as an image.
