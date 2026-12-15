# QA timed scenario: a new hire's first day, 2026-12-15

QA tester. I played a busy owner on a desktop and a new employee on a phone, with no instructions. I did not open the
user guide or the "?" help before trying a task. Steps 1 to 3 were run for a Québec business in French on the Québec
site and for an Ontario business in English on the Ontario site. Step 2 was also run once in the other language of
each site. I then ran the 3 variants.

- **Build tested:** `d5ecb33` (main), built to `%TEMP%\complice-qa-build7`.
- **Database:** `Complice_Dev7`. All test data was deleted afterwards (0 businesses, 0 users and 0 outbox rows left).
- **App:** https://localhost:7377 (Ontario) and https://quebec.dev.localhost:7377 (Québec), Development, file email
  provider writing to a private scratch folder. The app on port 7180 was not touched.
- **Browser:** Playwright with Edge (`channel: 'msedge'`). Owner: 1280 x 800. Employee: 390 x 844, touch, mobile.
- **Starting point:** each business had 2 adopted policies and 2 staff who had already been emailed them. Québec: the
  psychological harassment policy and the health and safety action plan. Ontario: the health and safety policy and the
  workplace violence policy. The new hire starts next Monday, 2026-12-21.
- **Screenshots:** [shots-new-hire-2026-12-15/](shots-new-hire-2026-12-15/) (test data only).
- **Not tested:** real email delivery (the From name and Reply-To may differ with Azure Communication Services),
  text messages, real QR scanning, and printing.

## How the numbers were measured

The script that drove the browser counted every tap, field, page load and screen scrolled. I took the shortest path a
first-time owner would see on screen. For the employee, the count starts with the tap on the link in the email.
Hands-on time uses the same estimate as the earlier timed report: 3 s per tap, 4 s per field plus 0.35 s per
character, 5 s per new page, and 2 s per screen scrolled. It **does not include reading**. For the employee I give
reading time separately, at 200 words a minute. A **hesitation** is a moment where a first-time user cannot tell what
to do next, or what just happened. I judged each one from the screen, and each is listed.

## Summary

| Side | Run | Taps | Fields (chars) | Pages | Screens scrolled | Hands-on (no reading) | Reading | Realistic total | Hesitations |
|---|---|---|---|---|---|---|---|---|---|
| 1. Owner, desktop | Québec, FR | 9 | 3 (46) | 5 | 0 | 80 s | – | about 2 min | 4 |
| 1. Owner, desktop | Ontario, EN | 9 | 3 (47) | 5 | 0 | 80 s | – | about 2 min | 4 |
| 2. Employee, phone | Québec site, FR (1 wrong quiz answer) | 12 | 0 | 4 | 11 + 7 to find the error | 78 s | 1,218 words, 6 min | about 7.5 min | 6 |
| 2. Employee, phone | Québec site, EN (1 wrong quiz answer) | 12 | 0 | 4 | 9 + 6 to find the error | 74 s | 1,042 words, 5 min | about 6.5 min | 6 |
| 2. Employee, phone | Ontario site, EN (1 wrong quiz answer) | 14 | 0 | 4 | 6 + 2 to find the error | 74 s | 509 words, 2.5 min | about 4 min | 6 |
| 2. Employee, phone | Ontario site, FR (no wrong answer) | 12 | 0 | 3 | 7 | 65 s | 620 words, 3 min | about 4 min | 5 |
| 3. Owner after, desktop | Québec, FR | 2 | 0 | 2 | 0 | 16 s | – | under 30 s | 1 |
| 3. Owner after, desktop | Ontario, EN | 4 | 0 | 3 | 0 | 27 s | – | under 45 s | 1 |

The app's own time was short: under 40 s for every run, including waiting for the email.

**Every task worked the first time, without help, in both provinces and both languages.** No step blocked. The
pack email arrived in the person's language. The link opened the right policies, and the progress showed "Politique
1 sur 2". The quiz explains a wrong answer and keeps the other answers. The last screen says it is all signed and
offers a PDF receipt. The certificate is a clear, complete 3-page PDF. Most of the friction is in three places: what
happens after a wrong quiz answer on a phone (NH-01), sending the pack twice (NH-02), and the owner choosing between
two "send" actions right after adding the person (NH-06).

### What the employee understood at each moment

