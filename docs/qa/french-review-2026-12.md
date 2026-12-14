# French review, December 2026

Québec French language review of everything a small-business owner, an employee or an applicant reads in French:
the interface texts, the French Razor pages, the emails, the guides and news, and the seed data. Branch
`worktree-agent-a03bfde035fcc9526`, 2026-12-14.

## Rules applied

**Typography** (OQLF spacing table, [Espacement avant et après les signes de ponctuation et les symboles](https://vitrinelinguistique.oqlf.gouv.qc.ca/22039/la-typographie/espacement/espacement-avant-et-apres-les-signes-de-ponctuation-et-les-symboles), read today):

- a non-breaking space (U+00A0) before « : », « $ », « % » and « », after « «, and between thousands (« 50 000 $ »);
- no space before « ; », « ? » and « ! » (the table allows none or a thin space; the existing text had none, so none);
- « $ » after the amount (« 29 $/mois »), hours as « 8 h 30 ».

Before this review no French text had a non-breaking space: the colon could wrap to the start of a line (QA-019). The
rule is now in the texts themselves, and a test keeps it in the interface texts
(`ResourceParityTests.French_typography_uses_non_breaking_spaces`). Adopted policies keep their stored characters;
the page draws those spaces as non-breaking (`_PolicyDocument.cshtml`, display only, the signed hash is unchanged).
French text emails join a label and its link with `Cultures.Colon(language)` (QA-018).

**Capital letters** ([Vendredi saint](https://vitrinelinguistique.oqlf.gouv.qc.ca/fiche-gdt/fiche/17053899/vendredi-saint),
read today): « Vendredi saint » keeps its capital V; « fête nationale du Québec », « lundi de Pâques ».

**Gender-neutral French without point médian or parentheses** (CLAUDE.md): « membre du personnel », « personne
propriétaire », « clientèle », « entreprise cliente ». A legal role keeps its legal name in full form:
« déléguée ou délégué à la santé et à la sécurité », « agente ou agent de liaison en santé et en sécurité »,
« représentante ou représentant en santé et en sécurité ».

**Terminology** (Ontario's French Employment Standards Act guide and Act, found by search today: « salaire pour jour
férié », « indemnité de vacances »; CNESST wording for Québec): « paie de jour férié » became « salaire pour jour
férié » and « paie de vacances » became « indemnité de vacances » on the Ontario side; Québec keeps « indemnité pour
jour férié ».

## Changes by area

| Area | Changes |
|---|---|
| `SharedResource.fr.resx` | 106 values reworded (98, then 8 more after merging main: pricing page and policy badges); non-breaking spaces in 289 values |
| French Razor pages | 9 files: help, the two "talk to a person" pages, terms, privacy, disclaimer (language only), the two complaint form sets |
| Emails | 8 text-email builders use the French colon; their texts come from the resx |
| Guides and news (JSON) | 67 rewordings in 30 files (including the 4 guides of batch 1 merged from main); non-breaking spaces in 50 files |
| Seed data | 9 obligation titles and summaries, 8 quiz questions and answers; non-breaking spaces in 7 seed files. Template and policy bodies unchanged |

## Recurring fixes

- « Quoi faire » / « quoi y inclure » / « est-ce que ça… » in titles and headings → « Que faire », « ce qu'elle doit
  contenir », « cette règle me concerne-t-elle? ».
- Counts with « (s) » → a label and the number: « Éléments à corriger : 3 », « Obligations encore à faire : 2 »,
  « Expirées : 1 ». Left where a number heads a result line with no clean label (« 4 semaine(s) d'avis écrit »).
- « sous 25 personnes », « sous 1 an » → « avec moins de 25 personnes », « pour moins de 1 an », « avant 3 ans ».
- « fonctions » for software features → « fonctionnalités »; « toutes les fonctions sont ouvertes » → « accessibles ».
- « cartable » and « cahier » mixed → « cahier d'inspection » everywhere.
- Accountant wording: « travailler sur une entreprise » → « s'occuper du dossier de l'entreprise »; « vos clients »
  (businesses) → « vos entreprises clientes ».
- « Cette adresse se connecte déjà » → « Cette adresse sert déjà à se connecter ».
- « viennent avec un forfait » (calque of "come with") → « sont inclus dans les forfaits ».
- Subjunctive after a negated « garantir que » (« ne garantit pas que son contenu soit complet »).
- « Délégués », « clients handicapés », « Visiteurs », « puni ni menacé » → épicène or full forms.

## The QA findings in scope

QA-016 to QA-021 of `docs/qa/2026-12-14-exploratory.md` are marked there with their commits. QA-021 is fixed in
part: Patriots' Day and the fête nationale are now named; « Vendredi saint » keeps its capital per the OQLF.

## Left for a decision

1. **Policy template bodies (versioned, not edited).** The Ontario templates (`Seed/TemplatesOntario.sql`: health
   and safety, violence, harassment, right to disconnect, electronic monitoring) use masculine generics:
   « travailleurs », « superviseurs », « employés », « clients », « puni ni menacé ». The OHSA's own French uses
   « travailleur » and « superviseur », so the violence and harassment definitions may keep them as quoted law, but
   the policy prose should read « le personnel », « les personnes qui supervisent », « la clientèle ». The Québec
   templates are close to neutral (« seul ou de soir » for working alone, « agent de liaison »). Rewriting a body
   publishes a new version and asks employees to sign again: do it with the next law-change version of each
   template, not alone.
2. **Weeks in calculator results.** « {0} semaine(s) de préavis écrit », « {0} semaine(s) de salaire normal »,
   « {0} an(s) et {1} mois », « Vacances : {0} jour(s) » still use « (s) ». A clean fix needs a singular and a
   plural key each (code change in the calculators), not just wording.
3. **Straight and curly apostrophes are mixed** (about 270 « ' » and 130 « ’ » in the resx alone). Both are correct;
   picking one would touch nearly every value and many test strings. Suggest the typographic « ’ » for new text and a
   one-time pass when the resx is otherwise quiet.
4. **« party des Fêtes »** (Québec harassment quiz) is kept: the OQLF accepts « party » in Québec usage; « fête de
   bureau » would be the formal choice.
5. **Deletion delay after closing an account, 30 or 90 days**: the French and English texts disagree; added to
   `docs/legal-review.md`.
6. **Azure region name « Canada Central »** in the privacy policy is left as Microsoft's product name (Microsoft's
   French name is « Centre du Canada »).
