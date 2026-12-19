# Quality loop (from 2026-12-16)

Owner request, Director plan: rounds of exactly two agents (a UI reviewer and a bug hunter) until the pilots, each round
simpler than the one before. Each round: the agents find and fix on their own branch; the Director merges both, runs the
unit tests, pushes (a green release check deploys), and records the round here.

Measured each round (new owner, phone, first policy signed without help): minutes, screens, clicks, fields typed.

| Round | Date | Minutes (ON / QC) | Screens | Clicks | Fields | Bugs fixed | UI changes | Notes |
|---|---|---|---|---|---|---|---|---|
| 0 (Sally's review) | 2026-12-16 | 8-9 / 10 (skimming) | 13 | 14 | 10 / 14 | 9 | 17 | baseline before her changes |
| 1 (UI reviewer) | 2026-12-16 | 10.1 / 11.5 before, 9.9 / 11.4 after (every instruction word read) | 13 | 12 | 9 / 11 | 2 (layout) | 5 + lawyer link | same path; shorter screens, see below |
| 1 (bug hunter) | 2026-12-16 | - | - | - | - | 5 (3 major, 2 minor; one of the major is the unit test deadlock) | 0 | report: qa-report-loop-round1-2026-12-16.md; 3 full unit runs clean, every browser path passed; the UI reviewer's line is separate |
| 2 (UI reviewer) | 2026-12-16 | 10.7 / 12.3 before, 9.4 / 10.8 after (policy text left out, see below) | 13 → 10 | 12 → 9 | 9 / 11 | 0 | 5 (email first, welcome email link, 3 path cuts) | the path itself is shorter; same measure in all four province-language pairs |
| 2 (bug hunter) | 2026-12-16 | - | - | - | - | 5 (3 major, 2 minor) + 1 looks | 0 | report: qa-report-loop-round2-2026-12-16.md; first the two owner reports (empty signature lines in the Québec harassment policy, drawn as signed or to come, text unchanged; nothing said that adding a person emails nothing), the outbox claim robust to a deploy, Eastern date in the holiday pay tools, CSV export guard, binder column gap |
| 3 (UI reviewer) | 2026-12-16 | 9.5 / 10.9 before, 7.8 / 9.1 after (same measure as round 2) | 10 → 8 | 9 → 7 | 9 / 11 | 1 (admin width) | 10 (pilot certificate, no Complice on paper, paper sizes, errors, screen readers, subcontractors, 2 path cuts, business name in the header) | keyboard-only path clean; owner rule checked on every printed document |
| 3 (bug hunter) | 2026-12-16 | - | - | - | - | 5 (3 major, 2 minor) | 0 | report: qa-report-loop-round3-2026-12-16.md; double clicks on Send for signature (two emails, first link ended, or "Sent to 0 people"), Add (person twice) and Adopt (two adoptions, round 2 leftover); 19 worker records robust to a deploy; « a expiré le » in the final subcontractor notice; 2 full unit runs and 74 browser paths passed |
| 5 (developer, leftovers) | 2026-12-16 | - | - | - | - | 6 | 1 (accountant's header width) | round 3's "seen, not fixed" and the Director's list: an own policy with `{{business_name}}` keeps the name it was adopted and signed with (OwnPolicy_Save stores it in ValuesJson, as templates do), so a rename never changes the signed text or its certificate; a double click on the subcontractor page adds the subcontractor or document once (ShownTicks, an application lock, the second copy of the file deleted); a form sent to no handler answers 404 with the error page (MissingHandler filter), not a 500; the accountant's French menu is one row at 1280 px with their own business name (header full width from 1200 px when Clients is shown); "Complice" left out of the binder's "link shown" wording, the certificate's template version and sign-off sheet note, and the binder and poster pack PDF creator (what Complice recorded still names it); own policy drafts in the business data export (own-policy-drafts.csv and their PDFs). Tests: `QualityRound5Tests` (6), 3 browser paths "Quality round 5: ..." |
| pre-pilot fixes A (developer) | 2026-12-17 | - | - | - | - | 6 (2 major, 4 minor) | 0 | from qa-report-prepilot-2026-12-17.md. M-01: the 24-hour rule skips a person only when the email would be the same: a policy adopted (or adopted again) after their last email starts them checked (PendingSignature_ByPerson.NewestPolicyUtc); the double-click guard is unchanged; nothing sent is a neutral note naming who was skipped and why, never a green "Sent to 0 people". M-02: no double period after a name or answer ending with "." wherever the text has "{{field}}." (TemplateRenderer) and in every use of "{0}." in interface texts and emails (TextFormat, per use). m-01: a one-line answer starting with "- " is a list item (screen, signed text, PDF; its signed text and fingerprint are unchanged). m-02: neutral French (« Date d'adoption », « Signature enregistrée le », « Adoption enregistrée », « Adopter ce document »). m-04: a title typed in English only reads « responsable » in French text, and the form says the French title is missing. m-07: "Eastern time" in English proofs. No template text changed, so no new template version; the renderer changes re-render earlier adoptions (only test data before the pilots). Tests: `PrePilotFixesATests` (29); browser path "Pre-pilot fixes A: a policy adopted later the same day is sent to everyone (Québec, French)"; the home page check of "Policies list shows the adopted version" follows the legal checker's wording of 2026-12-17 |
| pre-pilot fixes B (developer) | 2026-12-17 | - | - | - | - | 4 minor (m-05, m-06, m-08, m-09) | 12 polish + videos 02 and 03 | from qa-report-prepilot-2026-12-17.md: "Send for signature" on a new hire's page sends at once (same plan rule and double-click guard as Signatures by person) and answers next to the button; subcontractor document expiry dates in the calendar page, .ics and feed, and the weekly reminder; after a rename with policies in force, one note (with the saved message, then once on the policies page): adopted policies keep the name they were signed with, adopt again to use the new one, nothing changed automatically; own PDF policies: "(1 page)", the signed file offered as "(PDF)" not ".txt", "adopted by" the key people's signer kept at adoption (OwnPolicy_Save and OwnPolicyDraft_AdoptAll) instead of the login email. Polish PP-01 to PP-10, PP-12, PP-14 (PP-11 not reproduced: every title field is required in every template version; PP-13 and PP-15 left to the legal checker). Videos 02 and 03 on the Québec harassment policy guide, video 01 stays the overview. Tests: `PrePilotFixesBTests` (8), `VideoTests` (+1); browser path "QA pre-pilot: subcontractor expiry dates..." and checks added to 4 existing paths; 1465 unit tests and 82 browser paths passed |
| pre-pilot fixes C (developer) | 2026-12-17 | - | - | - | - | 2 leftovers (page plurals) | 4 wording items | the legal checker's verdicts of 2026-12-17 (docs/legal-review.md, "QA wording items"): template versions 2026.4 of all 9 templates without the source note inside the policy text (m-03; QC English keeps "Unofficial English translation…"; a "Reference:" line only for ESA 21.1.2, ESA 41.1.1 and P-39.1 3.1-3.2); the provenance on the owner's screen (_TemplateNotice: official model linked, or "no government model" with the version date and sources) and in the binder under each adopted template (TemplateProvenance); second person hint in the checker's words, optional in Québec (Director decision) with "?? " template lines left out when empty; accountant handover names "practice (email)", invitation and accountant plan texts "keep track of HR obligations" (m-10); Ontario new-hire email without legal statement (PP-15). Leftovers of fixes B: "1 page" in contract emails, pages and certificates (binder and proof PDFs for own PDF policies were already right); PP-11 checked in the running app, not real (both job titles follow the same one-of rule), now checked by a browser path. law-change check no longer fails a published version for newer ones. Tests: `PrePilotFixesCTests` (13), `GovernmentModelTests` updated (2026.3 pinned); browser path "Pre-pilot fixes C: …" and checks in "Adopt the harassment policy"; 1507 unit tests and 84 browser paths passed |
| 6 (user guide) | 2026-12-17 | - | - | - | - | 1 (a stray "${N}" in the French subcontractor note) | 17 guide pages checked, 1 added | customer education: every user guide page compared with the screens in both provinces and languages (Complice_Dev6). Steps changed: set-up (Continue opens the first policy; Business profile in the Account menu), dashboard (Choose a policy opens the first policy; the list goes away when done; boxes, binder and reminder only after set-up; See who has not signed opens Signatures by person; obligation names only during set-up), staff (one form: name, email, optional job title, language, first day of work; adding emails nothing, then Send for signature; the new hire page sends too; import steps renumbered), policy (the first policy opens after set-up; Add and send to sign on the adopted policy; version 2026.4), signatures (first person added and sent in one step from the adopted policy, Signatures in the menu), staff without email (Signatures in the menu), reminders, binder and close (Account, then My account; Documents, then Proof binder; the closing email link downloads a copy), subcontractors (Documents, then Subcontractors; the document form opens after adding; expiry only when the document has one), plan (the box is ticked before choosing monthly or yearly). New page "Record your posters" / « Noter vos affiches » (the Posters page had none; its Help button opened the contents). Screenshots: all 104 retaken on fresh test businesses (4 province-language pairs x 26, contracts included), sizes as before (2.4 MB in all); new "adopted" (add and send on the adopted policy) and "posters"; the plan page shown with Stripe set up (a placeholder key, nothing bought). Scripts: tools/browser/guide-shots.mjs now takes every picture but the contracts one (was 8 of 24), with the terms step, the new staff form, the first policy after set-up, and an optional folder of page texts to compare; guide-shots-contracts.mjs accepts the terms. Tests: UserGuideTests (posters and team help paths), browser path "User guide from the Help button" checks the posters page; 1507 unit tests passed (1 French typography failure fixed and rerun) |
| 7 (developer) | 2026-12-17 | - | - | - | - | 2 (owner report: own policy covering an obligation still shown as "required" and "Start here"; contract "Uploaded ... by —") | 1 (covered card) | tenant.Policy_List returns CoveredByOwnPolicyId and its title: an own policy in force (not removed) whose ObligationCode is the template's. The policies page card then shows, in grey, "Covered by your own policy “…”" (link to it) and "You said your own policy covers this. We do not check its content." instead of "May apply", is never "Start here" (also the set-up and checklist redirect), sorts after the uncovered required ones, and offers "Use our template instead" as a secondary button; same line on the one-time purchase list and the obligation page. Removing the own policy brings "required" back; an own policy without an obligation covers nothing. The rule moved to Core (PolicyList.Ordered / StartHere). Dashboard: the signatures tile counted every template of the province as adopted; it now counts templates adopted plus own policies. Checked, unchanged: the obligations list, progress, checklist step and weekly reminder already count the obligation done when the own policy is saved (ObligationEvidence); the binder, Send for signature and new-hire pack use the policies in force (own included); the accountant views show no policy status. Contract page: "by …" left out when the uploader has no name (no dash). Tests: `QualityRound7OwnPolicyTests` (13), 2 source checks updated; browser path "Quality round 7: an own harassment policy covers our template on the policies page"; 1526 unit tests and 86 browser paths passed |
| 8 (Director) | 2026-12-18 | - | - | - | - | 2 (round 7 leftover: removing an own policy left its obligation done; own policy notes shown in English on a French page) | 1 (user guide note) | tenant.OwnPolicy_Remove: when the removed policy was the reason its obligation is done (latest evidence "Own policy: ...") and no template of that obligation is in force and no other own policy covers it, a "not done" row "Own policy removed: {title}" is added (insert-only), so the obligation is back to do; an obligation marked done by hand since, or covered by our template or another own policy, stays done. The remove box says so. The binder and the obligation history show "Own policy: ..." and "Own policy removed: ..." in the page's language (AdoptionNote). User guide, Adopt a policy: note 5 explains the covered card and what removing does. Tests: `QualityRound8OwnPolicyRemoveTests` (11); the round 7 browser path checks the obligation history in English and French |
| timed test (QA) | 2026-12-18 | 8.1 (desktop) / 9.5 (phone), round 3 formula | 8 | 7 | 7 / 9 | 0 | 0 | report: qa-report-timed-2026-12-18.md; test only, nothing fixed. Counts are scripted, minutes are estimates. To the first signature with the 2026-12-15 formula: 4.1 min (ON EN, desktop, 8 employees), 4.9 (QC FR, phone, 6 employees). Same scope as 12-15 (3 employees): 19 to 21 taps (was 26 to 27), 4.6 to 4.9 min (was 5.3 to 5.4). 0 blocker, 1 major (after adding several people, Send for signature reaches the last one only and the message does not say so), 3 minor, 3 polish |
| 9 (Director) | 2026-12-18 | - | - | - | - | 2 (QT18-01 major, QT18-02 minor) | 2 (one send button for everyone waiting, link to add employees) | from qa-report-timed-2026-12-18.md. After adding several people one by one, the added message's button sent to the last one only. It now sends to everyone added recently who still waits (`PersonToSign.StillWaiting`), says how many, names them and offers "Choose who". The message after a send links to "Add employees". Left for later: QT18-03 to QT18-07. Tests: `QualityRound9SendTests` (3) and the browser path "Quality round 9" |
| 10 (developer) | 2026-12-18 | - | - | - | - | 2 minor (QT18-03, QT18-04) | 3 polish (QT18-05 to QT18-07) | from qa-report-timed-2026-12-18.md. QT18-03: the dashboard's "See who has not signed" opens the plain list `/{lang}/app/unsigned` (it links to sending); with everyone signed, "See the list" still opens Signatures; user guide step updated. QT18-04: "Same person as above" / « Même personne que ci-dessus » at "Adopted by (name)" copies the name and job title typed for the complaints person (both languages) on every form where that person comes first: Québec harassment, Ontario harassment, violence, disconnecting and monitoring (`SamePersonAsAbove`, from the key person roles); page.js copies in place, without JavaScript the button posts a preview that copies on the server. QT18-05 (what was left of QT-07): the 24-hour rule said once, above the list, only when it leaves someone unchecked; the French per-person note is « lien envoyé par courriel le … », like the English; under the button only the 30-day link note. QT18-06: with no box ticked "Send to the people ticked" is a secondary button, page.js makes it the main one as soon as a box is ticked. QT18-07: the Ontario home and pilot pages offer "The harassment policy as adopted (PDF)" first, made by make-samples.ps1 for Sample Hardware Ltd. (the PDF title no longer carries the site name); the Ontario certificate and binder were made again in the same run. Tests: `QualityRound10Tests` (7), 3 source checks updated; browser path "Quality round 10: ..." and the QT-03 path. Resumed by the Director the same evening: Enter in the policy form opens the preview again (the new button had become the form's first one, so Enter would have copied over the signer); the test business tests run alone (deadlocks with parallel tests). 1600 unit tests passed four times in a row; all 90 browser paths passed, this one after its no-JavaScript step was changed to the keyboard |

### Round 1, UI reviewer (2026-12-16)

Measured with `tools/browser/ui-measure.mjs` on `Complice_Dev5` (390 px phone, Playwright, no real person timed): home →
trial → email → code → terms → questions → dashboard → policies → first policy form → adopt → employees → add one
person → signatures → send; the employee signs on the phone. Owner: 13 screens, 12 clicks, 9 fields (ON) / 11 (QC),
8 / 7 choices, in all four province-language pairs, before and after. Estimate model: every instruction word at 200 words
a minute (the policy text excluded), 7 s a field, 2 s a click or choice, 45 s for the email code: ON EN 10.1 → 9.9 min,
ON FR 11.3 → 11.1, QC FR 11.5 → 11.4, QC EN 10.8 → 10.6. Employee: 2 screens, 1 tap, 4-5 answers, 1 box, 1 name
(the Québec policy alone is 14.8 phone screens). The gains are in screen length, not in the path: the set-up dashboard
2.9 → 2.1 phone screens (ON EN), the dashboard after set-up 830 → 554 words and 5.8 → 4.7 phone screens (ON FR),
846 → 528 words and 5.7 → 4.6 (QC FR). The adopted policy page no longer overflows the phone (it did in all four).

Changes made:
1. Dashboard during set-up: no poster warning and no three tiles (obligations, next review, signatures) under the
   checklist; they repeated its steps. Shown once the checklist is done.
2. Dashboard obligation list: no summary paragraph per obligation (it is the first line of the obligation's page);
   status, dates and "why it is listed" with its official source stay.
3. Policies list: no grey "Not adopted" badge on each card; the button already says "Fill in and adopt".
4. Signatures: the back link always goes to the dashboard (it said "← Policies" from anywhere), and after a send the
   message says "Each signature will show here and on the dashboard." / « Chaque signature s'affichera ici et au
   tableau de bord. »
5. Signing page (employee): the filled-in blanks are no longer tinted; the person reads a finished document.
Layout fixes: the optional "How did you hear about Complice?" list made the adopted policy page wider than a 390 px
phone; each checklist step's mark sat alone on a line above its text on a phone.
Lawyer link: Québec site only, « Besoin d'une avocate ou d'un avocat? » / "Need a lawyer?" to the Barreau du Québec
referral services (read 2026-12-16), in the footer, next to the "not a law firm" notice on the home and pricing pages,
and under "When to see a lawyer" on the help page. Ontario: the Law Society of Ontario page refused automated reading
(403), so no new link (docs/legal-review.md).
Signed-in desktop menu with icons: no. At 1280 px in French the icons push the row to two lines (Segoe UI and the
wider DejaVu Sans alike); text only stays on one row; the icons stay in the phone menu and the drop-down lists.
Kept: every required notice (no guarantee, not a law firm, information not advice, official sources).

### Round 2, UI reviewer (2026-12-16)

Same measure (`tools/browser/ui-measure.mjs`, `Complice_Dev5`, 390 px phone), now also counting the words of the policy
text itself so the estimate leaves them out (the policy is read once, whatever the path). Estimate: instruction words at
200 a minute, 7 s a field, 2 s a click or choice, 45 s for the email code. Before → after: ON EN 10.7 → 9.4 min, ON FR
12.0 → 10.5, QC FR 12.3 → 10.8, QC EN 11.4 → 10.2. Owner: 13 → 10 screens and 12 → 9 clicks in all four pairs; fields
9 (ON) / 11 (QC) and choices 8 / 7 unchanged; phone screens ON EN 25.8 → 21.8, QC FR 37.0 → 32.5. Employee unchanged:
2 screens, 1 tap. The new path: home → trial → email → code → terms → questions → dashboard → first policy form →
adopted (add the first person here) → added (Send for signature) → sent. (Round 1's minutes were counted a little
differently; compare within a round.)

Changes made:
1. Email first (Director decision 2026-12-16). The email box says "Email" / « Courriel » (not "optional") with "Their
   signing link is sent here. No email? Leave it blank: they can sign with a QR code or on paper." The staff page intro
   says the link comes by email, then "No email? A QR code or paper works too." Paper is a small secondary path:
   "No email? Sign by text message, QR code or paper" under each name, "No email? Print one sign-off sheet for everyone
   who has not signed" as a grey link; the long note about it is gone. Someone without an address: their page and
   "Signatures by person" first offer to add one (the name opens their page). The paper path works as before. Nothing
   asks for a personal address.
2. Trial welcome and day-7 emails (both languages): "Send a policy to sign" opens "Signatures by person" (it opened the
   policies list); "Adopt your first policy" opens that policy's form.
3. The checklist's "Choose a policy" opens the "Start here" policy's form directly (`/app/policies?start=true`; once a
   policy is adopted the same address is the list). One screen and one click less.
4. After adopting with no staff, the first person is added right on the policy page (name, email, language), with a
   link to the staff page for more people, a new hire or a list. Two screens and two clicks less.
5. Right after adding someone with an email address and something to sign, "Send for signature" sends to them at once
   (the same send as "Signatures by person", one person, with its double-click guard), instead of opening that page
   to send from. One screen and one click less. Also for a new hire (their pack).
Looked at, left as is: the employee's signing email (short, both languages) and the QC policy form's six
required blanks (legal content, not the reviewer's call).
Tests: `QualityRound2Tests` (6); browser path "Quality loop round 2: checklist, policy, first person and send in four
screens" (Québec, French) and the existing paths updated (adopted page, new hire send, Léa's pack).

### Round 3, UI reviewer (2026-12-16)

Same measure (`tools/browser/ui-measure.mjs`, `Complice_Dev5`, 390 px phone; instruction words at 200 a minute, the
policy text left out, 7 s a field, 2 s a click or choice, 45 s for the email code). Before → after: ON EN 9.5 → 7.8 min,
ON FR 10.6 → 8.7, QC FR 10.9 → 9.1, QC EN 10.2 → 8.6. Owner: 10 → 8 screens and 9 → 7 clicks in all four pairs; fields
9 (ON) / 11 (QC) and choices 8 / 7 unchanged; phone screens ON EN 21.9 → 17.8, QC FR 32.7 → 28.1. Employee unchanged:
2 screens, 1 tap. The path: home → trial → email → code → terms → questions → first policy form → adopted (add the
first person and send) → sent. Keyboard only (Tab, arrows, Space, Enter, typing; a copy of ui-measure, not kept), ON EN
and QC FR: every step reachable with a visible focus ring, the employee signs; nothing to fix.

Changes made:
1. Pilot page (both sites, both languages): "At the end of the 4 weeks" starts with the thank-you certificate in the
   words of docs/marketing/pilot-terms.md: 3 more months free after the end-of-pilot call, no card, no commitment, not
   exchangeable for money.
2. Owner rule (no "Complice" in what the business adopts, prints or gives), checked on the printed policy, sign-off
   sheets, binder, complaint form, signature certificate and contract copy. Fixed: the notice under each adopted
   template ("Template provided by Complice…" → "Template provided for information…"), the own-policy note, the
   complaint form footer, the binder footer, subcontractor and contract notes, the binder file name
   (`binder-{date}.pdf`), and the obligation note "Complice template v2026.3", printed in English even in the French
   binder, now "Template version 2026.3" / « Version 2026.3 du modèle » (binder and history; old rows too). Kept: the
   certificate, receipt and contract certificate page name the recording system (proof pages).
3. Paper: nothing under 8 pt on the binder, certificate or receipt and the contract certificate page (footers 7 → 8 pt,
   fingerprint 7.5 → 8), the signed text and the facts on the certificate 9 → 10 pt, a darker grey (Grey.Darken2).
4. Error messages that did not say what to do now do: a date in the future, a file over 5 MB, a case or incident not
   found, a closing name that does not match (account and accountant), a logo too large or of the wrong type.
5. Screen readers: each quiz question on the signing page is a group named by its prompt (and reads a wrong answer's
   explanation); each policy box reads its hint and its error and says when it is wrong (`aria-invalid`).
6. Subcontractors (one subcontractor): right after adding, its province's document form is open (one click less); the
   two "add" links look like buttons; "Add another document" shows only the chosen kind's note (363 → 298 words with
   both forms open, QC FR) and the name box only for "Other document", where the browser asks for it.
7. Admin page: a long unbroken value (an exception type) made it 472 px wide; the cards now wrap it: 360 px.
8. Path cut 1: the set-up questions open the "Start here" policy's form, with "Your business is set up. First step: fill
   in and adopt this policy. Your list of rules is on the dashboard." (link). Not for an accountant's client or staff in
   another province (the dashboard explains). One screen, one click and about 200 words less.
9. Path cut 2: on the adopted policy, "Add and send to sign" adds the first person and emails their link at once (the
   "Signatures by person" send, with its double-click guard), then shows "Signatures by person". With the email box
   empty it says "Add" and sends nothing. Free plan: "Add" only, as before. One screen and one click less.
10. Owner report (Director decision during the round): the signed-in header names the business on every app page (the
    Account button's label from 1200 px, at most 7rem with an ellipsis (10rem from 1440 px), so the French row stays one row at 1280 px with
    the wide font; a muted line under the header on a phone, cut with an ellipsis, 360 px wide). "Business profile" /
    « Profil de l'entreprise » is the Account menu's first item (the phone menu is the same list), the profile page has
    that title, and saving goes back to the page it was opened from with "Your business profile is saved.". An
    accountant on a client keeps the client bar only.
Looked at, left as is: the terms screen (Director decision of the day), the plan-required messages (shown on the
billing page, which is the next step), the home page.
Tests: `QualityRound3Tests` (11, one builds a binder and reads its PDF); browser path "Quality loop round 3: set-up opens
the first policy, add and send in one step" (Ontario, English, with the printed policy and sign-off sheet), the pilot,
admin (360 px) and subcontractor paths extended, "Owner report: the header names the business and opens its
profile" (Ontario English and Québec French), the accountant path checks no name beside the client bar, the round 2 path and `setUpBusiness` updated.
