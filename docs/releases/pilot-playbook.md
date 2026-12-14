# Pilot playbook (release R1)

Owner: John (PM). For the Director, who runs the pilot day to day. Written 2026-12-14, the day the pilot page (#58)
shipped. Sources: release plan R1 (docs/releases/release-plan.md), acquisition plan §1 and §4.3
(docs/marketing/acquisition-plan.md), the pilot page texts (resources `Pilot*`), the terms (§4, §10) and the privacy
policy (§6). The pilot terms are in docs/marketing/pilot-terms.md.

**Shape.** Up to 3 pilot businesses per province, rolling starts from mid-January 2027 (acquisition plan §1). Each
pilot lasts 4 weeks from its start call. R1 can end with 2 pilots if the Québec one is among them (proposal accepted
here; the Director may refuse it). No deploys from Dec 24 to Jan 2, so no pilot starts in that week.

---

## 1. Before the first pilot is accepted (Director checks)

| Check | Why |
|---|---|
| The page and the pilot terms say the same thing | The page says "a 30-minute session" and "one 15-minute call at the end" (`PilotGet2`, `PilotAsk2`); the pilot terms say two calls of about 20 minutes. One of them must change before the first acceptance email. Recommended: change the 2 page lines to match the terms (a resource edit, both languages). |
| Customer support is staffed (section 8) | The acceptance email is the first support conversation. |
| An Ontario sender exists | support@compliceontario.ca is not created yet (#66). An Ontario pilot must not get mail from the Québec domain. Until it exists, accept Ontario pilots only once the address works. |
| Stripe is live | Done: Stripe takes real payments since 2026-12-13 (the owner tested a real payment). Pilots who choose a plan at the end pay through the normal page. |
| Google sign-in | In Testing mode until launch. Director decision 2026-12-14: the day the first pilot is accepted, the owner clicks **Publish app** on the Google consent screen (openid and email only: no Google review needed). Until then pilots use the email code or Microsoft. |

## 2. Picking the pilots (about 5 minutes per application)

Applications are on the admin page, section "Pilot programme applications", newest first. Reply to each one within
3 business days, using the Reply button (it opens an email to the applicant). The form's consent covers email about
this application only: no newsletter, no other mailing.

**Gate (all must be true, otherwise decline):**
1. The application came from the site of the province where the business employs people (Québec site for Québec).
2. 5 to 49 employees (bands "5 to 19" or "20 to 49"). "1 to 4" and "50 or more" are declined politely.
3. An employer: not an HR consultant, a lawyer, an accountant (they go to the accountant page) or a competitor.
4. Independent, no HR department (from the "hope" answer; ask one question by email if unsure).

**Then rank, per province, and take the top 3:**

| Criterion | Points |
|---|---|
| What they hope to fix is something Complice does today (policies, signatures, posters, which rules apply, harassment, prevention, Law 25 on the Québec site) | 3 |
| Different sector from the pilots already accepted in that province (aim for 3 sectors) | 2 |
| At least one pilot per province in the 20 to 49 band (they meet more rules and test the Plus plan) | 1 |
| Can take the start call within 10 days | 1 |
| The hope answer asks for something not built (payroll, training courses #39, printed posters #37) | -2 (we would disappoint them; offer the trial instead) |

Ties: the earlier application. Never pick a friend or relative of the owner: their answers would not be honest data.
Places 4 and 5 of each province go on the waitlist; the rest are declined with the 14-day trial offer.
When 3 pilots of a province have started, set `Pilot:Open` to false (the page then says the places are filled) and
remove the banner.

## 3. Reply emails (ready to paste)

Fill in what is in [brackets]. Send from the province's own support address. Subject: "Complice pilot programme" /
« Programme pilote Complice ».

### Accept, English

> Hello [first name],
>
> Thank you for applying. We would like [business name] to be one of our pilot businesses.
>
> Next steps:
> 1. Read the pilot terms below and reply "I agree".
> 2. Choose a time for our first call (about 20 minutes): [time 1] or [time 2]. At that call we help you add your
>    staff and adopt your first policy.
> 3. Before the call, create your account at [site address] with this email address (one email is one account and
>    one business). No card is asked.
>
> Your 4 free weeks start on the day of that call.
>
> [paste the English pilot terms from docs/marketing/pilot-terms.md]
>
> The Complice team

### Accepter, français

> Bonjour [prénom],
>
> Merci de votre demande. Nous aimerions que [nom de l'entreprise] fasse partie de nos entreprises pilotes.
>
> Les prochaines étapes :
> 1. Lisez les conditions du programme pilote ci-dessous et répondez « J'accepte ».
> 2. Choisissez un moment pour notre premier appel (environ 20 minutes) : [moment 1] ou [moment 2]. Pendant cet appel,
>    nous vous aidons à ajouter votre personnel et à adopter votre première politique.
> 3. Avant l'appel, créez votre compte sur [adresse du site] avec cette adresse courriel (une adresse courriel = un
>    compte = une entreprise). Aucune carte n'est demandée.
>
> Vos 4 semaines gratuites commencent le jour de cet appel.
>
> [coller les conditions en français de docs/marketing/pilot-terms.md]
>
> L'équipe Complice

### Waitlist, English

> Hello [first name],
>
> Thank you for applying. The pilot places in [Québec / Ontario] are taken for now, and [business name] is on our
> waiting list. If a place opens before [date], we will write to you; otherwise we will not write again about the
> pilot.
>
> In the meantime, you can try Complice free for 14 days, with no card: [site address]. Your application is kept
> 1 year, then deleted.
>
> The Complice team

### Liste d'attente, français

> Bonjour [prénom],
>
> Merci de votre demande. Les places du programme pilote au [Québec / en Ontario] sont prises pour le moment, et
> [nom de l'entreprise] est sur notre liste d'attente. Si une place se libère avant le [date], nous vous écrirons;
> sinon, nous ne vous écrirons plus au sujet du programme pilote.
>
> D'ici là, vous pouvez essayer Complice gratuitement pendant 14 jours, sans carte : [adresse du site]. Votre demande
> est conservée 1 an, puis supprimée.
>
> L'équipe Complice

### Decline, English

> Hello [first name],
>
> Thank you for applying. The pilot is for businesses with 5 to 49 people working for them in [Québec / Ontario],
> with no HR department, so we cannot include [business name] this time.
>
> You can still use our free tools and guides, and try Complice free for 14 days, with no card: [site address].
>
> The Complice team

### Refuser, français

> Bonjour [prénom],
>
> Merci de votre demande. Le programme pilote s'adresse aux entreprises qui comptent de 5 à 49 personnes à leur emploi
> au [Québec / en Ontario] et qui n'ont pas de service RH. Nous ne pouvons donc pas inclure [nom de l'entreprise]
> cette fois-ci.
>
> Vous pouvez quand même utiliser nos outils et nos guides gratuits, et essayer Complice gratuitement pendant
> 14 jours, sans carte : [adresse du site].
>
> L'équipe Complice

## 4. Running each pilot

| When | What | Who |
|---|---|---|
| Reply "I agree" received | Keep the email (it is the written agreement, release plan R1 entry). Note the terms version (2026-12-14). | Support |
| Start call (20 min) | Help add staff (import or form) and adopt a first policy. Then on the admin page, "Extend trial" by the days needed so the trial ends 28 days after the call, or 14 days after R2 if later (section 1). | Owner leads the call; Director extends |
| Each Monday, weeks 1 to 4 | The 3 questions (section 5) | Support sends; Director reads |
| Within 1 business day | Every "Report a problem" and support message answered | Support |
| Friday | One line per pilot in the pilot log (section 6); findings become roadmap items or fixes | John |
| End call (20 min), week 4 | The would-pay question, what to keep, what to fix; ask for a testimonial only if they were positive, and only by the separate written request (pilot terms) | Owner leads; John prepares |

The pilot log lives in docs/releases/pilot-log.md, created with the first accepted pilot. It names businesses as
P-QC-1, P-ON-1 and so on, never by name, and holds no employee information.

## 5. The weekly 3 questions (same each week, so the answers compare)

**English**, subject "Complice pilot: 3 questions for week [n]"

> 1. What did you try to do in Complice this week, and did it work?
> 2. What was unclear, slow or missing?
> 3. If Complice stopped tomorrow, would you be very disappointed, a little disappointed, or not disappointed?
>
> A few words are enough. Please do not include information about your employees.

**Français**, objet « Programme pilote Complice : 3 questions pour la semaine [n] »

> 1. Qu'avez-vous essayé de faire dans Complice cette semaine, et est-ce que ça a fonctionné?
> 2. Qu'est-ce qui était flou, lent ou manquant?
> 3. Si Complice disparaissait demain, quelle serait votre déception : grande, petite ou aucune?
>
> Quelques mots suffisent. N'y mettez aucun renseignement sur les membres de votre personnel.

(Question 3 in French is worded without a gendered adjective; "very disappointed" in the English counts as
« grande ».)

**Week 4 only, add the would-pay question** (also asked at the end call):

> 4. After the pilot, would your business pay [price of the plan that fits its size, from the billing page] a month
> for Complice? Yes, maybe, or no, and why?
>
> 4. Après le programme pilote, votre entreprise paierait-elle [prix du forfait qui correspond à sa taille, selon la
> page de facturation] par mois pour Complice? Oui, peut-être ou non, et pourquoi?

## 6. What to measure

Per pilot, from the business's own records (adopted policies and signatures with their dates, which the pilot terms
allow us to look at) and from the emails. Nothing about employees is copied into the log.

| Measure | Definition | Target for a good pilot |
|---|---|---|
| Activation | At least one policy adopted **and** at least one employee signed | Each pilot, by the end of week 2 |
| Time to first signature | From the start call to the first employee signature | 7 days or less |
| Team signed | Employees who signed ÷ employees asked to sign | Half or more by week 4 |
| Weekly replies | Weekly emails answered ÷ sent | 3 of 4 |
| Disappointment (question 3) | Share "very disappointed" (FR « grande ») in week 4 | At least 1 pilot per province |
| Would pay (question 4) | Yes / maybe / no at the listed price, with the reason | At least 2 "yes" over all pilots |
| Blockers | Reports that stopped a pilot from finishing a step | All fixed or on the roadmap with a reason (R1 exit) |
| Support | Messages, and how many were answered within 1 business day | All |

## 7. Stop or continue

**One pilot.** If a pilot answers no weekly email two weeks in a row and has not signed in for 10 days, send one
check-in email. No answer a week later: the pilot ends (as the pilot terms allow), the trial is left to run out, and
the place goes to the waitlist.

**Stop at once, for every pilot,** on any of these: a business could see another business's data; a rule, template
or calculation is found wrong in a way that could mislead a business (fix with `law-change.ps1`, write to the pilots
who used it, add it to docs/legal-review.md); personal information sent where it should not go. New pilots wait
until the fix is deployed.

**At the end (the R1 go/no-go):**
- **Continue to R2** when at least 2 pilots, the Québec one included, reached activation, every blocker is fixed or
  on the roadmap, and at least one pilot answered "yes" or "maybe" to the would-pay question with a reason we can act
  on.
- **Extend R1 by 2 weeks** (with the waitlist) when fewer than 2 pilots activated but the reasons are things we can
  fix.
- **Stop and rethink before R2** when no pilot activated, or every pilot says "no" to paying at the listed price, or
  most say "not disappointed". The Director then reviews the offer (price, plans, what the home page promises)
  with Mary and John before any public launch.

## 8. Customer support: when and how

CLAUDE.md says customer support is added "when the pilots start". Recommendation: add it **the day the first
acceptance email is sent**, not at the first call: from then on a business is waiting on us.

- Reads support@ (one Microsoft 365 mailbox, #66) every business day; answers within 1 business day (L12).
- Claude drafts each answer; every legal statement cites its official source; never advice on the business's own
  situation (point to the guide and the official source, and to a professional for a decision).
- Sending: someone with access to the mailbox sends each answer. Until the support agent (#67) can use the mailbox,
  that is the owner, so this is a person-only task to ask of the owner (about 10 minutes a day while pilots run).
- Ontario pilots get answers only from the Ontario address (section 1).

## 9. Pricing and promotion: should pilots get a launch discount?

The acquisition plan proposed "50% off for 3 months if you continue" and left the decision to John; the pilot page
left it out as an unapproved price promise.

**PM recommendation: no promised discount.** The Director decides.

1. **The pilot exists to learn whether businesses will pay the listed price.** The would-pay answer is our only price
   signal before launch. A discount announced up front changes the question to "would you pay $14.50?" and we learn
   less.
2. **Four free weeks with help setting up is already the reward**, and it costs us more (owner time) than the
   discount would cost them to lose. Half of Essentials for 3 months is $43.50 per business: too small to change a
   decision, large enough to be a written promise we must honour, implement as a Stripe coupon, and disclose next to
   every testimonial ("free and discounted", acquisition plan §4.10).
3. **The plan already has a discount anyone can see:** the yearly price is 10 months for 12. The acquisition plan's
   own rule is "no discounts beyond the pilot offer and the yearly plan".
4. **What to offer instead, at the end call only and only if price is the stated blocker:** extend the free time
   (for example to the end of R2's first month) with the admin "Extend trial" action. It is not a price change, needs
   no coupon, and is decided per business, so nothing is promised in advance. If several pilots name price as the
   blocker, that is a pricing finding for the R1 go/no-go (section 7), not a reason for a pilot-only discount.

If the Director decides on a discount anyway: put it in the pilot terms (new version date) before the first
acceptance, not in a later email, so every pilot gets the same offer, and add it to docs/legal-review.md (price
promise and testimonial disclosure).

## Director decisions (2026-12-14)

- **No pilot discount.** John's recommendation is accepted: when price is the blocker at the end call, extend that
  pilot's trial with "Extend trial", business by business.
- **The page follows the terms:** the pilot page texts change to two calls of about 20 minutes (developer task, with
  the QA fixes).
- **Ontario pilots wait** until support@compliceontario.ca receives mail (#66); Québec pilots can start now.
- **The owner leads the two calls** (a person is needed; about 40 minutes per pilot). Picking, emails, weekly
  questions and measures are the team's.
- **Replies from support@:** until a support agent can use the mailbox, the team drafts every reply and the owner
  sends it (about 10 minutes a day while pilots run). Giving the support agent its own access to that one mailbox is
  a DevOps task the day the first pilot is accepted.
- **R1 can end with 2 activated pilots** if the Québec one is among them. The out-of-date "legal texts are drafts"
  criterion is removed (#78 replaced the drafts).

## Change log

- 2026-12-14: playbook written (John), with the pilot terms and the discount recommendation.
