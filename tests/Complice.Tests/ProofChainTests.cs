using Complice.Core.Proof;

namespace Complice.Tests;

/// <summary>
/// The canonical form v1 of the journal's hash chain (roadmap #93), pinned by fixed examples. If one of these fails, the
/// form changed: every journal already written would stop verifying. Change the version instead (v2), never v1.
/// The expected hashes were computed by SQL Server (HASHBYTES('SHA2_256', N'...')), so they also pin the database side.
/// </summary>
public class ProofChainTests
{
    [Fact]
    public void Fields_are_length_prefixed_with_null_as_a_dash()
    {
        Assert.Equal("2:v1|1:x|-|3:a|b|1:é", ProofChain.Canonical("v1", "x", null, "a|b", "é"));
        Assert.Equal("0:", ProofChain.Field(""));
        Assert.Equal("9727fcadeb440956d48b8dc033f357ac31918a1a2b45764fe5d5991fb15b16db",
            Convert.ToHexStringLower(ProofChain.Hash("2:v1|1:x|-|3:a|b|1:é")));
    }

    /// <summary>The fixed example of a whole entry (the golden test vector the design asks for).</summary>
    internal static ActivityEntry Example(byte[]? payloadHash = null, byte[]? entryHash = null) => new()
    {
        TenantId = 7,
        OccurredUtc = new DateTime(2026, 12, 15, 14, 3, 9),
        ActorKind = "employee",
        ActorEmployeeId = 42,
        Action = "policy.signed",
        SubjectKind = "adopted_policy",
        SubjectId = 12,
        EmployeeId = 42,
        Detail = "harassment_policy v2026.2 fr shown",
        RecordId = 99,
        EmployerSignedIn = true,
        Seq = 1,
        RecordHash = Enumerable.Repeat((byte)0x11, 32).ToArray(),
        PayloadHash = payloadHash ?? [],
        PrevHash = ProofChain.Genesis,
        EntryHash = entryHash ?? [],
    };

    internal const string ExamplePayloadHash = "7929fbc20cb421793f7af5df2e33658fd6badbceee83a61d4ab5db10efa7d74e";
    internal const string ExampleEntryHash = "05cad7b86d2464d5cda2ee8d4cd29b6f597d354712fbb95acde6543ad1a0bb88";

    [Fact]
    public void The_example_entry_has_its_fixed_form_and_hashes()
    {
        var entry = Example();
        Assert.Equal(
            "2:v1|8:activity|1:7|20:2026-12-15T14:03:09Z|8:employee|-|2:42|13:policy.signed|14:adopted_policy|2:12|2:42|" +
            "34:harassment_policy v2026.2 fr shown|2:99|1:1|64:" + string.Concat(Enumerable.Repeat("11", 32)),
            ProofChain.EntryCanonical(entry));
        var payload = ProofChain.Hash(ProofChain.EntryCanonical(entry));
        Assert.Equal(ExamplePayloadHash, Convert.ToHexStringLower(payload));
        Assert.Equal(ExampleEntryHash, Convert.ToHexStringLower(ProofChain.EntryHash(ProofChain.Genesis, 1, payload)));
    }

