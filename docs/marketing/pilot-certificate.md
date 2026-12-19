# Pilot certificate / Certificat de projet pilote (roadmap #107)

Author: Clio (creative director). Version 2026-12-17. Source of the offer: docs/marketing/pilot-terms.md (version
2026-12-14, "At the end of the 4 weeks"). Printable page: [pilot-certificate.html](pilot-certificate.html).

**What it is.** A thank-you, printed or sent as a PDF after the end-of-pilot call: 3 more months free (90 days), every
paid feature, no card, no commitment, not exchangeable for money, businesses only. It is a **pilot certificate**,
never a "gift certificate" / « certificat-cadeau ».

**How the team fills it in.**

| Placeholder | What goes in | Example |
|---|---|---|
| `{{BUSINESS_NAME}}` | The business's name as it shows on its Complice account | Café Beaubien inc. |
| `{{DATE}}` | The day it is handed over, ISO format (the same in both languages) | 2027-02-01 |
| `{{REFERENCE}}` | `P-` + year + the pilot's number, two digits | P-2027-01 |

Keep a line per certificate in the pilot log (reference, business, date, date the 90 days were added). In the HTML,
`data-province="qc"` (terracotta, the default) or `data-province="on"` (teal) on `<html>` picks the province colour.
Print from the browser: Letter, portrait, margins "None", background graphics on (it also reads well without them
and in black and white). Page 1 is French, page 2 English.

**How the 3 months are given.** The Director (or whoever runs the admin page) extends the trial by **90 days** from
the admin page, on the day of the end-of-pilot call. The extension counts from the current trial end, so the 3 months
start when the 4 weeks end, as the terms say. The business has nothing to type and no code to enter. Limit to know:
the admin page refuses an extension once the business is on a paid plan (`ALREADY_PAID`); if a pilot subscribes
before the end call, the Director decides how to honour the certificate (for example, a credit through Stripe) before
handing it over.

---

## Français (Québec)

**Titre :** Certificat de projet pilote

**Sous-titre :** Programme pilote Complice

**Remis à :** {{BUSINESS_NAME}}

**Phrase principale :** En remerciement de votre temps et de vos commentaires, votre entreprise reçoit **3 mois de
plus gratuits** de Complice, toutes les fonctions payantes comprises.

**Ce que le certificat donne :**
- 3 mois (90 jours) de plus, gratuitement, dès la fin du programme pilote
- Toutes les fonctions payantes comprises
- Aucune carte de crédit, aucun engagement

**Comment l'utiliser :** Rien à faire de votre côté. Notre équipe ajoute les 3 mois à l'essai de votre compte, depuis
sa page d'administration. Aucun code à saisir.

**Remerciement :** Merci d'avoir fait partie des toutes premières entreprises à essayer Complice. Ce que vous nous
avez dit nous aide à le rendre plus simple pour toutes les petites entreprises.
— L'équipe Complice

**Remis le :** {{DATE}} · **N° de référence :** {{REFERENCE}}

**Petits caractères :** Réservé aux entreprises qui ont participé au programme pilote Complice. Valeur : 3 mois
(90 jours) d'utilisation gratuite de Complice, toutes les fonctions payantes comprises, à compter de la fin des
4 semaines du programme pilote. Aucune carte de crédit n'est demandée et rien n'est facturé automatiquement. À la fin
des 3 mois, votre entreprise choisit de s'abonner ou non; sans abonnement, le compte passe au forfait gratuit et rien
n'est supprimé. Ce certificat est lié au compte de votre entreprise; il ne peut pas être échangé contre de l'argent
ni cédé à une autre entreprise. Les conditions d'utilisation, l'avis de non-responsabilité et la politique de
confidentialité de Complice s'appliquent. Complice donne de l'information et des outils, et non des conseils
juridiques; nous ne garantissons pas que votre entreprise soit conforme.

### Courriel d'accompagnement

**Objet :** Votre certificat de projet pilote Complice : 3 mois de plus, gratuits

Bonjour, merci encore pour notre appel de fin de projet pilote et pour tout le temps que vous avez donné à Complice
ces 4 dernières semaines. Comme promis, vous trouverez ci-joint votre certificat de projet pilote : votre entreprise
reçoit 3 mois de plus gratuits, toutes les fonctions payantes comprises, à compter de la fin du programme pilote.
Vous n'avez rien à faire : nous avons déjà ajouté les 3 mois à votre compte, sans carte et sans engagement. À la fin
de cette période, vous choisirez librement de vous abonner ou non; sans abonnement, votre compte passe au forfait
gratuit et rien n'est supprimé. Une question? Répondez simplement à ce courriel. Au plaisir, l'équipe Complice.

---

## English

**Title:** Pilot certificate

**Subtitle:** Complice pilot programme

**Presented to:** {{BUSINESS_NAME}}

**Main line:** To thank you for your time and your feedback, your business receives **3 more months of Complice,
free**, with every paid feature included.

**What it gives:**
- 3 more months (90 days), free, from the end of the pilot
- Every paid feature included
- No credit card, no commitment

**How to use it:** Nothing to do on your side. Our team adds the 3 months to your account's trial from its admin page.
No code to enter.

**Thank-you:** Thank you for being one of the very first businesses to try Complice. What you told us helps us make
it simpler for every small business.
— The Complice team

**Issued:** {{DATE}} · **Reference no.:** {{REFERENCE}}

**Small print:** For businesses that took part in the Complice pilot programme only. Value: 3 months (90 days) of
free use of Complice, every paid feature included, starting when the 4 weeks of the pilot end. No credit card is
asked for and nothing is charged automatically. At the end of the 3 months, your business chooses whether to
subscribe; without a subscription, the account moves to the free plan and nothing is deleted. This certificate is
tied to your business's account; it cannot be exchanged for money or transferred to another business. Complice's
terms of use, disclaimer and privacy policy apply. Complice gives information and tools, not legal advice; we do not
guarantee that your business is compliant.

### Covering email

**Subject:** Your Complice pilot certificate: 3 more months, free

Hello, thank you again for our end-of-pilot call and for all the time you gave Complice over the last 4 weeks. As
promised, your pilot certificate is attached: your business receives 3 more months free, every paid feature
included, starting when the pilot ends. There is nothing for you to do: we have already added the 3 months to your
account, with no card and no commitment. At the end of that time you are free to subscribe or not; without a
subscription, your account moves to the free plan and nothing is deleted. Any question? Just reply to this email.
All the best, the Complice team.

---

## For the legal checker (docs/legal-review.md)

No legal statement about employment law here: it is our own offer. To check against pilot-terms.md: "tied to your
business's account; cannot be transferred to another business" is **new** (not in the 2026-12-14 terms; it follows
from the trial being on one account). "Nothing is charged automatically" and "moves to the free plan, nothing is
deleted" repeat the terms. Nothing from memory.
