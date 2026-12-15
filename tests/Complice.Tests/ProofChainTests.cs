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
}
