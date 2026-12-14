# 10 Upload link and "Ask for it" (next version)

Size: M. Depends on: 06, and the Director's go after the day-90 reading (stop rule). Ships visible with story 11
(merge 10 and 11 together, or 10 dark first).

**Story.** As an owner, I want to press "Ask for it" on a missing item and have Complice email the contractor a
personal link, so that the contractor sends me the document without me chasing it by email and without an account.

## Acceptance criteria

- [ ] `auth.ContractorUploadToken` (pattern of `auth.SigningToken`): `ContractorUploadTokenId` PK, `TokenHash
      BINARY(32)` unique, `TenantId`, `ContractorId`, `ContractId NULL`, `RequestedJson NVARCHAR(1000)` (the
      `DocTypeCode` list the page asks for, `ISJSON` check), `CreatedUtc`, `CreatedByUserId`, `ExpiresUtc` (30 days),
      `ClosedUtc NULL`, `ClosedByUserId NULL`. Outside RLS; added to `OutsidePolicy` in `TenantIsolationTests` with
      "the contractor opens the link without signing in".
- [ ] `tenant.ContractorUploadLink_Create @TenantId, @ActorUserId, @ContractorId, @ContractId, @DocTypeCodes,
      @TokenHash`: checks the contractor is active and has a `ContactEmail`, each code is in the tenant's province and
      matches the scope; closes the previous open token for the same contractor and contract (`ClosedUtc`); inserts;
      50060 on a free plan; errors 50138 UPLOAD_LINK_INVALID (no email, bad code, archived) and 50135. Counts
      `contractor_link.sent`. Only the hash is stored; the raw token is generated in C# with
      `LoginCodes.GenerateLinkToken` and hashed with `HashLinkToken`.
- [ ] `tenant.ContractorUploadLink_Close` (owner closes a link); `tenant.ContractorUploadLink_List @TenantId` (open and
      recently closed links per contractor, filtered on `@TenantId` on the token table itself).
- [ ] Email `Complice.Web/Signing/ContractorRequestEmail.cs` (pattern of `SignatureEmail.cs`/`NewHirePackEmail.cs`):
      sent on the business's behalf from the province's sender, in French for a Québec business and English for an
      Ontario one (switchable per send), subject "<Business> asks for documents", body lists the requested documents
      by name, the link, the expiry, why the business asks, and "you do not need an account". One email per press;
      transactional; no schedule (design decision 8).
- [ ] On `Pages/App/Contractor`, missing items get "Ask for it" (needs a contact email; otherwise a prompt to add one),
      and a contractor-level "Ask for all missing documents". The page lists open links (sent on, expires on, Close).
- [ ] `ReminderDigest` adds the `Requested` kind: a link sent 7 days ago or more with nothing received
      (`ContractorAlert.Status = Requested`), text "You asked <contractor> for <document> on <date>; nothing received".

## RLS, export, purge

- Token table outside RLS (above). Not exported (like `SigningToken`). `Tenant_Purge`: `DELETE
  auth.ContractorUploadToken` after `auth.SigningToken`.

## Pages

Changed `Pages/App/Contractor.cshtml(.cs)`; resx EN/FR.

## Tests

- Database: create closes the previous open link; a token row stores no raw token; 50138 without email; A cannot
  create a link for B's contractor; `List` for A never returns B's tokens.
- Unit: email text EN/FR, gender-neutral French, contains the link and the requested document names only.
- Reminder unit test for `Requested`.
- Browser path: in the Québec contractors step, set a contact email `e2e-check-...@example.com`, press "Ask for it";
  the email arrives (`mailTo`) with a link (opened in story 11's step).

## Legal review note

Add to "Contractors": emailing a contractor on the business's behalf, one message per owner action; whether CASL
treats it as transactional (from memory: a request tied to an existing business relationship); the text of the email.
