# Publishing the Québec videos on YouTube (@Complice-ca)

For the owner. Everything is ready: the video, its subtitles, its thumbnail and the text to paste. You only upload.
Video 01 is published. Post the French and the English video of 02 on the same day, then 03 a week later.

Each video lasts about 2 to 3 minutes. The narration is a synthetic voice (Azure AI Speech); the business on screen
("Café Beaubien") and the people are made up.

## Director decisions (2026-12-14)

- Video 01 stays on YouTube as published (the test address on screen is a made-up example.com address). The newer render is kept in Azure as the archive.
- 02 and 03: AI use answer **No**, as YouTube's help says for a synthetic voice-over of made-up businesses; each description says so.
- The teal button in the Québec signing email is an app bug, fixed by a developer.

## Before the first upload

- **The site address** is https://complicequebec.ca (filled in below). The video itself shows no address: its last screen says "Lien dans la description" / "Link in the description".
- **Where the files are.** On this laptop, `%USERPROFILE%\Videos\Complice\<video>\<fr or en>\`, and in Azure Storage
  (account `stcompliceon…`, private container `media`, folder `videos/<video>/<fr or en>/`). Three files each:
  the video (`.mp4`), the subtitles (`.srt`) and `thumbnail.png`.

## The 6 steps in YouTube Studio (same for every video)

1. **Upload.** Go to https://studio.youtube.com, signed in on the Complice channel. Click **Create** (top right), then
   **Upload videos**, and pick the `.mp4` file.
2. **Details.** Paste the title and the description below. Click **Upload thumbnail** and pick `thumbnail.png`.
   Audience: **No, it's not made for kids**.
3. **Show more.** Paste the tags. Video language and caption certification: French (Canada) for a French video,
   English (Canada) for an English one. Category: Education. Under **AI use** (or **Altered content**, depending on the
   screen): answer **No**, see the note below.
4. **Video elements.** **Add subtitles** → **Upload file** → **With timing** → pick the `.srt` file. **Add end
   screen** → **+ Element** → **Video** → **Choose specific video** (the one named under "End screen" below). Place
   it on the dashed frame on the right of the last screen and make it last until the end. Save.
5. **Checks.** Wait for the copyright check to finish (there is no music, so nothing should come up).
6. **Visibility.** **Public**, or **Schedule** for the planned day. Save. Then check the chapters show on the progress
   bar (they come from the times in the description).

### About "Altered or synthetic content" (AI use)

YouTube's rule (YouTube Help, "Disclosing use of altered or synthetic content", checked 2026-12-14,
https://support.google.com/youtube/answer/14328491): creators must disclose content that **seems realistic** and was
made or meaningfully changed with AI, for example content that "makes a real person appear to say or do something
they didn't do", alters footage of a real event or place, or shows a realistic scene that did not happen. Content
that is not realistic, and minor help such as voice-overs, captions or production assistance, does not need it. In
Studio the question is in the **Attributes** section under **AI use** (Yes / No); with Yes, YouTube labels the video
as AI generated or altered.

Our videos are slides and screen recordings of the app, with a synthetic narrator who is not a real person and does
not imitate anyone: they do not meet the requirement, so the answer is **No**. To be open about it anyway, each
description ends with a line saying the narration is a synthetic voice and the business and people are made up.
If a future video shows a realistic person, face or voice of someone real, answer **Yes**.

## Vidéo 01 · What a Québec employer must have in place

**Published** on 2026-12-14: French `OA6iy1bn8rs` (https://youtu.be/OA6iy1bn8rs), English `pVp08VS7SMw` (https://youtu.be/pVp08VS7SMw). Nothing to do.

## Vidéo 02 · The harassment policy in 5 minutes

End screen: link to video 01 of the same language for now (it is published); when 03 is posted, change it to video 03.

### Français (2:07)

Files: `%USERPROFILE%\Videos\Complice\02-harassment-policy-5-minutes\fr\02-harassment-policy-5-minutes.fr.mp4`, `02-harassment-policy-5-minutes.fr.srt`, `thumbnail.png` · Azure: `media/videos/02-harassment-policy-5-minutes/fr/`

**Title:** Votre politique contre le harcèlement au Québec, en 5 minutes

**Description:**

```text
Tout employeur au Québec doit adopter une politique de prévention et de prise en charge du harcèlement psychologique, avec un volet sur les conduites à caractère sexuel. Voici comment la remplir, la relire et l'adopter dans Complice, puis la rendre disponible à votre personnel.

0:00 Ce que la loi demande
0:21 Ouvrir le modèle
0:44 Les personnes désignées
1:20 Aperçu et adoption
1:38 Rendre la politique disponible

Sources officielles :
- Loi sur les normes du travail, articles 81.18 à 81.20 : https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-1.1
- CNESST : Politique de prévention et de prise en charge du harcèlement psychologique : https://www.cnesst.gouv.qc.ca/fr/prevention-securite/milieu-travail-sain/harcelement-au-travail/politique-prevention-prise-en-charge-harcelement
- Guide Complice : Faut-il une politique contre le harcèlement au Québec? https://complicequebec.ca/fr/guides/politique-harcelement-quebec

Le modèle est fourni à titre informatif. Adaptez-le à votre milieu de travail.
Essayez Complice gratuitement pendant 14 jours, sans carte de crédit : https://complicequebec.ca

