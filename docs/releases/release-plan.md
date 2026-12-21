# Release plan: from today to the first paying customer

Owner of this plan: John (PM). Written 2026-12-13, the day the owner said Azure is ready. Nothing is deployed yet.
Claude drives the order and may change it (CLAUDE.md); a change to this plan goes in the change log at the bottom,
with the reason.

Roadmap items are numbered as in `docs/roadmap.html` (#n). The launch steps there have no numbers, so this plan
numbers them in their roadmap order:

| Step | Launch step (roadmap) |
|---|---|
| L1 | Buy compliceontario.ca and complicequebec.ca |
| L2 | Azure setup and first deployment |
| L3 | Domains, certificates and email records (azure-domain.ps1, Ontario then Québec) |
| L4 | Try it with 3 real small businesses (one in Québec) before announcing it |
| L5 | Stripe live payments |
| L6 | Google Search Console |
| L7 | Expert review of the 9 policy templates (5 Ontario, 4 Québec) |
| L8 | Lawyer review of the legal pages, then fill in operator name, privacy email, support email, mailing address |
| L9 | Errors and omissions insurance |
| L10 | Application Insights alerts and an outside check that the site is up |
| L11 | Restore the database from a backup once |
| L12 | Support: support email, reply within 1 business day, the agent that drafts replies for a person to approve |

## The shape, and what changed from the suggested one

Four trains: R0 Private on Azure, R1 Pilot, R2 Public launch, then one release a month (R3, R4, ...).
Three changes from the suggested shape, each from something found in the repo:

1. **The domains are bought in R0, not R1.** The Québec site is chosen by its domain. On the azurewebsites.net
   address only the Ontario site exists (`azure-provision.ps1` sets `Jurisdictions__BaseUrls__ON` only), and the
   reminder and trial emails stop with an error for a Québec business when `Jurisdictions:BaseUrls:QC` is missing
   (`ReminderService`, `TrialEmailService`). So the Québec pilot cannot start before complicequebec.ca is live.
   Buying costs little and DNS plus email checks (SPF, DKIM, DMARC) take days, so the owner buys both now and
   R1 starts by running the domain script.
2. **R0 needs one small new item: a site-wide "no indexing" switch (proposed #55, size S).** Today only some
   private pages carry `noindex`; `/robots.txt` lets search engines read every public page. A setting
   (`Seo:AllowIndexing`, false by default on Azure) must make robots.txt say `Disallow: /` and add
   `X-Robots-Tag: noindex` on every response. R2 turns it on. Without it, R0 and R1 are not private.
3. **R1 needs one small new item: pilot access (proposed #56, size S).** The trial is 14 days and there is no
   admin action to lengthen it. A pilot lasts about 4 weeks. Add an admin action "extend this business's trial
   to a date", logged on the admin page; it is also what support needs later. No Stripe coupon is needed while
   Stripe is in test mode.

The lawyer is engaged at R0, not at R2. The lawyer review (L7, L8) is the longest wait on the way to the first
payment, and nothing the team builds can shorten it. Starting it now lets it run during the pilot.

## Calendar (targets; the entry and exit criteria decide, not the dates)

| Release | Target | Gate that usually decides the date |
|---|---|---|
| R0 Private on Azure | week of 2026-12-14 | DevOps audit of the 3 scripts, owner's `az login` |
| R1 Pilot | Rolling, no end date (Director decision 2026-12-21, after the owner said not to rush): each business starts when it is ready and has 4 weeks from its own start; the pilot offer stays open after the launch | applications through the pilot page (live 2026-12-14); `r1` is tagged when the first pilot business starts |
| R2 Public launch | Not before Monday 2027-02-01 (Director decision 2026-12-21): it waits for the lawyer's review of our own legal texts while that review is coming; if the lawyer declines or cannot do it, the launch goes ahead without it | go/no-go (pilots are not a gate, Director decision 2026-12-14): QA blockers and majors fixed, Winston's security review must-do list done, alert email tested; Stripe live is done, E&O insurance at first revenue |
| First paying customer | February 2027 | a pilot business converting at R2, or a trial started at R2 ending 14 days later |
| R3 First monthly release | 2027-03-01 | release check |
| R4, R5, ... | first Monday of each month | release check |

---

## R0 "Private on Azure"

**Goal.** Current main runs on `https://<webapp>.azurewebsites.net`, hidden from search, with Stripe in test mode,
backups proven and alerts working. No real customer data.

**Contains.**
- Everything on main that passes the release check: phases A to D, phase F (#23 to #33), and in phase E #40, #42,
  #50 (done), #43 Report a problem, #36 poster pack, #34 icons and Québec colour (merged, in the release check).
- #54 French without gender if it is merged before the release check starts; otherwise it moves to R1 (it must be
  in R1: pilot businesses read the French).
- New #55 site-wide no indexing switch (blocker).
- Launch steps L2, L10, L11. L1 (buying the domains) is done by the owner during R0.

**Entry criteria.**
- DevOps engineer's audit of `azure-provision.ps1`, `azure-deploy.ps1`, `azure-domain.ps1` finished; blocking
  findings fixed and merged.
- #55 built, tested, with a browser path step that checks robots.txt and the header.
- `.\scripts\release-check.ps1` says "Ready to release" on the commit to deploy.
- Go/no-go checklist (go-no-go.md), R0 column, all ticked.

**Exit criteria.**
- `azure-provision.ps1 -AlertEmail ...`, `azure-deploy.ps1`, `stripe-setup.ps1 -Target Azure` (test key) ran
  without error; `/health` answers Healthy.
- `robots.txt` on Azure says `Disallow: /`; a public page answers with `X-Robots-Tag: noindex`.
- A test sign-up, policy adoption, employee signature by link and a Stripe test payment (card 4242...) work on
  Azure, in English and French.
- L10: a forced error reaches the alert email; the health alert fires when the app is stopped on purpose.
- L11: the database restored once from a backup into a new database, the app pointed at it, a known row found,
  then the copy deleted. Time taken written down.
- Facts in docs/legal-review.md section 2 checked against the real settings: region Canada Central, log retention
  30 days, long-term backups 7 years (the provision script sets P7Y), email sent from Azure Canada Central.
- The commit is tagged `r0`.

**Who does what.**
| Who | Does |
|---|---|
| Owner | `az login` when asked; L1 buy both domains (CIRA-certified registrar, auto-renew, no add-ons); find and hire a lawyer (Ontario and Québec employment and privacy) and an errors and omissions insurer; decide the operator's legal name (person or company), needed by Stripe live, the legal pages and the insurer |
| DevOps engineer | Script audit; runs the scripts with Claude; restore drill |
| Claude | Builds #55; runs the release check; deploys; prepares the lawyer packet (legal-review.md, the 9 templates, the 3 legal pages in both languages, the Québec obligations) |
| Winston (architect) | Reviews #55 and the audit findings |
| Director | Go/no-go |

**What could slip.** The script audit finds a real problem (for example SQL firewall or managed identity access).
The owner's Azure subscription has quota or region limits in Canada Central. #54 runs late (then it moves to R1,
not blocking R0).

---

## R1 "Pilot"

**Goal.** Three real small businesses (at least one in Québec) use Complice for about 4 weeks on the real domains,
free, before anyone else is told about it. We learn what they get stuck on and fix it.

**Contains.**
- Launch steps L3 (Ontario then Québec), L4, L12 (support email and the 1 business day reply; the reply agent
  can wait for R3).
- #54 French without gender (if not in R0).
- #53 first videos: the three Québec French videos, then English, recorded on the Québec domain with demo
  businesses only; used as in-app help and uploaded to YouTube as unlisted. They go public at R2.
- New #56 pilot access (extend a trial from the admin page).
- Fixes from what the pilots report (through #43 Report a problem), in weekly small deploys.
- L7 and L8 running in the background: the lawyer has the packet.

**Entry criteria.**
- R0 exit criteria met.
- Domains bought and the name servers entered at the registrar (owner); `azure-domain.ps1` run for both domains;
  both sites answer on HTTPS; emails leave from each province's own domain (Québec emails from complicequebec.ca).
- Support address receives mail (mail forwarding set up); `Support:Email`, `Legal:PrivacyEmail` and
  `Legal:PrivacyEmails:QC` set in Azure app settings.
- Public pages indexed, app and link pages noindex (changed 2026-12-14 for Québec and 2026-12-17 for Ontario: the public pages of both
  sites were opened to search engines early, so guides and tools bring visitors before the launch).
- #56 built and tested.
- Each pilot business has agreed in writing, in plain words: free during the pilot, the legal texts are drafts
  marked as such, information and tools and not legal advice, real data may be used, and how to delete it.
- Release check "Ready to release"; go/no-go R1 column ticked.

**Exit criteria.**
- Each pilot business reached: questions answered, at least one policy adopted, employees added, at least one
  signature collected. The Québec business did all of it on the Québec site in French.
- Every report from the pilots is fixed, or written down as a roadmap item with a reason to wait.
- No open error of a kind seen more than once on the admin page.
- Support answered every message within 1 business day.
- The three videos (FR and EN) are finished and their descriptions carry the real site address.
- The lawyer's first answers are in.

**Who does what.**
| Who | Does |
|---|---|
| Owner | Buys nothing new; enters the name servers at the registrar (once per domain); opens the mail forwarding account for the support address; finds the 3 pilot businesses (one in Québec) and makes the first contact; creates the YouTube channel (Google account sign-in) |
| Claude | Runs azure-domain.ps1 twice per domain; builds #56 and pilot fixes; deploys weekly after the release check; answers support with a person approving |
| Clio (marketing) | Videos #53: records on demo businesses, subtitles, descriptions with sources |
| Winston | Starts the security review for R2 (see go-no-go.md) |
| John (PM) | Runs the pilot: weekly check-in notes per business, turns findings into roadmap items |
| Director | Go/no-go, and the decision to end the pilot |

**What could slip.** Finding 3 businesses, especially in Québec, over the holidays (most likely slip; the pilot
can start with 2 and add the third). DNS and email record checks taking days. The holidays (Dec 24 to Jan 2):
nothing is deployed in that week. A pilot finds a wrong rule: fix it with `law-change.ps1` and add it to
legal-review.md.

**Go/no-go dry run, 2026-12-21 (Director).** Ready on the team's side: CI green on 1e17660 (release check,
unit tests, browser paths, packages); both sites Healthy and answering /health/commit; privacy and support addresses
set per province; the daily purge ran on Azure at 03:29 UTC; public pages indexed, app pages noindex; Stripe live
since 2026-12-14 (both lines of the checklist updated to match). Missing: no pilot business has signed the pilot
terms yet (owner's outreach), and the `r1` tag waits for the first pilot business to start (the pilot is rolling since 2026-12-21). Nothing is deployed from
December 24 to January 2 except a fix for an outage or a security problem.

---

## R2 "Public launch"

**Goal.** Anyone can find Complice, sign up and pay. The first paying customer.

**Contains.**
- Launch steps L5, L6, L7 and L8 closed, L9.
- Lawyer's corrections to the legal pages and templates; `Legal:OperatorName`, `Newsletter:MailingAddress` set;
  `Legal:Reviewed=true` (the draft notice disappears).
- #52 required parts of a rule for your own policy, only if the lawyer asks for more than the single tick.
- Indexing on (#55 setting to true), sitemaps sent to Google Search Console for both domains.
- Videos #53 public on YouTube; newsletter sending turned on.
- Pilot businesses offered to convert (the first paying customer is most likely one of them).

**Entry criteria.**
- R1 exit criteria met.
- Every legal-review.md item answered by the lawyer and closed in the file, including the Québec items (Law 25,
  Charter of the French language, the 12 Québec obligations) and the CASL questions (tool emails, trial emails).
- L7: the 9 templates reviewed; corrections published with `law-change.ps1`.
- Security review by Winston done; no high finding open.
- Stripe live activated by the owner; `stripe-setup.ps1 -Target Azure` rerun with the live key (entered at the
  hidden prompt, never printed); one real payment of a small amount made and refunded.
- L9 insurance policy in force.
- Release check "Ready to release"; go/no-go R2 column all ticked.

**Exit criteria.**
- Both sites indexable; Search Console shows both sitemaps read.
- A real customer has paid (the first paying customer), or the date the first trials end is known.
- One week with no error alert left unanswered.
- Roadmap launch section marked done; roadmap artifact republished.

**Who does what.**
| Who | Does |
|---|---|
| Owner | Activates Stripe live (business details, bank account); signs the lawyer's and insurer's engagement and pays them; types the live key at the hidden prompt; signs in to Google Search Console and verifies both domains; gives the mailing address for CASL (a PO box is fine) |
| Claude | Applies the lawyer's corrections; turns on indexing; runs the release; asks each pilot whether to continue on a paid plan |
| Winston | Security review sign-off |
| Clio | Publishes the videos, launch news item |
| Director | Go/no-go |

**What could slip.** The lawyer's answers (most likely, and it alone decides the date). The lawyer asks for real
changes to the Québec texts or templates, which become work before R2. Stripe live verification asks for documents.
The insurer needs the operator to be a company.

---

## Monthly releases after launch

One release on the first Monday of each month, from the main branch, after the release check and the go/no-go
monthly column. A fix for a customer-facing bug or a wrong rule goes out the same week, with the same checks.
Order from roadmap phase G as it stands (phase F is already done); the team may reorder from what customers do.

| Release | Target | Contains | Why this order |
|---|---|---|---|
| R2.x weekly fixes | Feb 2027 | Fixes from the first customers; L12 reply agent if support volume needs it | First month: listen and fix |
| R3 | 2027-03-01 | #47 Was this guide useful?, #48 Monthly compliance summary | Small; bring people back; show which guides to fix |
| R4 | 2027-04-05 | #45 Activity log (design ready: docs/design/45-activity-log.md), #44 Daily law watch agent | Customers now have data to inspect; law watch replaces the weekly hand check |
| R5 | 2027-05-03 | #51 Dark theme, #35 Drawn signature, #49 Referral by accountants | Polish and growth once the base holds |
| R6 and after | from 2027-06 | #39 Training in the app (epic docs/epics/39-training, stories 01 to 05 first, its courses reviewed by the lawyer before they are published); #37 posters printed and mailed only if customers ask | Largest item; needs a lawyer review of the courses |

---

## Critical path to the first paying customer

Lawyer hired (owner, now) -> lawyer review L7 and L8 runs during R0 and R1 -> R2 entry -> Stripe live (owner) ->
first payment. Everything the team builds (R0, R1) fits inside the lawyer's time. Second path, in parallel:
domains bought (owner, now) -> azure-domain.ps1 -> Québec pilot can start.

## Person-only steps and when each is needed

| Step | Needed by |
|---|---|
| `az login` when a script asks | R0, each deploy session |
| Buy compliceontario.ca and complicequebec.ca | During R0 (blocks R1) |
| Decide the operator's legal name (person or company) | During R0 (Stripe live, legal pages, insurer) |
| Find and hire the lawyer; pay | During R0 (blocks R2) |
| Find the errors and omissions insurer; pay | During R1 (blocks R2) |
| Enter the Azure name servers at the registrar | Start of R1 |
| Open the mail forwarding account for support and privacy addresses | Start of R1 |
| Find the 3 pilot businesses (one in Québec) | Start of R1 |
| Create the YouTube channel | During R1 |
| Give the mailing address (CASL) | Before R2 |
| Activate Stripe live; type the live key at the hidden prompt | Before R2 |
| Sign in to Google Search Console, verify both domains | At R2 |

## Change log

- 2026-12-13: plan written. Domains moved to R0 (the Québec site needs its domain); #55 and #56 proposed (to be
  added to the roadmap by Claude).
- 2026-12-21: R1 becomes rolling with no end date; R2 is "not before 2027-02-01" and waits for the lawyer's review
  of our own texts while it is coming (Director, after the owner said not to rush and that the lawyer may not be
  available).
