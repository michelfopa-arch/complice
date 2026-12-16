# Own policies as PDFs, many at once (roadmap #109, step 1)

Status: decided, built in quality round 4. Author: Winston (architect), 2026-12-16. Grounded in the repo as of
2026-12-16 (#40 own policies, #102 contracts, #108 review reminder).

Goal: the owner drops up to 20 PDFs of policies the business already has; each becomes a draft named after its file;
one review screen adopts them all; employees sign each PDF the way they sign any policy. No AI, no text extraction
shown or judged, no conversion: **the PDF is the policy**. Email import (step 2) stays after the pilots.

## Reused from the contract pipeline (#102)

| Piece | Where | Reuse |
|---|---|---|
| Upload checks | `ContractPdf.Inspect` | as is: PDF by its first bytes, 10 MB, 50 pages, encrypted refused, readable by PdfPig and qpdf, Word named as such. Same messages (`ContractUpload_*`). |
| Storage | `IFileStore`, `ProofFile.NewKey` | key `tenants/{business}/own-policies/{random}.pdf`, saved byte-identical. |
| Fingerprint | SHA-256 of the file bytes | kept with the draft and the adoption; every read checks it (a changed file is never shown or signed). |
| Viewer | PDF.js under `/lib/pdfjs` | `js/pdf-view.js` draws every page; a plain "Open the PDF" link works without script. |

## Data model

- **`tenant.OwnPolicyDraft`** (new): `TenantId`, `Title` (file name without `.pdf`), `Language` (`en`, `fr`, `both`),
  `FileKey`, `FileName`, `FileSize`, `PageCount`, `FileHash`, `CreatedUtc`, `CreatedByUserId`. A waiting room only:
  drafts are edited and deleted (their file too); nothing in them is a record. At most 20 waiting per business. RLS
  filter and block predicates; indexes on `(TenantId, OwnPolicyDraftId)` and `CreatedByUserId`.
- **`tenant.AdoptedPolicy`** gets `FileKey`, `FileName`, `FileSize`, `PageCount`, `FileHash` (all set or all NULL). A PDF
  own policy has its title in the languages of the document (`TitleEn`, `TitleFr`, or both), **no body**, and the
  file. `CK_AdoptedPolicy_Kind` accepts "own policy with a title and either a body or a file". Insert-only as before:
  "Adopt all" inserts one `OwnPolicy` and one `AdoptedPolicy` per draft; a new version is a new row.
  `ContentHashEn` and `ContentHashFr` are the file's fingerprint, so re-adopting the same file (a new date, a new
  title) keeps signatures, and a new file asks everyone again.
- **`tenant.OwnPolicy`** gets `ReviewMonths` (12 default, 24, or 0 for no reminder, #108). A setting, updated in place
  like `ObligationCode`; the next review is the latest adoption's date plus those months, so saving a new version
  resets it.
- Québec: a document given to staff is in French, so a draft in English only cannot be adopted there (same rule as
  typed own policies: `TitleFr` required in `OwnPolicy_Save` and `OwnPolicyDraft_AdoptAll`).

## Signing

Same per-person link, checklist and order (`SigningBundle_Get` returns the file columns). For a PDF policy the page
shows the PDF with PDF.js (all pages, phone width) and a link to open it; the confirmation box, typed name and quiz
rules are those of own policies (no quiz). `Acknowledgment.DocumentHash` is **the SHA-256 of the PDF bytes** (not of
a text): the posted `ShownHash` must equal it, as for text. The file is served only through the signing link
(`?handler=PolicyFile`) or the owner's session, after its fingerprint is checked.

## Proof, binder, export, purge

- Certificate and receipt: the fingerprint line says "of the PDF file signed"; the annex names the file and its page
  count instead of printing text; "check it" tells how to hash the PDF. The text download of a PDF signature returns
  the PDF itself (its SHA-256 is the fingerprint). The proof journal is unchanged: the signature's entry already
  covers `DocumentHash`.
- Text consumers (binder, export text, sign-off sheet, reading minutes) get a short two-line text naming the file,
  its pages and its fingerprint, never the word "Complice". The binder lists each PDF policy with its signatures; the
  PDF itself is on the policy page and in the export.
- Export: `AdoptedPolicy.FileKey` ends in `FileKey`, so each PDF is copied under `files/` automatically, with a
  `FileHashHex` column. Drafts are not exported (not adopted).
- Purge: `Tenant_Purge` deletes `OwnPolicyDraft` before `OwnPolicy`; files go with the business folder
  (`ClosedBusinessPurge`). Every purged column is indexed (`DatabaseTests`).

## Limits and refusals

Up to 20 files a post (`RequestSizeLimit` 20 x 10 MB + 1 MB), 20 drafts waiting. Each refused file is named with its
reason; the others are kept. Plans: paid plan or trial, as for own policies.