Information, et non avis juridique. Vérifiez les sources officielles avant d'agir.

Narration : voix de synthèse (Azure AI Speech). Entreprise et personnes fictives.
```

**Tags:** politique harcèlement psychologique, harcèlement Québec, CNESST, Loi sur les normes du travail, conduites à caractère sexuel, modèle de politique, PME Québec, employeur Québec, Complice

### English (2:02)

Files: `%USERPROFILE%\Videos\Complice\02-harassment-policy-5-minutes\en\02-harassment-policy-5-minutes.en.mp4`, `02-harassment-policy-5-minutes.en.srt`, `thumbnail.png` · Azure: `media/videos/02-harassment-policy-5-minutes/en/`

**Title:** Adopt your Québec harassment policy in 5 minutes

**Description:**

```text
Every Québec employer must adopt a policy to prevent psychological harassment and deal with complaints, with a part on conduct of a sexual nature. Here is how to fill it in, review it and adopt it in Complice, in French and English, then make it available to your employees.

0:00 What the law asks
0:20 Open the template
0:42 The designated persons
1:19 Preview and adopt
1:36 Make the policy available

Official sources:
- Act respecting labour standards, sections 81.18 to 81.20: https://www.legisquebec.gouv.qc.ca/en/document/cs/N-1.1
- CNESST: Psychological harassment prevention and complaint policy (in French): https://www.cnesst.gouv.qc.ca/fr/prevention-securite/milieu-travail-sain/harcelement-au-travail/politique-prevention-prise-en-charge-harcelement
- Charter of the French language (documents for your staff in French): https://www.legisquebec.gouv.qc.ca/en/document/cs/C-11
- Complice guide: Do I need a harassment policy in Québec? https://complicequebec.ca/en/guides/quebec-harassment-policy

The template is provided for information. Adapt it to your workplace.
Try Complice free for 14 days, no card needed: https://complicequebec.ca

Information, not legal advice. Check the official sources before you act.

Narration: synthetic voice (Azure AI Speech). Made-up business and people.
```

**Tags:** Québec harassment policy, psychological harassment, sexual harassment policy, CNESST, Act respecting labour standards, policy template, small business Québec, Québec employer, Complice

## Vidéo 03 · Get your team’s signatures

End screen: link to video 01 of the same language (FR https://youtu.be/OA6iy1bn8rs, EN https://youtu.be/pVp08VS7SMw).

### Français (1:52)

Files: `%USERPROFILE%\Videos\Complice\03-team-signatures\fr\03-team-signatures.fr.mp4`, `03-team-signatures.fr.srt`, `thumbnail.png` · Azure: `media/videos/03-team-signatures/fr/`

**Title:** Faites signer votre politique par votre équipe, sans paperasse

**Description:**

```text
Votre politique contre le harcèlement doit être disponible pour tout votre personnel. Voici comment l'envoyer à votre équipe en un clic, comment chaque personne la lit et la signe sur son téléphone, sans compte à créer, et comment voir qui a signé et qui n'a pas encore signé.

0:00 Pourquoi une signature
0:16 Ajouter votre équipe
0:31 Envoyer les liens
0:45 Ce que la personne voit
1:19 Suivre qui a signé

Sources officielles :
- Loi sur les normes du travail, article 81.19 (politique disponible pour le personnel) : https://www.legisquebec.gouv.qc.ca/fr/document/lc/N-1.1
- CNESST : Politique de prévention et de prise en charge du harcèlement psychologique : https://www.cnesst.gouv.qc.ca/fr/prevention-securite/milieu-travail-sain/harcelement-au-travail/politique-prevention-prise-en-charge-harcelement

Essayez Complice gratuitement pendant 14 jours, sans carte de crédit : https://complicequebec.ca

Information, et non avis juridique. Vérifiez les sources officielles avant d'agir.

Narration : voix de synthèse (Azure AI Speech). Entreprise et personnes fictives.
```

**Tags:** signature électronique politique, politique harcèlement, personnel, PME Québec, employeur Québec, CNESST, gestion du personnel, conformité, Complice

### English (1:47)

Files: `%USERPROFILE%\Videos\Complice\03-team-signatures\en\03-team-signatures.en.mp4`, `03-team-signatures.en.srt`, `thumbnail.png` · Azure: `media/videos/03-team-signatures/en/`

**Title:** Get your team's signatures on your policy, no paperwork

**Description:**

```text
Your harassment policy must be available to all your employees. Here is how to send it to your team in one click, how each person reads and signs it on their phone with no account to create, and how to see who signed and who has not yet.

0:00 Why a signature
0:15 Add your team
0:29 Send the links
0:42 What your employee sees
1:16 Follow who signed

Official sources:
- Act respecting labour standards, section 81.19 (policy available to employees): https://www.legisquebec.gouv.qc.ca/en/document/cs/N-1.1
- CNESST: Psychological harassment prevention and complaint policy (in French): https://www.cnesst.gouv.qc.ca/fr/prevention-securite/milieu-travail-sain/harcelement-au-travail/politique-prevention-prise-en-charge-harcelement

Try Complice free for 14 days, no card needed: https://complicequebec.ca

Information, not legal advice. Check the official sources before you act.

Narration: synthetic voice (Azure AI Speech). Made-up business and people.
```

**Tags:** policy e-signature, employee signatures, harassment policy, Québec employer, small business Québec, CNESST, HR compliance, employee onboarding, Complice

