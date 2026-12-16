# Brainstorm, 2026-12-15 (owner and Director)

Ideas only: nothing here is on the roadmap yet. The Director reviews this list when work resumes and moves what
holds into docs/roadmap.html with its order and reason. Legal references marked "from memory" go to the legal
checker before anything is built.

## 1. Connecting a company's Active Directory

- Two different needs: (1) "Sign in with Microsoft" (Entra ID, OpenID Connect) for the owner and managers, matched
  on the verified email, keeping one email = one account = one business; (2) staff list sync from the directory
  (read-only: name, work email, job title, active or disabled; a directory id per employee so renames don't
  duplicate; disabled people archived). Employees still never get accounts.
- Never connect to an in-house AD server over the internet; Entra ID covers it. SCIM later for Okta or Google.
- Trigger: a pilot or paying customer asks, or trials stop at "add your staff". Sign-in first (small), sync second.

## 2. Other ideas (★ = Director's first picks)

- ★ Industry starter packs (restaurant, construction, daycare, cleaning, retail): also good for search.
- ★ Anonymous concern box for employees (harassment, safety), through a link, no account.
- ★ "Inspector at the door" mode: one phone screen with what an inspector asks first.
- ★ Year-end check: a 2-minute walk-through each January that updates what may apply.
- ★ Read-only sharing link for the accountant or inspector, for 7 days, in the activity log.
- Answer from the reminder email (resend, mark poster given) without signing in.
- Photo of a signed paper sheet recognised automatically.
- Departure checklist with official sources.
- Policies read aloud (FR/EN); courtesy translations marked "for understanding only".
- "My documents" link for an employee, even after leaving.
- QR code on printed documents to check they match the version signed.
- Business support partners (chambers, CFIB) with a code and a shared dashboard; referral credit.
- Free public self-check quiz ending with an emailed summary.
- Later: payroll connection (Nethris, Employeur D, Wagepoint), incident reports from a phone, team training
  calendar with booking links, sector add-ons (construction).

## 3. Importing a business's existing policies

- Yes, with one firm line: we move their documents, we never review or rewrite them (review or rewriting would be
  legal services: Ontario Law Society Act, and Québec has similar rules, from memory). Allowed: a factual list of
  topics an official guide names, with its source; the owner decides.
- Bulk, not one by one. Target: 20 documents in under 5 minutes of the owner's time. Ways in: drop a folder or a
  ZIP, forward an email, connect OneDrive, SharePoint or Google Drive, photograph a paper binder, split one big
  handbook by its headings.
- The app sorts in the background: kind of document, English and French pairs, duplicates and older versions, who
  signs. Then one review screen, side by side with the original on tap, and "Adopt all". Poor scans are flagged and
  never adopted without a look.
- Done by an email agent, with no Complice person reading anything: a per-business import address
  (import+code@ the province domain, one Microsoft 365 mailbox, separate from support@); the sender is checked;
  drafts land only in that business's account; the owner adopts in the app; the mail is deleted after processing.
  AI suggests labels and splits only, never changes a word. Attachments are limited to Word, PDF and images, with
  no macros, a size limit and Microsoft's scan. Our admin page shows counts only.
- Québec angle: "bring your English policies, get them in French" (Charter of the French language, written
  communications to staff in French). Human translator, the owner approves, both versions signed.
- Order: self-serve import (in the subscription), then French translation (paid, Québec), then done for you
  (paid, per batch, for example $99 for up to 10).

## 4. Paper-only businesses and a print service

