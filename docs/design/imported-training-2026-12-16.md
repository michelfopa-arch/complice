# Imported training: the owner's own training, sent like a policy

Status: design, 2026-12-16. Author: Sally (UX), with Winston's eye for reuse. Build after the feature freeze
(pilots first). Director decision 2026-12-16: the owner **imports** their own training; Complice writes no course and
offers no course builder. This replaces the course part of #39 (Winston's `rules.Course` design in
docs/design/39-training.md stays on the shelf). Official free courses stay links recorded with the #95 three-tap form.

Inputs read: roadmap #39, #95, #103; docs/design/packs-2026-12-16.md; docs/design/39-training.md; `tenant.TrainingRecord`,
`rules.TrainingCourse`, `TrainingRecord_AddMany`, `Pages/App/Training`, `tenant.OwnPolicy`, `tenant.Acknowledgment`,
`auth.SigningToken`, `tenant.fn_PendingSignatures`, `Pages/SignPack.cs`, `ProofFile`/`ProofUpload`, `SecurityHeaders`
(youtube-nocookie after a click), `TenantIsolation.sql`, `Retention_Purge`, `BusinessExport`. CLAUDE.md "Where things
are kept": training text and files stay in our storage, unchanged once published; never YouTube for training **we**
publish. Here the owner publishes, so a video link is the owner's, and we say so (section 4).

Positioning kept everywhere: Complice is a document tool, an extension of HR; the owner chooses and is responsible for
the content; we do not review it and never say a training meets a legal requirement.

---

## 1. Flow in one line

Owner: Training → "Add your own training" → PDF or video link, title, optional validity, optional quiz → Save →
tick staff → Send. Person: the usual per-person link → checklist step "Training" → open the PDF or play the video →
quiz if any → typed name → done. Result: a `TrainingRecord` with expiry (so status, reminders, binder, export work as
today) plus an insert-only completion row as proof.

## 2. Screens (390 px first; desktop is the same column, max 720 px owner side, 640 px person side)

### O1. Training page (existing), new block on top

```
Your trainings / Vos formations                                   [+ Add your own training / Ajouter votre formation]
 Forklift safety (PDF)            3 of 5 done / 3 sur 5 faits      [Send / Envoyer]  [⋯]
 Welcome video (YouTube)          5 of 5 done                      [Send / Envoyer]  [⋯]
Empty: "Upload your own training (a PDF or a video link) and send it to your staff like a policy."
     / « Téléversez votre propre formation (un PDF ou un lien vidéo) et envoyez-la à votre personnel comme une politique. »
```

Below it, today's training status and the #95 "Record training done elsewhere" form, unchanged. Own trainings appear
in that status table and in the #95 course list like any course (code `own-{id}`), so a session given in person can
still be recorded in three taps.

`[⋯]`: Edit / Modifier · Remove / Retirer ("Records already made stay in the binder." / « Les preuves déjà faites restent
dans le registre. »).

### O2. Add your own training (one page, no wizard)

```
Add your own training / Ajouter votre formation

Title / Titre                       [ Forklift safety                         ]
What is it? / De quoi s'agit-il?    (•) A PDF file / Un fichier PDF   ( ) A video link / Un lien vidéo
  PDF:   [Choose file / Choisir un fichier]   PDF only, 10 MB max. Slides? Save them as PDF first.
         / PDF seulement, 10 Mo max. Une présentation? Enregistrez-la d'abord en PDF.
  Video: [ https://…                                   ]  YouTube, Vimeo or another site.
         / YouTube, Vimeo ou un autre site.
         The video stays on that site: keep it online as long as you need the proof.
         / La vidéo reste sur ce site : gardez-la en ligne tant que vous avez besoin de la preuve.
Language of the content / Langue du contenu    (•) English  ( ) Français
Valid for / Valide pendant          [   ] months / mois   (leave empty if it does not expire / vide si elle n'expire pas)

▸ Add a quiz (optional, up to 5 questions) / Ajouter un questionnaire (facultatif, jusqu'à 5 questions)
   Question 1 [                                    ]
   (•) [ answer A ]  ( ) [ answer B ]  ( ) [ answer C ]  [+ answer]      ← the ticked one is the right answer
   [+ Add a question / Ajouter une question]

You choose this content and are responsible for it. Complice does not review it and does not say whether it meets
a legal requirement. / Vous choisissez ce contenu et en êtes responsable. Complice ne le vérifie pas et n'indique pas
s'il répond à une exigence légale.
                                                             [Save / Enregistrer]
```