| Moment | Understood? | What they see |
|---|---|---|
| What this is | **Partly** | The email is clear: "Bienvenue chez … : documents pour vos premiers jours". The page it opens is titled only "Lire et signer", with no welcome and no mention of the quiz or how long it takes. The rights link (CNESST or Ontario poster) is only in the email, never on the page (NH-13). |
| Who sent it | **Partly** | The business name is in the email body and in grey text under the Complice logo. The email comes from `no-reply@…` with no business name as the sender and no reply address. The owner's name never appears outside the policy text (NH-07). |
| How many steps are left | **Yes, for policies** | "Politique 1 sur 2", with a list of the policies. The quiz comes as a surprise after 3 to 8 screens of text. On policy 2 the progress block is squeezed into a narrow column (NH-14). |
| That they are done | **Yes** | "Tout est signé (2 politiques). Merci, Noémie Côté." with the date and time of each signature. |
| That they can get a receipt | **Yes, with a contradiction** | The "Télécharger votre reçu (PDF)" button is clear. The sentence just above it says "Demandez une copie à … si vous le souhaitez" (NH-15). |

## Step 1. Owner adds a new hire and sends the pack (desktop)

Path: dashboard → **Menu** → **Personnel / Staff** → "Vient d'être embauchée / new hire" → name, email, first day →
**Ajouter / Add** → "Ouvrir sa fiche / Open their page" (a link inside the confirmation) → **Envoyer la trousse /
Email the pack** → "Trousse envoyée." / "Pack sent. The poster is marked as given today."

The 4 hesitations, in both provinces:
1. The dashboard has no way into the staff list or to add a new hire. At 1280 px the navigation is folded into a
   "Menu" button, so the owner has to think of opening it first (NH-09,
   [menu](shots-new-hire-2026-12-15/nh-qc-owner-01-menu.webp)).
2. On the staff page the biggest thing is the orange "Envoyer toutes les politiques non signées à votre personnel"
   button, above the add form ([staff page](shots-new-hire-2026-12-15/nh-qc-owner-02-personnel.webp)).
3. The add form starts on "Travaille déjà ici / Already working here", so the owner has to notice the choice (NH-10).
4. After adding, the next step is a small link inside the green message, while the biggest button still says "Send
   all unsigned policies (3 people)" (NH-06, [after adding](shots-new-hire-2026-12-15/nh-qc-owner-02-added.webp)).

What worked: the language box was already on French on the Québec site. The person's page clearly explains the
"Trousse d'accueil / New-hire pack" and what it holds. The button changes to "Renvoyer la trousse / Resend" after
sending, and the page shows "trousse envoyée le 15 décembre 2026"
([person page](shots-new-hire-2026-12-15/nh-qc-owner-03-person-page.webp),
[sent](shots-new-hire-2026-12-15/nh-qc-owner-04-pack-sent.webp)).

## Step 2. New employee signs everything on a phone

Path: tap "Lire et signer" in the email → policy 1 (7 to 8 screens in Québec, 3 to 4 in Ontario) → 3 or 4 quiz
questions → tick "J'ai lu et compris" → the name is **already filled in** → "Signer et continuer" → policy 2 → "Signer"
→ "Tout est signé" → "Télécharger votre reçu (PDF)".

The hesitations (6 with a wrong answer, 5 without):
1. The landing page reads "Lire et signer" under the Complice logo, after an email that said "Bienvenue". It is not
   obvious that this is the welcome pack, or who Complice is
   ([landing](shots-new-hire-2026-12-15/nh-qc-emp-fr-01-landing.webp)).
2. The quiz appears without warning at the end of a long policy
   ([quiz](shots-new-hire-2026-12-15/nh-qc-emp-fr-01-quiz.webp)).
3. "Tapez votre nom complet pour signer" already holds their name: do they have to type it? (NH-05,
   [sign button](shots-new-hire-2026-12-15/nh-qc-emp-fr-01-sign-button.webp)).
4. Wrong answer: the page reloads **at the top** of policy 1, with no message in view (NH-01).
5. Policy 2 opens with "Télécharger votre reçu (PDF)" above the progress, and "Signée : …" squeezed into a column about
   10 lines tall: should they download now? (NH-14, [policy 2](shots-new-hire-2026-12-15/nh-qc-emp-fr-02-policy-2-top.webp)).