- No print partner for now (low volume, personal data to a third party, stale fast; mailing printed policies was
  already refused under #37).
- Instead: a print-ready binder (cover, tabs, page numbers, sign-off sheets, black and white), "print only what
  changed", a help page on getting the PDF printed at a print shop, and photographed signed sheets in.
- Reconsider if pilots ask for mailed binders: a Canadian print-and-mail service (PostGrid, from memory), paid per
  order by the owner after approving it, data location checked first. Pilot question: "How do you keep your HR
  documents today: paper, computer, or both?"

## 5. Training

- Policies stay the core; training is the second pillar, built the same way: the owner adopts it ("for everyone,
  new hires or managers"), the employee completes it from the same one-link checklist, and we keep the proof.
- Three kinds: (1) official free courses (Ontario worker awareness, government resources), which we link to and
  the employee uploads the certificate or the owner confirms; (2) our own short courses only where no good free
  one exists (first: Québec harassment awareness), with full proof; (3) provider-only training (Québec first aid
  by CNESST-recognised trainers, forklift), which we only record with its expiry (#95).
- Order: policies with quiz (done), quick record (#95), official links in the checklist, the first own course,
  then more only where pilots ask. Feeds #39.

## 6. Law 25: complexities

- **Data stored outside Québec (biggest point).** Azure Canada Central is in Toronto. For a Québec business this
  is a communication outside Québec, which needs a privacy impact assessment (s. 17, from memory). Idea: a
  ready-made assessment sheet for every Québec customer (where data is, access, encryption, backups,
  subcontractors such as Microsoft and Stripe, incident process). Later option: Québec data in Canada East
  (Québec City) as a selling point.
- **Service provider contract.** Our terms need a clear data processing section (what we do, security,
  subcontractors, deletion). On an incident we tell the business at once; it notifies the CAI and the people
  affected when there is a risk of serious harm.
- **Notice at collection on the signing page:** what is collected (name typed, IP, browser, answers), why, and
  who to contact. To check against the law.
- **New features:** minimal fields for directory sync; delete-after-processing and no human reading for imports;
  AI never makes decisions about a person; a truly anonymous concern box (no IP); no health details in training
  records unless needed.
- **Our own use:** counts only, never customer content, without consent.
- **Retention:** the 30-day deletion after closing versus employers' longer duties; the closing email pushes the
  export.
- **Complice as a Québec company (#89):** its own person in charge (by default the CEO), privacy policy and
  incident register.
- Other provinces: Alberta and BC have their own private-sector laws; Ontario businesses fall under PIPEDA.
- Director: the assessment sheet and the signing-page notice come first when work resumes, before paying Québec
  customers.

## 7. Drawn signature

- Not planned. Today the employee types their own name, which is a signature under Civil Code art. 2827 (a name
  or personal mark showing consent). What makes the proof hold is the personal link, the name typed by the person,
  the text fingerprint, the journal and the receipt, not the shape of a drawing.
- A drawing would add familiarity (older owners and staff, signing on the owner's tablet in the shop), not proof.
- If added after pilots ask: typed name stays required, drawing optional on top; save the picture only, never
  stroke speed or pressure (that would be biometric data and a database to declare to the CAI, from memory);
  typing always available for accessibility; the certificate says "name typed, and a drawn mark added".
- Pilot question: "Would your staff prefer to draw their signature?"

## 8. Second batch of ideas (★ = Director's first picks)

- Making it stick: ★ a monthly "what changed" summary with "Nothing to do this month" when all is well; an
  "all signed for 6 months" streak (never a compliance promise); a view per location for owners with 2 or 3 sites;
  delegate new hires at one location to a manager with her own weekly email.
- Employees: a welcome page from the business before signing (welcome message, first day, where to go, who to
  ask); ★ text message reminders once pilots show how many staff never read email; a three-line "what this means
  for you" summary at the top of our templates, written by us, full text below.
- Growth without ads: ★ free tools that rank on Google (Québec statutory holidays and what you owe, a vacation pay
  calculator QC/ON, a "how many employees do I count?" helper), each ending with "Complice does the rest"; try a
  template without signing up (watermarked sample PDF); an accountant toolkit (monthly email of clients with gaps,
  white-label reports); 30-second YouTube Shorts per rule, each with its official source on screen.
- Trust and launch: ★ a public "How we keep your data" page (where the data is, who can see it, the journal chain,
  backups, the Law 25 assessment sheet); a public status page; a founding customer program (first 20 Québec
  businesses, locked price for life, a 20-minute call each month).
- Business model to test in pilots: price per employee above a threshold; a one-time $149 guided setup by screen
  share; a yearly plan with the French translation included for Québec businesses with English documents.
- Further out: each law change explained in plain words for a 10-person business, emailed only to the businesses
  it affects; public CNESST statistics for the business's size and industry to make prevention concrete; short
  French videos for employees on their rights, sourced and neutral.

## 9. AI: where our edge comes from

- The threat: any owner can ask a general AI chatbot for a policy text for free, so a plain policy text is losing
  value. What a general AI does not give: (1) proof (who signed which version, certificate, receipt, journal);
  (2) kept current (the law changed, who must sign again); (3) trusted Québec French tied to official sources with
  dates; (4) done in the business (sent, signed, reminded, in the binder, inspector-ready). Our AI strengthens these
  four instead of competing at writing text.
- Ideas: ★ "Ask Complice", answering only from our versioned library of official texts, quoting the article, the
  link and the date checked, and saying "I can't answer that, here is who can" when it is advice; ★ an AI law watch
  that compares the official pages we follow each week and summarises what changed for the legal checker and the
  Director (keeps "we check weekly" cheap; feeds versions and who must sign again); quiz questions drafted from the
  owner's own policy, approved by the owner; "what does this mean?" for employees, explained from that text only and
  labelled as an explanation; the document import of section 3; translation drafts for the human translator; support
  drafts (live); an inspector briefing built from the business's own records, facts only.
- Rules: sources or silence; never decides for the owner (Ontario Law Society Act; Law 25 rules on decisions made
  automatically about people); never trained on customer data, the AI service runs in Canada, said publicly; every
  AI answer logged (question, sources, version) so a wrong answer can be traced, fixed and the businesses told; a
  person reviews anything that becomes a document.
- Message: not "AI-powered compliance" but "Answers with their sources. Proof that holds up."
- Start: the AI law watch first (protects the product), then "Ask Complice" (the visible difference). Both rest on
  one asset worth building now: a clean, versioned library of the official texts we rely on.

## 10. Law 25: where our edge comes from

- Competitors (not yet scanned; Mary to list the Law 25 tools and kits for small Québec businesses with names,
  prices and sources before more Law 25 is built): privacy consultants and law firms (thorough, costly), dedicated
  Law 25 software (built for privacy officers in mid-size companies), free kits (CFIB, the government register
  model).
- Our edge is Law 25 built into what a small employer already does in Complice, not a separate tool:
  1. the staff privacy notice is signed in the same one-link checklist as the policies, with the same proof;
  2. what is already in the account (staff, policies, access, subcontractors) pre-fills the person in charge, the
     inventory and the retention schedule;
  3. the assessment for data sent outside Québec, pre-filled from the software the owner ticks (Microsoft 365,
     QuickBooks, a US scheduling app), sourced, reviewed and kept by the owner;
  4. deadlines that remind themselves: a 30-day clock on access and correction requests, an incident starting the
     register entry and the notify-or-not questions, a yearly privacy policy review (#92);
  5. proof of every step in the same binder, for a CAI inspection as for a CNESST one;
  6. we practise what we sell: Complice's own Law 25 setup is public;
  7. native Québec French and CAI sources with dates, never "you must";
  8. included in the plan, not sold separately.
- Not our market: large organisations, complex assessments, breach investigations, health data; we say "get a
  privacy specialist" and link the directories.
- Message: "Law 25 for a 10-person business: done in the same place as your policies, with the proof."

## 11. Finding pilots without going door to door

- Search alone will not bring the first pilots (Québec pages open to Google since 2026-12-14; ranking takes months)
  and a pilot needs a person asking.
- Channels, best first: accountants and bookkeepers (one yes brings 3 to 10 clients; the accountant plan exists);
  people the owner already knows; business support organisations (chambers, SADC, PME MTL, local development
  offices; the page exists); a useful post in Québec entrepreneur groups ending with a call for 5 pilots; careful
  one-by-one outreach by a person (CASL limits commercial email without consent; B2B calls generally allowed; both
  from memory, for the legal checker).
- Target idea: 5 Québec pilots by the end of January, in 2 or 3 industries.
- A pilot kit could be prepared (one-page offer FR/EN, accountant email and call script, list of chambers and
  development offices, a group post, a tracking page); the first conversations need a real person.

## 12. Reviews

- Google reviews need a Google Business Profile, meant for businesses that meet customers in person; online-only
  businesses are not eligible (from memory, check Google's current rules).
- Instead: software review sites (Capterra, GetApp, G2), which rank on Google for software searches; testimonials on
  our own site (owner's first name, business type, city, written permission); one line from an accountant.
- Timing: after the pilots; ask right after a good outcome (first complete binder, a month with nothing missed), one
  click.
- Rules: never fake or buy reviews (Competition Act, from memory); ask every customer, never only happy ones
  (no review gating); disclose any incentive; written permission for testimonials, never an employee's name or a
  complaint.
- Order: pilot testimonials on the site first, then Capterra and GetApp at about 10 paying customers, then G2 if
  accountants use it.

## 13. Contracts, signed like policies

- Yes to signing, no to writing. Value: the new hire's first day complete in one link (contract, policies,
  course); one tool fewer than Word + email + DocuSign; the same proof.
- Different from policies: individual fields (salary, title, hours, start date); two parties sign (employee, then
  the owner countersigns); much higher legal risk if we provide the text (Ontario courts often strike down
  termination clauses, Waksdale from memory; Québec non-compete and probation clauses need care; templates would
  read as legal advice, Ontario Law Society Act line); Québec language rule (a written individual employment
  contract in French unless both parties expressly wish otherwise after seeing the French, from memory, linked to the
  Charter s. 41 work of 2026-12-15); salaries are sensitive personal information.
- Shape: bring your own contract (upload, mark the personal fields, filled per person, wording never touched); the
  employee signs by link, the owner countersigns in one tap, both get certificate and receipt; a factual French-first
  notice for Québec with the source, leading to the paid translation; reminders for end of probation, fixed-term end
  and renewal; contracts with pay visible to the owner and the person only; no contract templates from us (maybe
  later a sourced list of topics with "have a lawyer review it").
- Same mechanism, lower risk, first: offer letters, confidentiality agreements, equipment acknowledgements.
- Order: after the document import (same upload-and-fill pipeline). Pilot question: "How do you do contracts today?"

## 14. Contracts: signing without a drawing, and placing the signature in a file we don't own

- A typed name entered by the person through their own link is a valid electronic signature (Québec: Civil Code
  art. 2827 with C-1.1 s. 39, read 2026-12-15; Ontario: Electronic Commerce Act s. 11, which from memory excludes
  wills, powers of attorney and land transfers, not employment contracts; to confirm). A drawing is not required.
- Level 1, simplest and safest: keep the owner's PDF exactly as uploaded with its fingerprint; the signed version is
  the original plus our certificate pages appended (typed name, date and time, the original's fingerprint, journal
  entry, countersignature). Same as policy certificates; the original pages stay untouched. Downside: the name is
  not on the document's own signature line.
- Level 2, in place like DocuSign: (a) markers in the owner's Word file ({{employee_signature}}, {{date}},
  {{salary}}), filled with Microsoft's Open XML SDK, converted to PDF, the marker positions found in the PDF and the
  name and date placed there ("anchor tags"); (b) drag-and-drop boxes on a page preview once, saved as a template;
  (c) automatic suggestions from "Signature:", "Signé par", underscore lines, confirmed by the owner. Word to PDF
  needs a converter (QuestPDF only writes PDFs): LibreOffice on the server or a paid library; the owner approves the
  converted PDF, which becomes the document of record.
- Level 3, seal: a PDF digital signature so Adobe Reader shows "not modified since signing"; a certificate trusted
  by Adobe costs a few hundred dollars a year (from memory); mind PDF library licences (iText is AGPL unless paid).
  Winston chooses.
- Order: level 1 with typed name and one-tap countersignature; level 2 when pilots want the name on the line;
  level 3 when signed documents often leave our system.
- Owner's simplification (adopted as the new level 2): PDF only (Word users save as PDF); the employee types their
  initials once and every page gets the same small block in the same corner ("Initials: M.F. · Employer: J.T."
  with dates), the owner's initials added at countersigning; a page added after the last page with both typed
  names, dates and times, the original's fingerprint, the journal entry and the certificate summary; the uploaded
  PDF and its fingerprint kept untouched. Nothing to detect, works for scans, familiar from paper, and the employee
  goes through every page first ("page 3 of 5 viewed" in the journal). To handle: a free corner checked, else
  another corner, else a thin band below the page; locked PDFs refused; form fields flattened at signing; QuestPDF
  can merge and overlay existing PDFs in recent versions (from memory, Winston confirms); personal fields prepared
  by the owner in each PDF for now. New order: certificate appended (level 1), then this, then the Adobe-recognised
  seal; Word markers become "maybe later".
- User interaction (sketch):
  1. Owner, about 1 minute, from the person's page, "Add a contract to sign": upload the PDF; preview each page
     with where the initials will go; who signs (employee, then employer); Québec language check with the source
     ("Send anyway" or "Upload the French version"); "Send to Léa for signature". Joins the new-hire checklist when
     due on the first day.
  2. Employee, on a phone, 2 to 4 minutes, one email "Café Martin asks you to sign your employment contract":
     opening screen (4 pages, about 3 minutes, Start); page by page with "I've read this page" (journal: page
     viewed); initials typed once into an empty box, shown in the corner of every page as she goes; a summary, the
     full name typed into an empty box, "I agree to this contract", Sign; done screen with her copy marked "waiting
     for the employer's signature". The same link resumes where she stopped.
  3. Owner, 30 seconds, "Léa signed her contract. Countersign it": one screen, initials typed once and saved, name
     typed, Countersign; both get the final PDF and the certificate by email; in her file and the binder.
  - Status in plain words on the person's page, in "Who has not signed" (waiting for her / for you) and on the
    dashboard ("1 contract to countersign").
  - Corner cases: "Cancel and replace" before she signs (old link names the business and points to the latest
    email); "I have a question" sends a message to the owner, no editing in Complice; no email: QR on the owner's
    tablet with the device line on the certificate.
  - Left out on purpose: drawing, dragging fields, editing the contract in Complice.
- Compared with DocuSign and SignWell: they win on fields anywhere, many signers, identity checks, the
  Adobe-recognised seal, templates and bulk send; we win on contract + policies + training in one link, proof in the
  inspection binder and journal, Québec French and the Charter check, included in the plan. Don't compete on general
  e-signature; win on signing within onboarding.
- Their APIs (from memory, prices to check): DocuSign (complete, best known, costly per envelope at small volume);
  SignWell (simple, cheaper, made for embedding); Dropbox Sign and Adobe Acrobat Sign (in between); Notarius /
  ConsignO (Québec, certificate-based signatures used by Québec professionals, stronger legal weight, data in
  Canada, harder to integrate). Calling them means a cost per contract (we pay and charge, or the owner connects
  their own account), Law 25 transfers if documents are stored in the US (some offer Canadian storage, DocuSign from
  memory), proof split between their audit trail and our journal (fetch their signed PDF and certificate into the
  binder), and a different screen in the middle of our one-link checklist.
- Order: (1) our simple flow, included; (2) close the gap cheaply: a 6-digit code emailed (later by text) before
  signing, recorded on the certificate, then the Adobe-recognised seal; (3) "Already using DocuSign or SignWell?
  Connect it": send through the owner's own account, bring the signed PDF and certificate back into the binder;
  (4) Notarius for Québec later if pilots or accountants ask.
- Message: "Use DocuSign for your sales contracts. Use Complice for everything your employees sign, all in one link,
  with the proof ready for an inspector."
- Owner's refinement (adopted for contracts): "Create your signature" once at the start, like DocuSign's "adopt your
  signature": full name typed (always required, it identifies the person and is the legal signature); initials
  filled from the name, editable; style Typed (default, always available) or Drawn (picture only, never stroke speed
  or pressure). Then on each page an "I initial this page" button, shown once the bottom of the page is reached,
  placing her initials at once and recording the time of each tap in the journal. At the end a summary ("4 pages, all
  initialled"), "By signing, I agree to this contract", Sign, her signature placed on the final page with name, date
  and time. The employer does the same to countersign; signatures and initials saved per person and per business,
  confirmed each time, never reusable by anyone else. Certificate: "Name typed · Signature style: drawn · Initials on
  4 of 4 pages, times listed". Policies keep the typed name and quiz, no per-page initials.
- Technical assessment (PDF only; libraries and licences from memory, Winston confirms): upload checks with PdfPig
  (Apache); phone page viewer with Mozilla PDF.js in the browser (nothing rendered on our server); free-corner check
  from PdfPig text and image positions; initials stamped on existing pages with PDFsharp (MIT) or QuestPDF overlay;
  final page with QuestPDF as for certificates; drawing pad with signature_pad (MIT) on an HTML canvas; typed style
  in an embedded SIL OFL script font. Most of the work is the flow (initial each page, sign, countersign, statuses,
  resume, journal, certificate, binder), similar to policy signing. Tricky PDFs: scans (thin band below the page),
  rotated and odd sizes (tests with samples), forms flattened with qpdf, uploads re-saved through qpdf (no scripts,
  original fingerprint kept), limits about 10 MB and 30 pages. Avoid iText (AGPL unless paid). Size: 2 or 3 slices,
  like the certificate work: (1) upload, viewer, initials, final page, statuses; (2) create your signature,
  countersign, certificate, binder; (3) tricky PDFs and the 6-digit code.
- Unsupported PDFs: checked at upload, before anything is sent, with the preview showing exactly what the employee
  will see. Refused, each with one clear action: not a PDF (how to save as PDF from Word, Google Docs, Pages);
  password-protected; over the limit (size or pages, with a tip); damaged; already digitally signed (initials would
  break it; upload the unsigned version); dynamic Adobe forms (print to PDF). Warnings that still go ahead: scanned
  pages (band below the page), no free corner, fill-in fields locked at sending, Québec English-only check. An "I'm
  stuck" link to the help page for that case, and support sees which check failed. Refusals counted by type (counts
  only) to decide what to support next.
- Rebuilding odd PDFs without changing the content (tools and licences from memory, Winston confirms):
  automatic fixes for slight damage (qpdf repair, Apache), editing restrictions without an open password (removed,
  it is the owner's own document), fill-in fields (flattened, values kept), rotated, landscape or odd-sized pages
  (placed upright on a standard page at the same scale), no room for initials (thin margin added), hidden scripts
  (re-saved clean); last resort, the "print copy" (pages rendered as high-resolution images, rebuilt, invisible
  recognised text added). Not fixed: open passwords (the owner may type it once; never guessed), already digitally
  signed (rebuilding voids it), dynamic Adobe forms, badly damaged files.
- Proof nothing changed: the original kept with its fingerprint; every page of the original and the rebuilt copy
  rendered and compared automatically, stopping on any real difference; the owner approves side by side ("This is
  the same document"); the certificate says "Rebuilt from the original (fingerprint …): form fields flattened,
  margin added. Original kept." Avoid Ghostscript (AGPL); use qpdf for repair and PDFium (BSD) for rendering.
- Raising concerns about a contract's content: we can raise topics, never judge a clause. Saying a clause is
  invalid is legal services (Ontario Law Society Act) and a reserved act in Québec (legal advice and opinions, Barreau
  law, from memory); and flagging some issues gives false comfort about the rest. So: AI recognises the topics the
  contract covers (non-compete, probation, termination and notice, overtime, vacation, language) and shows, per
  topic, what the official source says (for example Civil Code art. 2089 for non-compete, from memory), each read by
  the legal checker with its date. Same disclaimer every time ("information, not a review; only a lawyer can tell
  you whether your clauses are valid"); never "no issues found" ("we didn't recognise any of the topics we cover;
  that doesn't mean the contract is fine"); sending is always the owner's choice; a lawyer link per province (Barreau
  du Québec and Law Society of Ontario referral services), later maybe a partner firm's fixed-price review paid to
  the firm directly (referral only, legal checker reviews the arrangement). Firmer only on the plain fact of
  language in Québec. Edge: DocuSign and SignWell say nothing about content. Legal checker approves the wording
  before any build.

## 15. A partner lawyer (shortlist only; owner decision 2026-12-14 "no lawyer for now" stands)

- Profile: employment law in Québec and ideally Ontario (one national firm or one firm per province); privacy
  (Law 25) and technology / SaaS terms experience; works in French; fixed prices (template review, then a yearly
  fee for upkeep); has worked with legal tech companies and knows what we may and may not do.
- Ontario idea to check: the Law Society of Ontario's Access to Innovation program (from memory), where legal
  technology providers operate with the Law Society's approval and oversight; it could answer the Law Society Act
  s. 1(6) risk better than any disclaimer.
- What it could cover: "reviewed by" on templates and legal pages, dated and versioned (first trust item in Mary's
  research); a yearly fee to review each change the law watch finds; our own terms, the two companies (#89) and the
  Ontario question; referrals of owners who need real advice. Lawyers' rules limit fee sharing with non-lawyers and
  paying for referrals (from memory): the partner bills owners directly, we only refer and take no cut unless their
  rules clearly allow it.
- When wanted: Mary builds a shortlist of 5 to 8 from public sources (Barreau du Québec and Law Society of Ontario
  directories, firm websites, Lexpert or Chambers, lawyers publishing on Law 25 or small-business employment law),
  each with focus, languages, fixed-price offers if shown, legal tech experience and sources. Nobody is contacted
  and no owner details go to any site; the first contact is the owner's.
- First search, 2026-12-15 (public pages only, nobody vetted or contacted):
  - Ontario Access to Innovation: launched October 2021 as a five-year regulatory sandbox; legal technology
    providers, including non-lawyers, offer legal services under Law Society oversight and reporting; good
    performers can get a permanent permit; Willful and Doormat approved. Current status (ended, extended or
    permanent) not confirmed: check first on lso.ca. Could answer the s. 1(6) risk.
  - One national firm: Fasken publishes fixed-price packages for labour, employment and human rights (prices not
    shown), has Montréal privacy and technology lawyers (Law 25, startups), offices in Québec and Ontario.
  - Québec, to compare: Langlois (technology, privacy and data governance partner), Lavery (labour and employment);
    privacy and technology lawyers also at BLG, McCarthy Tétrault, Davies, Dubé Latreille.
  - Ontario, small employers: Achkar Law (workplace policies, flat-fee consultations; Toronto, Ottawa, BC),
    Nelligan (Ottawa, employers).
  - Cost signals (third-party estimates): harassment policy drafting about $1,000 to $3,500; review often $300 to
    $600 an hour. A first review of our 10 templates, terms and Law 25 pages could plausibly be in the low tens of
    thousands (extrapolation, not a quote); a fixed-price package caps it.
  - Side findings: Silaws publishes on Québec small-business workplace policies (possible competitor, for Mary);
    the Barreau du Québec publishes a Law 25 checklist and a start-up guide with the Jeune Barreau de Montréal.
  - Paths: check Access to Innovation first (Ontario); one national firm for everything (simplest, costlier); or a
    mid-size Québec firm plus a small-employer Ontario firm (cheaper); the owner's notary friend for Québec
    non-contentious items. First step when the owner decides: ask 2 or 3 for a fixed-price offer.
  - Sources: https://www.lawtimesnews.com/practice-areas/real-estate/ontario-regulator-approves-real-estate-legal-tech-firm-doormat-as-part-of-innovation-program/377793 ,
    https://www.slaw.ca/2021/05/03/regulatory-innovation-with-a-legal-tech-sandbox/ ,
    https://www.fasken.com/en/services/innovations/labour-employment-and-human-rights-fixed-price-packages ,
    https://langlois.ca/en/?p=2873 , https://www.lavery.ca/en/legal-services-expertise/329-3-labour-and-employment.html ,
    https://achkarlaw.com/employer-lawyer/workplace-policies/ ,
    https://lawyerinfo.ca/guides/money-taxes-ip/how-much-does-it-cost-to-draft-a-workplace-harassment-policy-in-canada/ ,
    https://silaws.com/workplace-policies-harassment-remote-ai-canada-2026-fr/ ,
    https://cms.barreau.qc.ca/media/deknztxe/aide-memoire-loi-25.pdf
- Budget estimate (Director's extrapolation from $300 to $600 an hour, not quotes): 10 templates both languages
  30 to 50 h; terms, privacy, disclaimer, purchase acknowledgement per province 15 to 25 h; the "what may apply"
  list (30 to 40 obligations) 15 to 30 h; Ontario Law Society Act or Access to Innovation 5 to 15 h; signature
  proof QC and ON 5 to 10 h; subtotal about 70 to 130 h, about $25,000 to $60,000; guides 20 to 40 h more if all
  are reviewed. Phases: (1) before the paid Québec launch, about $10,000 to $20,000 (Québec templates, terms and
  privacy, the Québec list, signature proof); (2) before the paid Ontario launch, the Law Society Act question
  first ($2,000 to $5,000, or Access to Innovation), then Ontario templates and terms ($10,000 to $20,000);
  (3) guides by sample, the legal checker keeps verifying sources; (4) yearly upkeep perhaps $5,000 to $10,000 per
  province. Lower it with fixed-price packages, the legal checker's ranked file, the notary for Québec
  non-contentious items, a mid-size or small firm. Not included: E&O insurance, translation, the two companies.
- SJ Laliberté (https://www.sjlaliberte.com/, read 2026-12-15, owner's suggestion): Me Renaud Laliberté, Barreau du
  Québec since 2011 and State Bar of California; about 15 years in technology law (Fasken, then legal lead at a
  public gaming tech company); IAPP CIPP/C and CIPP/E. Covers Law 25 and privacy (privacy policies, DPAs, external
  privacy officer), SaaS terms and contracts, AI governance. Not mentioned: employment law, workplace policies,
  Ontario. French-page prices (CAD, plus taxes): self-serve launch documents $700; Launchpad $2,200 one time with 3
  hours included; $550 an hour; part-time legal department from $9,500 a month, 6-month minimum (English pages show
  US$500, US$1,500, US$400 an hour, US$7,000 a month). Fit: our own SaaS terms, privacy policy, service-provider
  section, Law 25 assessment sheet, later AI use rules, probably the Launchpad plus a few hours (perhaps $3,000 to
  $6,000 instead of $5,000 to $10,000). Does not replace a Québec employment lawyer (templates, the list) or an
  Ontario lawyer. Before deciding: check the Barreau du Québec directory, and ask in writing whether the Launchpad
  covers a two-province bilingual SaaS, in Canadian dollars. Nothing sent to him.
- Owner's challenge ("the templates are the government's, why a lawyer?"): our templates are our own texts written
  from official sources (Ontario Code of Practice and ESA sections; the 9 elements of LNT s. 81.19 as the CNESST
  lists them; CNESST pages for the action plan and prevention program; our own Law 25 privacy policy), filled from
  answers, rewritten in gender-neutral French, versioned. A lawyer would review our wording. Still needed even with
  government texts: the Ontario Law Society Act question (filling in for someone), the "what may apply" list (our
  logic), our terms and liability, and the "reviewed by" trust badge.
- Cost cut idea, the "official model" approach: where a current official model exists and its terms allow reuse in a
  paid product, use it word for word with only the blanks filled, labelled "Official model from the CNESST" or "From
  the Ontario Code of Practice" with link and date; keep our own texts only where nothing official exists
  (disconnecting from work, electronic monitoring, Law 25 privacy policy, action plan details). The template review
  could shrink a lot (Director's guess: phase 1 maybe halved). The legal checker first confirms which official
  models exist and are current (the CNESST harassment model and the 2024 changes), each government's reproduction
  terms (from memory, not automatically free for commercial use), the plain wording about following the Code of
  Practice (helps, not the only way, from memory), and uses both official language versions, never our translation.
- "Our text is always a suggestion, the owner reviews and approves": that is our model and our main protection
  (terms, acknowledgement before purchase, the Ontario safe line, information not advice). It reduces the risk, it
  does not remove it: the owner usually cannot judge whether a policy has every required element, so a wrong
  suggestion is still our mistake; disclaimers cannot exclude intentional or gross fault in Québec (Civil Code
  art. 1474, from memory) and courts may weigh reasonable reliance; the Ontario question is about our activity, not
  the customer's consent; marketing claims stand on their own (Competition Act). The lawyer is not what makes us
  legal: sources, "may apply", owner chooses and completes, the acknowledgement, terms with a cap, E&O at first
  revenue and the official-model approach make us defensible for Québec pilots and early paid customers (owner
  decision "no lawyer for now" stands). A lawyer becomes worth it before the paid Ontario launch (Law Society Act or
  Access to Innovation) and when revenue allows (our own texts, the "reviewed by" badge).
- Why a lawyer is a gate before the paid Ontario launch but not in Québec: Ontario's Law Society Act defines legal
  services to include selecting and completing documents that affect someone's legal interests on their behalf
  (s. 1(6)), the legal checker's one serious risk, and the LSO enforces it (Access to Innovation exists because of
  it); the risk is operating without authorization, which threatens the whole Ontario offering. In Québec the acts
  reserved for lawyers centre on legal opinions and court documents, and notaries' on certain deeds (from memory),
  further from "may apply" policy templates with sources; there the main risk is a wrong template, reduced by our
  protections. To do: the legal checker reads Québec's reserved-acts rules (lawyers and notaries) to confirm this
  instead of relying on memory. Commercially Québec stays first (little software competition, French advantage,
  pilots); Ontario after, which leaves time to settle the legal question.
- Owner's idea: show only official government models or what the owner uploads, nothing written by Complice. Yes,
  possible and strong: Complice becomes where official texts and the owner's own policies are signed, tracked and
  proved. Official models shown word for word, labelled with source and date checked; the owner fills the blanks
  themselves (further from "completing on their behalf" in Ontario). Benefits: we no longer author legal text, better
  Ontario position, stronger trust ("the CNESST's own model"), a much smaller lawyer review (terms, the list, the
  Ontario question), and value aligned with proof rather than text.
- Gaps where no official model may exist (from memory): Ontario disconnecting from work and electronic monitoring;
  Québec prevention program (CNESST form not yet available) and the Law 25 privacy policy (CAI guidance, model
  unsure). For gaps: a guided checklist from the official source next to the owner's own policy (structure, not
  text), or our own text clearly labelled "Complice draft, not an official model" until a lawyer reviews it.
- Checks: each government's reuse terms for a paid product (else link to the official file, the owner downloads,
  fills and uploads); display official files nicely on a phone without changing a word, with the original linked;
  each government's own French and English versions, never our translation; the law watch follows each model and
  tells owners of a new version.
- Impact: replace our 4 Québec and 6 Ontario templates with official models where they exist, old adopted versions
  and signatures stay valid, the rest become checklists or labelled drafts.
- First step: the legal checker's sourced inventory of official models (what exists, current version, languages,
  reuse terms, gaps); it decides how much of the switch is possible.
- Québec-only review, keeping our texts as they are (Director's extrapolation, $300 to $600 an hour, not quotes):
  Option A, the 4 Québec templates in French and English (harassment policy 3 to 5 h, action plan 2 to 4 h,
  prevention program 3 to 5 h, Law 25 privacy policy 3 to 5 h, English checked against French 2 to 3 h): 13 to 22 h,
  about $4,000 to $12,000. Option B, A plus the Québec "what may apply" list (6 to 12 h), our Québec terms,
  disclaimer, privacy policy and purchase acknowledgement (8 to 15 h) and the signature proof wording (3 to 6 h):
  30 to 55 h, about $9,000 to $30,000. Low end by splitting (SJ Laliberté Launchpad $2,200 plus a few hours for
  terms, privacy policy and the Law 25 template; a Québec employment lawyer or small firm for the other 3 templates
  and the list), the notary friend for non-contentious items, sending docs/legal-review.md so they confirm rather than
  research, and a fixed price on a listed scope. Realistic target about $5,000 to $10,000. Not covered: Ontario,
  guides, future changes (a small yearly fixed fee later).
- Does the business work if every law change needs review? Yes: legal upkeep is a fixed cost shared by all
  customers (each owner alone would pay per change). Rough figures (Director's estimates, not quotes): 2 to 6
  template-affecting changes a year per province (from memory: QC harassment 2024, Law 25 2022 to 2024, health and
  safety reform phased to 2025 and beyond, Charter 2022 to 2025; ON a Working for Workers act almost yearly); a
  narrow review 1 to 3 h, about $500 to $2,000 each; about $2,000 to $8,000 per province per year (cap with a yearly
  fixed fee); E&O perhaps $1,000 to $3,000 a year (check at first revenue). At $29 a month, about $300 a year net per
  customer: 10 to 35 customers per province cover upkeep and insurance; the first Québec review ($5,000 to $10,000)
  pays back with 20 to 35 customers in a year. Kept cheap by official models (government updates the text), the AI
  law watch (the lawyer reviews only the difference), the legal checker's preparation, and "information, not advice"
  (no lawyer per guide). Fails if we stay under about 20 to 30 paying customers per province for long, or add
  provinces too early (each adds a fixed legal cost; Alberta stays proposed).
- How government models lower the cost (Director's estimates, not quotes; model availability from memory, legal
  checker to confirm): the lawyer reviews only what we add (applicability list, filled blanks, help text, terms),
  not the policy text. Québec first review about 6 to 12 h, $2,500 to $7,000 (was $4,000 to $12,000); the privacy
  policy (Law 25) has no full model and keeps a real review. Upkeep: the government updates its model, we swap and
  date versions and ask for new signatures; the lawyer checks only applicability changes, about $1,000 to $4,000
  per province a year (was $2,000 to $8,000); break-even about 6 to 20 customers per province. Lower exposure (the
  wording is the government's) and an easier E&O case. Availability: QC CNESST harassment model yes, prevention
  tools partly, Law 25 guides only; ON harassment sample partial, health and safety guidance, disconnecting and
  monitoring guidance only. Limits: Crown copyright (link and help fill, ask permission before copying; Ontario
  limits commercial reuse, from memory); models may lag the law (law watch compares dates, warns owners); models
  are generic (our value is choosing, filling, signing, proof); where no model exists most legal cost remains.
- Owner reviewed all policies: harmless. Director agrees the text is low risk; the risk is reliance after a
  customer's own problem (an inspection finds a missing required element, a wrong "doesn't apply", an outdated
  version kept, marketing read as a promise). Likelihood low, size limited (small claims, about $15,000 QC and
  $35,000 ON from memory; terms cap liability). Supports "no lawyer for now"; a later lawyer reviews the
  applicability rules, our terms and marketing wording, not the policy text.
- DECISION (owner 2026-12-15, accepted by the Director): no lawyer in either province, ever. Small businesses only;
  "we cannot guarantee compliance" stated clearly in the terms, before every purchase, on every template and in the
  footer. This drops the partner lawyer idea (section 15), any "lawyer-reviewed" claim, and checking contract
  content for legal issues (it would be an opinion on a customer's own document). Kept: government models where
  they exist, an official source for every statement, the legal checker as the only legal check, AI answers only
  quoting sources, E&O insurance at first revenue. CLAUDE.md and docs/legal-review.md updated.
- Owner: the obligations (harassment, Law 25 and others) come from the law itself, so why would anyone complain?
  Director agrees for the content. Remaining complaint sources are about our software, not the law: a data breach
  (we hold employee data; a Law 25 incident of our own), lost or wrong proof, an error or outdated item in our
  list. Covered by the security review before launch, the activity log chain and backups, the legal checker and
  law watch; insurance for the rest. No plan change.
- 2026-12-16, owner: Québec content in English must not be the Ontario one; make it a priority; use government
  policies and templates wherever possible to reduce legal risk (no lawyer, ever). Check done the same day: the
  live Québec English pages (home, 26 guides, sitemap) show only Québec content; the one Ontario mention is a
  comparison sentence in the notice of termination guide. The Québec templates in the database are Québec texts
  (CNESST, Act respecting labour standards, Law 25), but written by us. DIRECTOR DECISION: first item when work
  resumes, "government models first": the legal checker lists, for every template in both provinces, the official
  model (CNESST, CAI, Ontario ministry) and its English and French versions, with copyright terms; a developer
  then bases each template on that model, says "based on the official model by ..., with its link", keeps our
  own text only where no model exists (marked "our text"), and in Québec states that the French version is the
  official one. A browser path test checks that no Ontario law name appears on Québec pages in either language.
