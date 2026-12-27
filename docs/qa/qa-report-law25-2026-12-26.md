# QA: Law 25 parts (guides, incident register, list of personal information requests), 2026-12-26

Code: worktree law25-requests at 278c28a. Database Complice_Dev14, app on https port 5414 (stopped at the end), Québec site at
quebec.dev.localhost:5414, mail to a temp folder. Chrome via Playwright: 390 px French, 1366 px English. Screenshots: `qa-law25-shots/`.
"On main" was decided by comparing code (the files named are identical on main), not by running a build of main.

0 blockers, 4 major, 6 minor, 6 polish.

## Major

### M1. During set-up, nothing in the app leads to the incident register (main; the request list has the same gap on the branch)
- Steps: sign up, set up a Québec business (10-19 people), open the dashboard. Look for where to note an email sent to the wrong person.
- Expected: a visible way in, from the dashboard, the menu or the personal information rule.
- Actual: the "Incidents de confidentialité (Loi 25)" card is hidden while "Démarrer en 4 étapes" shows. The menu has no entry. The rule
  page "Responsable de la protection des renseignements personnels" says a register is required but does not link to ours. The user guide names a
  card that is not on the screen. The only ways in: tap "Masquer cette liste", or type the address. The card appears on its own only once an incident
  needs action, which requires having found the page.
- Where: Pages/App/Index.cshtml:325 (register), :338 (requests, branch); Pages/App/Obligation.cshtml (no link).
- Screens: 12-dashboard-setup, 13-menu, 14-obligation-privacy.

### M2. Correcting an incident with a date mistake throws away everything typed (main)
- Steps: open a saved incident, choose "Oui" for serious risk, type reasons and measures, enter a Commission notice date earlier than the date learned, save.
- Expected: the form stays open with what was typed, as for a new incident and for the request list.
- Actual: error at the top, the entry closed, reasons, measures and risk answer all back to the old values.
- Where: Pages/App/Incidents.cshtml:9-22 (keeps the draft only when IncidentId is null) and :90-94 (saved values, details closed).
- Screen: 25-incident-correct-refused.

### M3. One tap deletes a register entry for good, no question asked (incidents: main; requests: branch)
- Steps: open an entry, tap "Supprimer cet incident", directly under "Enregistrer" on a phone.
- Expected: a confirmation, above all because the same page says to keep each incident at least 5 years.
- Actual: deleted at once, no undo. Same for a request, which also loses its due date.
- Where: Incidents.cshtml:99-102; PrivacyRequests.cshtml, form handler Delete.
- Screens: 24-incident-edit, 38-delete.

### M4. The French guides mark the Commission's French pages "(en anglais)" (main)
- Steps: open any of the four new guides in French, go to "Sources officielles".
- Actual: all 10 cai.gouv.qc.ca links across the four guides say "(en anglais)". The English guides correctly say "(in French)".
- Cause: GuideSource.EnglishOnly treats a link as English unless its address contains "/fr/" or "/fr-"; CAI addresses have neither.
- Where: src/Complice.Core/Guides/GuideLibrary.cs:17, shown by Pages/Guides/Detail.cshtml:87. By the same rule, other Québec guides with such
  addresses are affected (from code, not opened): the Law 25 guide's CAI link, and some quebec.ca, oqlf, cpmt, msss and CNESST PDF links.
- Screens: 02-*-fr.

## Minor

- m1 (main). To correct an incident you must open "Mettre à jour les dates", though it holds every field and the delete button.
  Incidents.cshtml:91, text CaseUpdate (SharedResource.fr.resx:4199). The request list's "Corriger ou supprimer cette demande" is clear.
- m2 (main and branch). After saving on a phone the page jumps to the entry; "Incident noté" / "Demande notée" is 630-710 px above the screen.
  In a long list nothing visible says it was saved. Incidents.cshtml.cs:67, PrivacyRequests.cshtml.cs AfterAsync. Screen 40.
- m3 (main). The weekly reminder never mentions an incident still to assess or notify; the dashboard counts it, the email lists requests only.
  Reminders/ReminderService.cs, DigestAsync.