6. The last screen says to ask the employer for a copy, just above the receipt button (NH-15,
   [done](shots-new-hire-2026-12-15/nh-qc-emp-fr-09-done.webp)).

What worked: the page is never wider than the phone. The wrong-answer message says where the policy explains it
("Voir « Personnes désignées »…") and keeps every other answer, the tick and the name. "Signer et continuer" and then
"Signer" make the last policy clear. The receipt is a real PDF (75 to 86 KB), with its date in the file name.

## Step 3. Owner checks the new hire finished, and gets a certificate (desktop)

- **Québec:** the dashboard has a "Nouvelles embauches : étapes à terminer" block. It lists the new hire with only the
  health and safety step, not whether she signed. Tapping her name opens her page, which shows "Politiques signées :
  2 sur 2", each with "Signature reçue", the date and time, the quiz and the email used, then "Certificat (PDF)".
  **2 taps.**
- **Ontario:** sending the pack marked the poster as given, so the dashboard has **no new-hire block at all**. Menu →
  Staff → "2 of 2 policies signed" → "Certificate (PDF)". **4 taps**
  ([staff list](shots-new-hire-2026-12-15/nh-on-after-02-staff-list.webp)).
- In both cases the owner got no email when the person finished (NH-08).
- The certificate is excellent: business, person, typed name, version, adoption date, time in Toronto and UTC, method,
  IP, browser, SHA-256, journal entry, how to check it, the quiz answers, and the exact text attached.

## Variants

**No email address.** The pack button is replaced by "Pas d'adresse courriel : montrez-lui un lien ou un code QR … ou
imprimez les politiques avec une seule feuille de signature", with "Afficher un lien et un code QR (2 politiques)" and
"Imprimer les politiques et une feuille de signature"
([Québec](shots-new-hire-2026-12-15/nh-qc-noemail-04-no-send-button.webp),
[link and QR](shots-new-hire-2026-12-15/nh-qc-noemail-05-link-qr.webp)). An owner finds this without help. The gaps:
the link, the QR code and the printed set hold **only the policies**. The rights information (CNESST page, or the
Ontario employment standards poster) is not part of them. In Ontario the page still says "The pack email includes it"
(NH-03, [Ontario](shots-new-hire-2026-12-15/nh-on-noemail-04-no-send-button.webp)). The confirmation after adding
the person also says "avec la trousse d'accueil à envoyer", which is not possible here. The link box says "Il
fonctionne une fois", but the same link opened again the next day and continued at policy 2 (NH-17).

**Stops halfway and reopens the same link the next day.** It works. I signed policy 1, closed the browser, and opened
the same link in a new session. It went straight to "Policy 2 of 2", with policy 1 marked "Signed" in the list
([reopened](shots-new-hire-2026-12-15/nh-on-half-10-reopen-next-day.webp)). This held for the emailed link and for
the QR link. A small gap: the "receipt so far" link shown right after the first signature is gone when the page is
reopened, and nothing says "welcome back".

**Owner sends the pack twice by mistake.** The second tap on "Renvoyer la trousse" sends a second, identical
"Bienvenue" email at once, with no warning. The page says only "Trousse envoyée." and still shows one date. The first
email's link is now dead: it shows only "Ce lien a expiré ou a été remplacé par un plus récent." with no business name
and no hint to use the newer email, and a "Demander un nouveau lien" button that would send a third email (NH-02,
[after the 2nd send](shots-new-hire-2026-12-15/nh-qc-twice-01-after-second-send.webp),
[old link](shots-new-hire-2026-12-15/nh-qc-twice-03-old-link.webp)). The good news is that "Signatures par personne"
leaves the person unchecked "pour éviter un envoi en double", so the bulk button would not add a third email
([signatures page](shots-new-hire-2026-12-15/nh-qc-twice-02-signatures-page.webp)).

**Québec domain and the links in the emails.** Every Complice link in the Québec pack emails, French and English,
pointed to `quebec.dev.localhost` (the Québec domain). The only outside link is cnesst.gouv.qc.ca. No Ontario link
appeared in a Québec email, and no Québec link in an Ontario email. The Ontario emails link only to `localhost` (the
Ontario domain) and ontario.ca.

## Findings

### Blocker

None. Every task in both provinces, both languages and every variant could be done the first time without help.

### Major