    [Fact]
    public void The_verifier_accepts_the_example_and_reports_each_kind_of_break()
    {
        var payload = Convert.FromHexString(ExamplePayloadHash);
        var hash = Convert.FromHexString(ExampleEntryHash);
        var head = new ChainHead { TenantId = 7, LastSeq = 1, LastHash = hash };
        var noRows = new ProofRows([], [], []);
        var record = new AcknowledgmentRow { AcknowledgmentId = 99 };

        // The entry's record is not in the rows: the chain itself is fine, the signature is gone.
        Assert.Equal(new ProofCheck(false, 1, 1, ProofChain.Problems.RecordMissing), ProofChain.Verify([Example(payload, hash)], head, noRows));
        // The record is there but is not the row that was fingerprinted.
        Assert.Equal(ProofChain.Problems.RecordChanged, ProofChain.Verify([Example(payload, hash)], head, new ProofRows([record], [], [])).Problem);

        var other = Example(payload, hash);
        var withoutRecord = new ActivityEntry
        {
            TenantId = 7, OccurredUtc = other.OccurredUtc, ActorKind = "system", Action = "link.reminded", Seq = 1, PrevHash = ProofChain.Genesis,
        };
        var p = ProofChain.Hash(ProofChain.EntryCanonical(withoutRecord));
        var e = ProofChain.EntryHash(ProofChain.Genesis, 1, p);
        var ok = new ActivityEntry
        {
            TenantId = 7, OccurredUtc = other.OccurredUtc, ActorKind = "system", Action = "link.reminded", Seq = 1,
            PrevHash = ProofChain.Genesis, PayloadHash = p, EntryHash = e,
        };
        Assert.True(ProofChain.Verify([ok], new ChainHead { LastSeq = 1, LastHash = e }, noRows).Intact);
        Assert.True(ProofChain.Verify([], new ChainHead { LastSeq = 0, LastHash = ProofChain.Genesis }, noRows).Intact);
        Assert.True(ProofChain.Verify([], null, noRows).Intact);
        Assert.Equal(new ProofCheck(false, 0, 1, ProofChain.Problems.Head),
            ProofChain.Verify([], new ChainHead { LastSeq = 1, LastHash = e }, noRows));   // the only entry was deleted
        Assert.Equal(new ProofCheck(false, 1, 1, ProofChain.Problems.Gap),
            ProofChain.Verify([new ActivityEntry { Seq = 2, PrevHash = e, PayloadHash = p, EntryHash = e }], null, noRows));
    }

    /// <summary>Chains entries as tenant.Activity_Record does: each gets its Seq, payload, link and entry hash.</summary>
    private static (List<ActivityEntry> Entries, ChainHead Head) Chain(params ActivityEntry[] drafts)
    {
        var chained = new List<ActivityEntry>();
        var prev = ProofChain.Genesis;
        foreach (var (d, i) in drafts.Select((d, i) => (d, i)))
        {
            var payload = ProofChain.Hash(ProofChain.EntryCanonical(d));
            var entry = With(d, seq: i + 1, payload: payload, prev: prev, hash: ProofChain.EntryHash(prev, i + 1, payload));
            chained.Add(entry);
            prev = entry.EntryHash;
        }
        return (chained, new ChainHead { TenantId = 7, LastSeq = chained.Count, LastHash = prev });
    }

    private static ActivityEntry With(ActivityEntry e, int? seq = null, byte[]? payload = null, byte[]? prev = null, byte[]? hash = null,
        string? detail = "(keep)", int? erasedBy = null, int? employeeId = -1, byte[]? recordHash = null) => new()
    {
        TenantId = e.TenantId, OccurredUtc = e.OccurredUtc, ActorKind = e.ActorKind, ActorUserId = e.ActorUserId,
        ActorEmployeeId = e.ActorEmployeeId, Action = e.Action, SubjectKind = e.SubjectKind, SubjectId = e.SubjectId,
        EmployeeId = employeeId == -1 ? e.EmployeeId : employeeId, Detail = detail == "(keep)" ? e.Detail : detail, RecordId = e.RecordId,
        EmployerSignedIn = e.EmployerSignedIn, Seq = seq ?? e.Seq, RecordHash = recordHash ?? e.RecordHash,
        PayloadHash = payload ?? e.PayloadHash, PrevHash = prev ?? e.PrevHash, EntryHash = hash ?? e.EntryHash,
        ErasedBySeq = erasedBy ?? e.ErasedBySeq,
    };

    private static ActivityEntry Draft(string action, int? employeeId, string? detail) => new()
    {
        TenantId = 7, OccurredUtc = new DateTime(2026, 12, 21, 9, 0, 0), ActorKind = "owner", ActorUserId = 5, Action = action,
        SubjectKind = "employee", SubjectId = employeeId, EmployeeId = employeeId, Detail = detail,
    };