- m4 (main and branch). A manager's dashboard invites them to keep both lists ("Notez chaque demande..."); the pages then say only the owner may.
  Index.cshtml:325, :338. Screens 50, 51.
- m5 (main). The register guide says "Complice comprend un registre des incidents", but its button "Voir la règle" opens a rule page that does not
  show or mention our register. The access request guide suggests keeping a list and does not say Complice has one (branch, once it ships).
  Guides/Content/quebec-confidentiality-incident-register.json, quebec-personal-information-access-request.json.
- m6 (branch). A request answered on day 31 then reads only "Réponse donnée le ... : acceptée": the list no longer shows it was late.
  PrivacyRequests.cshtml, default case of the status switch.

## Polish

- p1 (branch). On the 30th day it still says "Bientôt due", not "aujourd'hui".
- p2 (main and branch). A manager who posts a delete by hand is told the entry "n'est plus dans la liste", not "owner only". Nothing is deleted.
- p3 (main). A very large number of people (99999999999) is saved as blank without a word.
- p4 (main and branch). The export's README.txt names neither privacy-incidents nor privacy-requests. Account/BusinessExport.cs, Readme.
- p5 (main). An incident answered "Non" is coded to show in green "Aucun risque de préjudice sérieux", as if Complice had concluded it. "Selon votre
  évaluation" would be safer. Incidents.cshtml:86 (read in code, not seen on screen).
- p6 (main). Reminder: "les obligations en milieu de travail de Atelier Bouleau" (elision). SharedResource.fr.resx:1105.

## Recording the pay email: taps and hesitations (French, phone)

Counted from the screens as I drove them; no real owner was watched.
1. Dashboard: no way in. Hide the checklist (tap 1), scroll about 1,300 px, "Ouvrir le registre" (tap 2).
2. The form starts 1,250 px down, after the "Que faire en cas d'incident" steps, which are useful. 11 fields and the risk question, 4 required
   (date learned is prefilled), then "Noter l'incident" (tap 3, plus the fields).
3. Correct later: open the entry, change, save (2 taps plus the fields), if "Mettre à jour les dates" is understood.
Hesitations: no menu word for it; "Référence (sans nom)"; "Avis publics" asks for "Aucun" but accepts blank; the correction label.

## What works

- Guides: all four listed in both languages, all internal links answer 200, language switch opens the matching guide, no sideways scroll at 390 px.
- Dates: received 29 and 30 days ago = due soon, 31 = late. Future date, answer before receipt, answer without date and empty fields are refused
  with a clear message, and the request forms keep what was typed.
- Requests: answer, reopen, note only, correct, delete. Accents and HTML shown as text on the page and in the email. Text over the limit is cut, no error.
- Double-click saves once (both lists). Back after saving a request shows an empty form; no duplicate.
- Weekly email in French and English lists late and open requests for the owner; the manager's email leaves them out.
- Manager: sees no entry; posted save, answer and delete refused; their export holds only their own account. Another Québec business posting
  record id 1: refused. Ontario: request page and posts 404. Record contents were the same before and after these attempts.
- Ontario businesses can open the incident register by address, by design ("good practice" wording); no card on their dashboard.
- Export: privacy-incidents.csv and privacy-requests.csv present with the entries.
- Wording: I saw no promise of compliance. The request list says it does not judge an answer; the guides end with "information générale".

## Not tested

The scheduled weekly run (used the test button), real email delivery, real phones and Safari, an accountant working for a client, closing the business
and the purge, the outside source links and the video, screen readers. Correcting an incident and answering a request were done in French on the phone only.
The Complice_Dev14 database was left in place.

## Status (Director, 2026-12-26)

- Fixed on main, live with the January 3 deploy: the four majors (the privacy rule page leads to the register; a refused correction keeps what was
  typed; deleting an incident takes two steps; French government pages are no longer labelled "(en anglais)"), m1 and p5.
- With the request log, on its branch: the same two-step delete, m6, p1, and the wording from the legal checker.
- Kept for later: the card stays hidden during set-up (a new owner has four steps to do first; the rule page is the way in), m2, m3, m4, m5, p2, p3, p4, p6.
- Found by the legal checker the same day and fixed on main: Ontario businesses saw Québec's rules in the incident register.
- Screenshots stay out of Git.