After save: O3 opens directly ("Saved. Who should take it?" / « Enregistrée. Qui doit la suivre? »).

### O3. Send (reuses the #95 tick list)

Tick people (select all, a person's page pre-ticks them), [Send / Envoyer]. Each ticked person gets the training added
to their pending items; people with an email get the per-person link email (one email even with policies pending);
people without email: today's "Show the link and QR code" card. Already done on the current version: shown greyed
"Done Dec 16 / Fait le 16 déc." and not ticked by "select all". Free plan: "On paid plans" (50060 PLAN_REQUIRED, as
#95).

### O4. Training detail (tap a title in O1)

Per person: done (date, quiz first-try score "4/5", typed name) / sent (date, reminders sent) / not sent. Tap a done
line: the proof card (section 5). [Open the file / Ouvrir le fichier] or the video link. [Send to more people].

### P1. Person: checklist step (the #103 checklist, `PackStep` Kind `"training"`)

Shown after the policies: `○ Training: Forklift safety · 10 min / Formation : Sécurité des chariots élévateurs · 10 min`.
Minutes: PDF 2 min a page if the page count is known, else "a few minutes / quelques minutes"; video: not shown.

### P2. Person: the training

```
Step 4 of 4 / Étape 4 sur 4
Forklift safety                      from Boulangerie Lavoie / de Boulangerie Lavoie
(content in English) / (contenu en anglais)          ← only when it differs from the page language

PDF:   [Open the document (PDF) / Ouvrir le document (PDF)]      → new tab, served by Complice
Video YouTube/Vimeo:  [▶ Play the video. It loads from YouTube. / Lire la vidéo. Elle se charge depuis YouTube.]
                      → the player is inserted only after this click (youtube-nocookie.com, player.vimeo.com?dnt=1)
Video other site:     [Open the video on example.com / Ouvrir la vidéo sur example.com]  → new tab

Quiz (if any): one question at a time, as the policy quiz. Wrong: "Not quite. Try again." / « Pas tout à fait.
Réessayez. » (owners write no explanations).

Your full name / Votre nom complet  [            ]
[I have taken this training / J'ai suivi cette formation]
```

- The confirm button is enabled once the PDF or video was opened (soft gate, open question 3) and the quiz is passed.
- Video link broken (owner's problem): the person still sees "If the video does not play, tell {Owner}." / « Si la
  vidéo ne joue pas, avisez {Propriétaire}. » and cannot confirm without opening it.
- Training removed or replaced while open: "{Business} changed this training. Please open it again." / « {Entreprise}
  a modifié cette formation. Veuillez l'ouvrir à nouveau. »

## 3. Data model

### Reused, unchanged

| What | How |
|---|---|
| `auth.SigningToken` (per-person, `AdoptedPolicyId` NULL) | The same link; "used up when nothing is left" now also counts pending trainings. No new token table. |
| Staff reminders (3 and 7 days, `ReminderOfTokenId`) | Unchanged; the text lists steps left, trainings included. |
| `tenant.TrainingRecord` | One row per completion, `TrainingCode = 'own-{OwnTrainingId}'`, `ExpiresOn` from validity, `Provider` = business name. Status, expiry reminders in the digest, dashboard, binder and export read it as today. |
| #95 form and `TrainingRecord_AddMany` | Accept `own-{id}` codes of this tenant (in-person sessions). |
| `ProofUpload` | Header check (PDF magic bytes only here), SHA-256, `IFileStore` key under `tenants/{id}/training-files/`. |
| `tenant.ActivityLog` | New codes `training.imported`, `training.changed`, `training.assigned`, `training.completed`, `training.withdrawn`. |

### New (all `tenant.*`, all with `TenantId`, all added to `TenantIsolation.sql` filter + both block predicates)

```sql
-- tenant.OwnTraining: a training the owner imported. Stable identity; content lives in its versions.
OwnTrainingId INT IDENTITY PK, TenantId, ValidMonths INT NULL CHECK 1..120,
CreatedUtc, CreatedByUserId, RemovedUtc NULL, RemovedByUserId NULL

-- tenant.OwnTrainingVersion: insert-only. A save that changes title, file, link or quiz adds a row; the latest counts.
OwnTrainingVersionId INT IDENTITY PK, TenantId, OwnTrainingId FK,
Title NVARCHAR(200), Culture CHAR(2) CHECK en|fr, Kind VARCHAR(5) CHECK pdf|video,
FileKey NVARCHAR(400) NULL, FileName NVARCHAR(200) NULL, FileSha256 BINARY(32) NULL, FileBytes INT NULL,
VideoUrl NVARCHAR(500) NULL, VideoHost VARCHAR(10) NULL CHECK youtube|vimeo|other,
QuizJson NVARCHAR(4000) NULL CHECK ISJSON,           -- stable metadata: [{q, choices[], right}] max 5
ContentHash BINARY(32) NOT NULL,                    -- SHA-256 of canonical JSON {title, culture, kind, fileSha256|url, quiz}
CreatedUtc, CreatedByUserId,
CHECK (Kind='pdf' AND FileKey/FileName/FileSha256 NOT NULL AND VideoUrl NULL) OR (Kind='video' AND VideoUrl NOT NULL AND FileKey NULL)

-- tenant.TrainingAssignment: who must take it. Pending = no completion on the latest version and not withdrawn.
TrainingAssignmentId PK, TenantId, OwnTrainingId FK, EmployeeId FK, AssignedUtc, AssignedByUserId, WithdrawnUtc NULL
UNIQUE (TenantId, OwnTrainingId, EmployeeId) WHERE WithdrawnUtc IS NULL

-- tenant.TrainingCompletion: insert-only proof, same standard as tenant.Acknowledgment.
TrainingCompletionId PK, TenantId, EmployeeId FK, OwnTrainingVersionId FK, SigningTokenId FK NULL,
OpenedUtc DATETIME2 NOT NULL,                       -- first open of the file / first play click / external link click
CompletedUtc, TypedName NVARCHAR(200), NameEntry VARCHAR(5) typed|kept, Culture CHAR(2) (page language),
ContentHash BINARY(32),                             -- copied from the version at completion
QuizJson NVARCHAR(4000) NULL,                       -- questions, answers given, first-try score
IpAddress, UserAgent
```

- `tenant.TrainingRecord` gets one nullable column `TrainingCompletionId INT NULL FK`. `RecordedByUserId` stays
  NOT NULL and holds the person who **sent** the training (the assignment's `AssignedByUserId`); the binder prints
  "Completed by the employee through the link sent by {user}" when `TrainingCompletionId` is set. This avoids the
  nullable-`RecordedByUserId` ripple Winston flagged in 39-training.md.
- Course list: `rules.TrainingCourse_List` becomes `tenant.TrainingCourse_List(@TenantId)` = rules rows of the
  province **union** this tenant's own trainings (`own-{id}`, `EveryEmployee = 0`, `ObligationCode` NULL). Own
  trainings never tie to an obligation (we never say they meet one).
- Pending items: `tenant.fn_PendingSignatures` stays for policies; a sibling `tenant.fn_PendingTrainings` feeds
  `SignPack`; the token is used up when both are empty.
- Tenant isolation: every procedure takes `@TenantId` and RLS filters; the file endpoint
  `/sign/{token}/training/{versionId}/file` resolves the token first, then serves only a version of **that** tenant
  that is pending or done for **that** employee. Owner endpoint `/app/training/own/{id}/file` behind sign-in + RLS.
  Files served `Content-Disposition: inline`, `application/pdf`, `X-Content-Type-Options: nosniff`, never from a
  public container.
- Export: `own-trainings.csv`, `own-training-versions.csv`, `training-assignments.csv`, `training-completions.csv`
  (hash columns as hex), the PDFs under `files/` with their `FileKey`. Purge (`Retention_Purge` and account
  deletion): `TrainingRecord` → `TrainingCompletion` → `TrainingAssignment` → `OwnTrainingVersion` → `OwnTraining`,
  before `Employee`; file-store keys under `training-files/` deleted with the tenant folder.
- Removing a training: `RemovedUtc` set, assignments withdrawn, versions and files **kept** while any completion
  points to them (they are proof). The file goes only with the business's data deletion.

## 4. Limits

| Item | Limit | Message (EN / FR) |
|---|---|---|
| File type | PDF only, checked by first bytes (`%PDF-`). No PPTX, DOCX, images. | "Please upload a PDF. Slides can be saved as PDF." / « Veuillez téléverser un PDF. Une présentation peut être enregistrée en PDF. » |
| File size | 10 MB (new `TrainingFile.MaxBytes`; proofs stay 5 MB) | "This file is over 10 MB." / « Ce fichier dépasse 10 Mo. » |
| Pages | Not checked in phase 1 (no PDF parser in the app); page count read later only if a parser comes for #102 | — |
| Encrypted PDF | Accepted; the person's viewer asks for a password, so the form says "no password" | — |
| Video URL | `https` only, 500 chars. YouTube (`watch?v=`, `youtu.be/`, `shorts/`, `embed/`) → embedded from `youtube-nocookie.com` after a click. Vimeo (`vimeo.com/{id}`, with the unlisted hash) → `player.vimeo.com/video/{id}?dnt=1` after a click (add to `frame-src`). Any other host → a plain link in a new tab, never embedded. | "This is not a web link (https://…)." / « Ce n'est pas un lien web (https://…). » |
| Video staying the same | We cannot keep it: we store the URL, its host, and the date. Shown to the owner at save (O2) and in the proof ("video hosted on youtube.com; Complice keeps the link, not the video"). | — |
| Quiz | 0 to 5 questions; 2 to 4 answers each; exactly one right; question 300 chars, answer 150 | "Tick the right answer." / « Cochez la bonne réponse. » |
| Title | 1 to 200 chars | — |
| Validity | 1 to 120 months, or empty | as `CK_TrainingCourse_ValidMonths` |
| Count | 50 own trainings per business (active) | "You have 50 trainings. Remove one to add another." / « Vous avez 50 formations. Retirez-en une pour en ajouter une autre. » |
| Plan | Paid plans and trial (50060), as training records | as #95 |

## 5. Proof (binder, person page, O4)

One block per completion, same layout as a signature certificate:

```
Forklift safety, version of 2026-12-16 · PDF "forklift.pdf", SHA-256 3f9a…c21e (full in the export)
Sent by Hélène Lavoie by email to lea@… on 2026-12-16 (link channel, as #87)
Opened 2026-12-16 09:12 · Quiz 5 questions, 4 right on the first try, all right at the end
Confirmed by typing "Léa Tremblay" 2026-12-16 09:24 · IP, device · Valid until 2027-12-16
The content was chosen by the business. Complice does not review it.
/ Le contenu a été choisi par l'entreprise. Complice ne le vérifie pas.
```

Video: "Video link https://youtu.be/…, hosted on YouTube; Complice keeps the link, not the video; play clicked
09:12. Complice cannot tell how much of the video was watched." / « … Complice ne peut pas savoir quelle part de la
vidéo a été regardée. » Honest about what we know; no "watched" claim.

## 6. Slices

| # | Slice | Size | Content |
|---|---|---|---|
| T1 | Import | 1 day | 4 tables + RLS + `TrainingRecord.TrainingCompletionId`; `OwnTraining_Save` (new version when content changes), `OwnTraining_Remove`; `TrainingFile` check (PDF, 10 MB), `VideoLink.Parse` (host, embed URL); O1 block, O2 form, owner file endpoint; `tenant.TrainingCourse_List` union so own trainings show in status and in #95; activity codes; export + purge. |
| T2 | Send and take | 1 day | `TrainingAssignment_Add` from O3 (reuses #95 tick list and the per-person link send); `fn_PendingTrainings`; `SignPack` step Kind `training`; P2 page (PDF endpoint by token, click-to-load player, quiz reuse of `PolicyQuiz`, typed name); `TrainingCompletion_Add` writes completion + `TrainingRecord` + log in one transaction; token used up when nothing left. |
| **Phase 1** | **T1 + T2** | **about 2 days** | Ships the whole loop; binder shows own trainings through `TrainingRecord` with a one-line "completed through the link". |
| T3 | Proof and detail | 0.5 day | Full proof block (section 5) in binder and person page; O4 detail page; receipt (#103) lists the training. |
| T4 | Into the routine | 1 day | "In the new-hire pack" tick on a training (assigned when the pack is sent, #103); "Send again" to people whose record expires within 30 days (the digest line links there); "Ask everyone again" after a new version (open question 2). |
| T5 | Second language | 0.5 day | Optional second file/link + quiz in the other language (open question 1). |

## 7. Tests and browser path

Unit (`tests/Complice.Tests`): `VideoLink.Parse` (YouTube 4 forms, Vimeo public and unlisted, other host → link,
`http:`/`javascript:`/`data:` refused, 500+ chars refused); `TrainingFile` (PDF ok, renamed PNG refused, 10 MB + 1
refused); quiz validation (0 and 6 questions, no right answer, two right answers); `ContentHash` stable for the same
content and different when the quiz changes.

Database: tenant isolation (`TenantIsolationTests` lists the 4 new tables; tenant B cannot read A's training, file
key or completion); `TrainingCompletion` insert-only (no update/delete procedure; the test greps for one);
completion creates one `TrainingRecord` with `ExpiresOn = CompletedOn + ValidMonths`; removing a training keeps
completions and files; editing creates a version and pending people get the new one, done people keep theirs;
the per-person token stays usable while a training is pending and is used up after; `TrainingRecord_AddMany`
accepts `own-{id}` of this tenant and refuses another tenant's; purge leaves no row and no file; export has the 4 files.

Page tests: token endpoint refuses a version not assigned to that employee (404); free plan gets 50060 on send;
French page shows "(contenu en anglais)" for English content.

Browser path step (`scripts/e2e-check.ps1`), both provinces, 390 px and desktop: owner adds a 1-page PDF training
with 1 question and 12 months → sends to the test employee → opens the link → checklist shows the training step →
opens PDF → wrong answer then right → types name → done → owner sees "1 of 1 done", the status table shows it valid
until next year, the binder PDF contains the SHA-256 line. Second run: a YouTube link; the iframe is absent before the
click and present after (CSP `frame-src` honoured).

## 8. Open questions (Director decides)

1. **One language or both per training?** Recommendation: **one** in phase 1 (the owner's file is in one language;
   the page says "(content in English)" when it differs). A second file/link is T5, only if pilots ask.
2. **When the owner replaces the file, must people who already finished take it again?** Recommendation: **no
   automatic re-take**. Pending people get the new version; finished people keep their proof on the old one; T4 adds
   "Ask everyone again", the owner's choice (as with an updated policy).
3. **Is "opened" enough before confirming, or do we add a minimum time?** Recommendation: **opened is enough** (soft
   gate). A timer annoys and proves nothing; the proof states plainly what we know (opened at, quiz, typed name) and
   that we cannot tell how much was read or watched.
