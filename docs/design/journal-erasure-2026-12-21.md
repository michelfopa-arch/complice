# #93 Erasing an entry's details without breaking the journal

Status: built 2026-12-21 (this branch). Author: Winston (architect); built by Amelia.
Builds on [proof-that-holds-up.md](proof-that-holds-up.md) (canonical form v1, `ProofChain.Verify`).

## The problem

Each journal entry's `PayloadHash` is SHA-256 of its whole canonical form, `Detail` included, and `EntryHash` chains
that hash. Blanking `Detail` (a person's Law 25 request to delete or anonymize what is about them, or a retention rule)
makes the checker report **payload** at that entry: the same answer as tampering. An inspector must instead see that
an erasure happened, when, why and by whom, with the rest of the journal still checking cleanly.

## What exists today (repo at 51c51c9)

- `tenant.Activity_Record` writes every entry (v1 form inline, `fn_ProofField`); `ProofChain.Verify` recomputes
  payload, link, entry hash and the recorded proof row's hash; `Tenant_Export` exports the journal (`SELECT *` plus hex).
- No erasure of journal data exists. Employees are archived, never deleted (`employee.deleted` is a reserved code).
  `auth.AppUser_Erase` replaces a user's email and name in `auth.AppUser`; the journal holds only the user's id, so the
  chain is unaffected. A closed business is purged whole by `Tenant_Purge` (journal and head together): nothing is left
  to check, and the nightly digests (slice 6) keep only ids and hashes.
- Personal data in the chain therefore sits in **`Detail`** (short codes, but also free labels such as a contractor
  document's label, policy codes and dates about one person) and in the proof rows (typed names, IP, browser).

## Options

1. **v2 form with per-field commitments** (`PayloadHash` over `SHA-256(Detail)` instead of `Detail`). Clean for new
   entries, does nothing for entries already written (their v1 hash cannot be split), and needs a second form in SQL
   and C# forever.
2. **Trust the stored `PayloadHash` of an erased entry.** Simple, but then nothing checks the entry's other fields.
3. **Chosen: a sealed erasure entry.** The erasure verifies each entry as it is, blanks `Detail`, and appends one new
   entry `details.erased` whose `RecordHash` fingerprints what is left of every erased entry, including its original
   `PayloadHash`. Works the same for every entry ever written in v1, rewrites no hash, needs no v2.

## Design

- `tenant.ActivityLog.ErasedBySeq INT NULL`: the `Seq` of the `details.erased` entry that blanked this entry's
  `Detail`. Like the chain columns, it is not part of the entry's own canonical form.
- **Erased form** (v1, kind `activity_erased`), for an entry whose `Detail` was blanked: every field of the entry form
  except `Detail`, with `Seq` first and the original `PayloadHash` last:
  `v1|activity_erased|Seq|TenantId|OccurredUtc|ActorKind|ActorUserId|ActorEmployeeId|Action|SubjectKind|SubjectId|EmployeeId|RecordId|EmployerSignedIn|RecordHash|PayloadHash`.
- **Erasure form** (v1, kind `erasure`): `v1|erasure|` then, in `Seq` order, the SHA-256 (lowercase hex) of each erased
  entry's erased form. Its SHA-256 is the `RecordHash` of the `details.erased` entry.
- `tenant.ActivityLog_EraseDetails @TenantId, @Reason, @EmployeeId | @SubjectKind + @SubjectId, @ActorUserId, @ActorKind`,
  in one transaction:
  1. picks the entries about or by that person (`EmployeeId` or `ActorEmployeeId`), or about that subject, whose
     `Detail` is set and not yet erased; none: returns 0 and writes nothing;
  2. recomputes each one's v1 payload and refuses (50174 `JOURNAL_NOT_INTACT`) if any no longer matches, so an
     erasure can never launder an earlier change;
  3. computes the erasure form from the entries as they will be, blanks `Detail` and sets `ErasedBySeq`;
  4. writes `details.erased` through `Activity_Record` (now accepting a ready `@RecordHash`), subject the person or the
     subject, `Detail` = `{reason} {count}` (`person_request` or `retention`), the actor as usual.
- **Checker** (`ProofChain.Verify`): an entry with `ErasedBySeq` is checked for link, entry hash and its proof row as
  before, but its payload cannot be recomputed; instead the `details.erased` entry it names must exist after it, and
  the erasure form rebuilt from every entry naming it must hash to that entry's `RecordHash`. Otherwise the new problem
  **`erasure`** is reported at the first entry of that erasure (or at the erasure entry when nothing names it). The
  result counts erased entries (`ProofCheck.Erased`), so a check reads "intact, 3 entries' details erased".
- **What tampering still shows:** changing any other field of an erased entry, unmarking it (its blank `Detail` no
  longer matches its payload), marking an untouched entry as erased, or dropping/changing the erasure entry (chain
  link, entry hash and head, as for any entry).
- **What the inspector sees**, in the app's journal and the data export: the erased entries with `Detail` empty and
  `ErasedBySeq`, and the `details.erased` entry with its date, actor, reason and count. Never the erased text.
- **Migration:** none. Entries already written are not touched until an erasure; their v1 hashes stay valid; the
  checker treats unmarked entries exactly as before.

## Not in this change (Director)

- **Who triggers it.** No owner page today; `ProofData.EraseDetailsAsync` is ready for the reserved `employee.deleted`
  feature and for a Law 25 request handled through support (operator, actor kind `operator`). A button belongs with the
  employee deletion feature.
- **Proof rows.** A signature's typed name, IP address and browser stay: they are the proof the employer keeps (the
  employer's own retention duty is on the lawyer list). If the Director later wants IP and browser erasable, the same
  pattern applies to `fn_ProofRecord` rows (erased form plus an erasure entry); not built.
- The nightly sealed digest (slice 6) is unaffected: an erasure only appends an entry.