    /// <summary>
    /// Ana's two entries are erased by entry 4, as tenant.ActivityLog_EraseDetails does: Detail blanked, ErasedBySeq set,
    /// then a details.erased entry fingerprinting what is left of them.
    /// </summary>
    private static (List<ActivityEntry> Entries, ChainHead Head) Erased()
    {
        var (before, _) = Chain(Draft("link.shown", 42, "shown"), Draft("link.shown", 43, "shown"), Draft("link.reminded", 42, "3d"));
        var erased = before.Select(e => e.EmployeeId == 42 ? With(e, detail: null, erasedBy: 4) : e).ToList();
        var erasure = With(Draft(ProofChain.ErasedAction, 42, "person_request 2"),
            recordHash: ProofChain.Hash(ProofChain.ErasureCanonical(erased.Where(e => e.ErasedBySeq == 4))));
        var payload = ProofChain.Hash(ProofChain.EntryCanonical(erasure));
        var prev = before[^1].EntryHash;
        var last = With(erasure, seq: 4, payload: payload, prev: prev, hash: ProofChain.EntryHash(prev, 4, payload));
        return ([.. erased, last], new ChainHead { TenantId = 7, LastSeq = 4, LastHash = last.EntryHash });
    }

    [Fact]
    public void An_erasure_leaves_the_chain_valid_and_is_counted()
    {
        var (entries, head) = Erased();
        Assert.Equal(new ProofCheck(true, 4, null, null, Erased: 2), ProofChain.Verify(entries, head, new ProofRows([], [], [])));
        Assert.All(entries.Where(e => e.ErasedBySeq is not null), e => Assert.Null(e.Detail));
        // The erasure is itself in the journal: when, who, why and how many, never what was erased.
        var erasure = entries[^1];
        Assert.Equal((ProofChain.ErasedAction, "owner", "person_request 2"), (erasure.Action, erasure.ActorKind, erasure.Detail));
        // The erased form of a fixed entry, pinned like the v1 example.
        Assert.Equal("2:v1|15:activity_erased|1:1|1:7|20:2026-12-21T09:00:00Z|5:owner|1:5|-|10:link.shown|8:employee|2:42|2:42|-|-|-|64:"
            + Convert.ToHexStringLower(entries[0].PayloadHash), ProofChain.ErasedCanonical(entries[0]));
    }

    [Fact]
    public void A_real_change_is_still_found_after_an_erasure()
    {
        var rows = new ProofRows([], [], []);
        var (entries, head) = Erased();

        // Another field of an erased entry changed: the erasure no longer matches.
        var moved = entries.Select(e => e.Seq == 1 ? With(e, employeeId: 43) : e);
        Assert.Equal(new ProofCheck(false, 4, 1, ProofChain.Problems.Erasure), ProofChain.Verify(moved, head, rows));

        // An erased entry unmarked: its blank Detail no longer matches its fingerprint.
        var unmarked = entries.Select(e => e.Seq == 3 ? new ActivityEntry
        {
            TenantId = e.TenantId, OccurredUtc = e.OccurredUtc, ActorKind = e.ActorKind, ActorUserId = e.ActorUserId, Action = e.Action,
            SubjectKind = e.SubjectKind, SubjectId = e.SubjectId, EmployeeId = e.EmployeeId, Seq = e.Seq, PayloadHash = e.PayloadHash,
            PrevHash = e.PrevHash, EntryHash = e.EntryHash,
        } : e);
        Assert.Equal(ProofChain.Problems.Erasure, ProofChain.Verify(unmarked, head, rows).Problem);   // entry 4 no longer matches its group
        Assert.Equal(1, ProofChain.Verify(unmarked, head, rows).BrokenAtSeq);

        // An untouched entry changed and marked as erased to hide it.
        var hidden = entries.Select(e => e.Seq == 2 ? With(e, detail: null, erasedBy: 4) : e);
        Assert.Equal(new ProofCheck(false, 4, 1, ProofChain.Problems.Erasure), ProofChain.Verify(hidden, head, rows));

        // Marked as erased by an entry that is not an erasure.
        var pointing = entries.Select(e => e.Seq == 2 ? With(e, detail: null, erasedBy: 3) : e);
        Assert.Equal(new ProofCheck(false, 4, 2, ProofChain.Problems.Erasure), ProofChain.Verify(pointing, head, rows));

        // The erasure entry's reason changed: its own payload.
        var reason = entries.Select(e => e.Seq == 4 ? With(e, detail: "retention 2") : e);
        Assert.Equal(new ProofCheck(false, 4, 4, ProofChain.Problems.Payload), ProofChain.Verify(reason, head, rows));

        // The erasure entry deleted: its erased entries name an entry that is gone.
        Assert.Equal(new ProofCheck(false, 3, 1, ProofChain.Problems.Erasure), ProofChain.Verify(entries.Take(3), head, rows));
    }
}