**NH-01. A wrong quiz answer sends the phone back to the top of the policy, with no message in view.**
- *What happened:* after "Signer et continuer" with one wrong answer, the page reloaded at scroll position 0, showing
  the title and the first paragraph of policy 1 again. The error ("Certaines réponses ne sont pas encore les
  bonnes…") and the hint are 7 screens down in Québec (2 in Ontario). Nothing at the top says anything went wrong
  ([where the page lands](shots-new-hire-2026-12-15/nh-qc-emp-en-01-wrong-landing.webp),
  [the message, 7 screens down](shots-new-hire-2026-12-15/nh-qc-emp-fr-01-wrong-answer.webp)).
- *Why it trips people:* on a phone it looks as if the signature did not work, or the page restarted. A new hire may
  give up, or scroll and re-read everything, and the owner gets a "the link doesn't work" text.
- *Suggested fix:* after a refused answer, return to `#quiz` (or the first wrong question) and move focus to the
  message. Also put a short line at the top, for example "Une réponse est à revoir : voir plus bas".

**NH-02. Sending the pack twice gives no warning and quietly kills the first email's link.**
- *What happened:* see the variant above. Two identical emails. The first link shows a bare "expired or replaced" page
  with no business name. "Trousse envoyée." does not say to which address or that it was already sent today.
- *Why it trips people:* owners double-tap or come back later to "make sure". On day one the new hire opens the first
  email, often the one on top of the thread, and sees "expired". It looks broken or like phishing.
- *Suggested fix:* when the pack was sent in the last 24 hours, ask first ("Trousse déjà envoyée à l…@… aujourd'hui à
  13:50. Renvoyer?"). Keep the older link working until the new one is used, or keep one link per person. On the
  expired page, name the business and say "Utilisez le courriel le plus récent de [Entreprise]". Say the address
  in "Trousse envoyée à l…@example.com".

**NH-03. Ontario, no email: the pack's fallbacks leave out the employment standards poster.**
- *What happened:* for a new hire without email, the link or QR code and the printed set hold only the 2 policies. The
  poster ("due January 20, 2027") is not in the printed set and not behind the link. The page still says "The pack
  email includes it."
- *Why it trips people:* many hourly new hires give no email. The poster is the one legal item due for every Ontario
  hire (within 30 days). The owner believes the printed set is "the pack" and the poster is never given.
- *Suggested fix:* put the poster (or a printable page with its official link and QR code) at the front of the printed
  set and of the link page. Change the sentence to "Print it with the policies" when there is no email. Do the same in
  Québec with the CNESST rights page.

**NH-04. Ontario: emailing the pack records the poster as "given today", from a link to a general page.**
- *What happened:* "Pack sent. The poster is marked as given today." This is 6 days before the first day, and before
  the person has opened anything. The email links to https://www.ontario.ca/page/posters-required-workplace, a page
  listing several posters, not to the employment standards poster itself. The French email links to the same English
  page with no "(page in English)" note, while the Québec English email does say "(page in French)"
  ([sent](shots-new-hire-2026-12-15/nh-on-owner-04-pack-sent.webp)).
- *Why it trips people:* the record says a legal item was given, and the owner stops thinking about it (the dashboard
  block disappears). If an inspector asks, the proof is an email with a link to a list.
- *Suggested fix:* link to the poster PDF itself (the French one for French employees), or attach it. Record "sent by
  email on …" rather than "given", or mark it given when the person opens it on the signing page. **For the legal
  checker:** whether a link to the ontario.ca page meets the requirement to "provide a copy" of the poster
  (ESA s. 2(4) to (6), cited from memory: to be checked against the official text).

**NH-05. The employee's "typed" signature name is filled in for them.**
- *What happened:* "Tapez votre nom complet pour signer / Type your full name to sign" already contains the name the
  owner entered, on every policy, including the first one. The employee never types anything (0 fields in every run).
  The certificate then shows "Nom tapé pour signer: Léa Tremblay".
- *Why it trips people:* the employee hesitates ("is that already signed?"). It also weakens the proof: the
  certificate says the person typed a name that the employer typed.
- *Suggested fix:* leave the box empty on the first policy, with the owner's version as a placeholder at most. Prefill
  later policies only from what this person typed on this link. **For the legal checker:** the wording "Nom tapé pour
  signer" in the certificate.

**NH-06. After adding a new hire, the big button sends something other than the pack.**
- *What happened:* the confirmation's next step is a small link ("Ouvrir sa fiche"). The biggest button on the page is
  "Envoyer toutes les politiques non signées à votre personnel (3 personnes)".
- *Why it trips people:* a busy owner taps the big orange button, believes the new hire has been "sent everything",
  and the new hire gets plain signing links without the welcome or the rights information. The pack still shows as
  "not sent".
- *Suggested fix:* when a new hire with an email is added, put a primary "Envoyer la trousse d'accueil à Léa" button
  in the confirmation itself, or send it from the add form ("Envoyer la trousse maintenant", checked). Keep the bulk
  button secondary on that screen.

**NH-07. The new hire cannot easily tell who sent the email or how to reply.**
- *What happened:* in the file email provider, the pack comes from `no-reply@quebec.complice.local` /
  `no-reply@complice.local`, with no sender name and no Reply-To. The email signs off "Envoyé par Complice pour QA7 NH
  Boulangerie Lavoie", with no person's name. The page header shows the Complice brand, and the business name is grey
  text. The first day is not mentioned.
- *Why it trips people:* a first email from an unknown service, on a new job, asking for a signature, looks like
  phishing. If the new hire has a question, replying goes nowhere.
- *Suggested fix:* use the sender name "Boulangerie Lavoie (via Complice)", set Reply-To to the owner's address (with
  consent), and open with "Hélène Lavoie vous souhaite la bienvenue… Premier jour : lundi 21 décembre". Show the business
  name as the page title of the signing page. *(Check whether Azure Communication Services already sets a sender name.)*

### Minor

**NH-08. "Has my new hire finished?" is not answered where the owner looks.** The Québec dashboard's new-hire block
lists only the health and safety step, not the pack or the signatures. In Ontario the block disappears once the poster
is marked given. The staff list does not mark new hires or their first day. No email tells the owner the person has
finished. *Fix:* show "Trousse : 2 sur 2 signées ✓ / 1 sur 2" per new hire in the dashboard block, keep the block until
the pack is complete, and send an optional "Léa a tout signé" email.

**NH-09. The dashboard has no way into the staff list, and the desktop menu is folded.** At 1280 px the navigation
is behind a "Menu" button ([dashboard](shots-new-hire-2026-12-15/nh-on-after-01-dashboard.webp)). The dashboard has
no "Ajouter une personne / nouvelle embauche" action. *Fix:* show the navigation inline from about 1200 px, and add
"Ajouter une nouvelle embauche" to the dashboard.

**NH-10. The add form starts on "Travaille déjà ici / Already working here".** It works (the choice then sticks for the
next person, as fixed by QT-01), but the first-day scenario always needs a change. *Fix:* no default, or default to
"new hire" when a first day in the future is typed.

**NH-11. The person's page is titled "Modifier la fiche / Edit employee", without their name.** The owner cannot
confirm at a glance whose pack they are about to send. *Fix:* "Léa Tremblay" as the heading, with "Nouvelle embauche ·
premier jour 21 décembre" under it.

**NH-12. Once everything is signed, the pack box says to adopt a policy.** "Aucune politique à signer pour l'instant :
adoptez-en une d'abord." ([person page](shots-new-hire-2026-12-15/nh-qc-after-03-person-signatures.webp)). Two
policies are adopted and both are signed. *Fix:* "Toutes ses politiques sont signées" when the count is 0 because
everything is signed.

**NH-13. The signing page does not continue the welcome.** The email says "Bienvenue… documents pour vos premiers
jours" with 2 numbered parts (rights, then policies). The page is "Lire et signer" with neither the welcome, nor the
rights link, nor a mention of the quiz or the time it takes. *Fix:* a first screen "Bienvenue chez [Entreprise] · 3
étapes, environ 8 minutes: 1. Vos droits (CNESST) 2. Politique 1 3. Politique 2" (see the last section).

**NH-14. The progress block breaks on a phone.** "Politique" and "1 sur 2" are on separate lines in a narrow column.
On policy 2, "Signée : Politique de prévention et de prise en charge…" takes about 10 short lines
([policy 2](shots-new-hire-2026-12-15/nh-qc-emp-fr-02-policy-2-top.webp)). *Fix:* let the block take the full width
under 576 px. Show "✓ Politique 1 signée" in short, since the full list is just below.

**NH-15. The last screen and the files.** "Demandez une copie à … si vous le souhaitez / Ask … if you would like a
copy" contradicts the receipt button just below it. The receipt and certificate file names are in English for French
signers (`receipt-noemie-cote-20261215.pdf`, `signature-lea-tremblay-harassment-policy-20261215.pdf`). The French
certificate shows the code "Modèle Complice harassment_policy, version 2026.2". *Fix:* drop the "ask for a copy"
sentence (or say "ou demandez une copie papier à …"). Name the files in the signer's language
(`recu-…`, `certificat-…-politique-harcelement-…`), and show the policy title instead of the code.

**NH-16. Language of the government links.** The Québec English email links to the French CNESST page and says so
("page in French"), which is good. The Ontario French email links to the English ontario.ca page and does not say so.
*Fix:* use ontario.ca's French page for French employees, or add "(page en anglais)". See NH-04 for linking to the
poster itself.

**NH-17. "Il fonctionne une fois" on the QR link is misleading.** The same link was reopened the next day and continued
at policy 2. An owner who believes "once" may wait to show the code until the person has time, or make new links.
*Fix:* "Il fonctionne jusqu'à ce que tout soit signé, au plus tard le 14 janvier 2027."

**NH-18. The health and safety information date is filled in with today.** Next to "Noter comme remis", the date box
shows 2026-12-15, 6 days before the first day ("Dès la première journée, avant le début du travail"). One click
records it as given before the person even started. *Fix:* leave the date empty, or default it to the first day.

**NH-19. French wording for the Québec French editor.** The health and safety action plan says "qui agit comme agent
de liaison en santé et en sécurité", while the dashboard correctly says "agente ou agent de liaison". *Fix:* make it
gender-neutral ("qui agit à titre de personne agente de liaison", or rephrase).

## Ready for January's training in the pack?

Not yet. The employee's flow is a linear carousel of policies ("Politique 1 sur 2"). It has no home screen, and its
only step type is "read, quiz, sign". To hold signing plus a 10-minute course in one link and one checklist, these
would need to change:

1. **A checklist home screen as the first page of the link.** "Bienvenue chez [Entreprise], [prénom]. Premier jour :
   lundi 21 décembre. 4 étapes, environ 20 minutes" with each step and its state (to do, in progress, done):
   rights information, the course, policy 1, policy 2. The progress must count steps of different kinds ("Étape 2 sur
   4"), not "Politique x sur y". Tapping a step opens it, and finishing one returns to the list (NH-13).
2. **Rights information as a real step, on the page.** Today it is only a link in the email, so it is lost with the QR
   and paper routes (NH-03). It should be a step on the checklist, with "opened on …" recorded.
3. **Resuming inside a course, not only between items.** Reopening the link works well between policies. A 10-minute
   course on a phone will be interrupted, so it must resume at the lesson or the video position. It must also survive
   a resend (NH-02: today a resend kills the older link, which would also throw away course progress if progress is
   tied to the link).
4. **Quiz feedback that lands where the error is (NH-01).** A course quiz at the end of 10 minutes of content makes
   today's "back to the top" much worse.
5. **Course media served by the app and usable on a phone** (as CLAUDE.md requires: never YouTube for training). That
   means captions, a size suited to mobile data, and a text version as an alternative. Today's page has no media
   handling at all.
6. **One receipt for the whole pack.** The receipt lists signed policies only. It must also list the course: title,
   version, completion time, and quiz result. The owner side needs a course certificate next to "Certificat (PDF)".
7. **Owner side: pack status per step.** The person's page and the dashboard new-hire block should show
   "Droits ✓ · Formation 6/10 min · Politiques 1/2", keep showing until all steps are done, and notify when done
   (NH-08). Sending should be one action that includes the course (NH-06), with the double-send guard (NH-02).
8. **The no-email route must carry the same checklist.** A QR code that opens the checklist works for a course. A
   printed set cannot hold a video, so offer "faire la formation sur la tablette de l'entreprise" (a link opened on a
   shared device, with the name typed by the employee and not prefilled, NH-05).
9. **Time and stakes up front.** Say on the email and on the home screen how long it takes, that there is a short
   quiz, and whether it must be done before the first day. Today the employee learns about the quiz only on reaching
   it.
