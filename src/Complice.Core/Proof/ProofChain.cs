using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Complice.Core.Proof;

/// <summary>One entry of a business's journal (tenant.ActivityLog), as stored.</summary>
public sealed class ActivityEntry
{
    public long ActivityId { get; init; }
    public int TenantId { get; init; }
    public DateTime OccurredUtc { get; init; }
    public string ActorKind { get; init; } = "";
    public int? ActorUserId { get; init; }
    public int? ActorEmployeeId { get; init; }
    public string Action { get; init; } = "";
    public string? SubjectKind { get; init; }
    public int? SubjectId { get; init; }
    public int? EmployeeId { get; init; }
    public string? Detail { get; init; }
    public int? RecordId { get; init; }
    public bool? EmployerSignedIn { get; init; }
    public int Seq { get; init; }
    public byte[]? RecordHash { get; init; }
    public byte[] PayloadHash { get; init; } = [];
    public byte[] PrevHash { get; init; } = [];
    public byte[] EntryHash { get; init; } = [];
    /// <summary>The Seq of the <c>details.erased</c> entry that blanked this entry's Detail (Law 25); null when never erased.</summary>
    public int? ErasedBySeq { get; init; }
}

/// <summary>The end of a business's chain (ops.ProofChainHead).</summary>
public sealed class ChainHead
{
    public int TenantId { get; init; }
    public int LastSeq { get; init; }
    public byte[] LastHash { get; init; } = [];
}

/// <summary>An electronic signature (tenant.Acknowledgment).</summary>
public sealed class AcknowledgmentRow
{
    public int AcknowledgmentId { get; init; }
    public int TenantId { get; init; }
    public int EmployeeId { get; init; }
    public int AdoptedPolicyId { get; init; }
    public DateTime SignedUtc { get; init; }
    public string TypedName { get; init; } = "";
    public string Culture { get; init; } = "";
    public byte[] DocumentHash { get; init; } = [];
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public string? QuizJson { get; init; }
    public int? SigningTokenId { get; init; }
    /// <summary>NH-05: "typed" or "kept"; null before 2026-12-15. In the canonical form only when set.</summary>
    public string? NameEntry { get; init; }
}

/// <summary>A signature on paper (tenant.PaperSignature).</summary>
public sealed class PaperSignatureRow
{
    public int PaperSignatureId { get; init; }
    public int TenantId { get; init; }
    public int EmployeeId { get; init; }
    public int AdoptedPolicyId { get; init; }
    public DateTime SignedOn { get; init; }
    public string Culture { get; init; } = "";
    public string? FileKey { get; init; }
    public string? FileName { get; init; }
    public string? ContentType { get; init; }
    public byte[]? FileHash { get; init; }
    public DateTime RecordedUtc { get; init; }
    public int RecordedByUserId { get; init; }
    public Guid? SheetId { get; init; }
    public DateTime? RemovedUtc { get; init; }
    public int? RemovedByUserId { get; init; }
}

/// <summary>An adopted policy (tenant.AdoptedPolicy).</summary>
public sealed class AdoptedPolicyRow
{
    public int AdoptedPolicyId { get; init; }
    public int TenantId { get; init; }
    public int? TemplateVersionId { get; init; }
    public string ValuesJson { get; init; } = "";
    public DateTime AdoptedOn { get; init; }
    public DateTime AdoptedUtc { get; init; }
    public int AdoptedByUserId { get; init; }
    public byte[]? ContentHashEn { get; init; }
    public byte[]? ContentHashFr { get; init; }
    public int? OwnPolicyId { get; init; }
    public string? TitleEn { get; init; }
    public string? TitleFr { get; init; }
    public string? BodyEn { get; init; }
    public string? BodyFr { get; init; }
    public DateTime? FormOpenedUtc { get; init; }
    public string? AdoptedVia { get; init; }
}

/// <summary>A contract as uploaded (tenant.Contract, roadmap #102); its archive date is not part of the proof.</summary>
public sealed class ContractRow
{
    public int ContractId { get; init; }
    public int TenantId { get; init; }
    public string Title { get; init; } = "";
    public string? Description { get; init; }
    public string FileKey { get; init; } = "";
    public string FileName { get; init; } = "";
    public int FileSize { get; init; }
    public int PageCount { get; init; }
    public byte[] FileHash { get; init; } = [];
    public DateTime CreatedUtc { get; init; }
    public int CreatedByUserId { get; init; }
}

/// <summary>One page of a contract initialled by one party (tenant.ContractInitial, roadmap #102).</summary>
public sealed class ContractInitialRow
{
    public int ContractInitialId { get; init; }
    public int TenantId { get; init; }
    public int ContractSignerId { get; init; }
    public string Party { get; init; } = "";
    public int? EmployeeId { get; init; }
    public int? UserId { get; init; }
    public int PageNumber { get; init; }
    public DateTime InitialledUtc { get; init; }
    public string Method { get; init; } = "";
    public string? InitialsText { get; init; }
    public string? MarkFileKey { get; init; }
    public byte[] MarkHash { get; init; } = [];
    public int? ContractTokenId { get; init; }
}

/// <summary>One party's signature of a copy of a contract (tenant.ContractSignature, roadmap #102).</summary>
public sealed class ContractSignatureRow
{
    public int ContractSignatureId { get; init; }
    public int TenantId { get; init; }
    public int ContractSignerId { get; init; }
    public string Party { get; init; } = "";
    public int? EmployeeId { get; init; }
    public int? UserId { get; init; }
    public DateTime SignedUtc { get; init; }
    public string TypedName { get; init; } = "";
    public string NameEntry { get; init; } = "";
    public string Culture { get; init; } = "";
    public byte[] DocumentHash { get; init; } = [];
    public string Method { get; init; } = "";
    public string? MarkFileKey { get; init; }
    public byte[]? MarkHash { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public int? ContractTokenId { get; init; }
}

/// <summary>The proof rows the journal entries record. Contract rows (roadmap #102) default to none.</summary>
public sealed record ProofRows(
    IReadOnlyList<AcknowledgmentRow> Acknowledgments,
    IReadOnlyList<PaperSignatureRow> PaperSignatures,
    IReadOnlyList<AdoptedPolicyRow> AdoptedPolicies,
    IReadOnlyList<ContractRow>? Contracts = null,
    IReadOnlyList<ContractInitialRow>? ContractInitials = null,
    IReadOnlyList<ContractSignatureRow>? ContractSignatures = null);

/// <summary>What a check of the journal found.</summary>
/// <param name="Problem">Null when intact; otherwise <see cref="ProofChain.Problems"/>: where the chain first breaks.</param>
/// <param name="Erased">Entries whose details were erased (each one by a <c>details.erased</c> entry that checks out).</param>
public sealed record ProofCheck(bool Intact, int Entries, int? BrokenAtSeq, string? Problem, int Erased = 0);

/// <summary>
/// The journal's hash chain (roadmap #93, docs/design/proof-that-holds-up.md), written so an expert can read it.
/// <para>
/// Canonical form <b>v1</b> (the same in tenant.fn_ProofField, tenant.fn_ProofRecord and tenant.Activity_Record): the
/// fields of a row in a fixed order, each written as <c>{length}:{value}</c> (length in UTF-16 code units), NULL as
/// <c>-</c>, joined by <c>|</c>. The first field is the version <c>v1</c>, the second the kind of row. Integers in
/// decimal; dates <c>yyyy-MM-dd</c>; times <c>yyyy-MM-ddTHH:mm:ssZ</c>; binary as lowercase hex; GUIDs lowercase; bits
/// <c>0</c>/<c>1</c>. The text is hashed with SHA-256 as UTF-16LE bytes (SQL Server's NVARCHAR).
/// </para>
/// <para>
/// Each entry: PayloadHash = SHA-256 of its canonical form; EntryHash = SHA-256(PrevHash + Seq as 4 bytes big-endian +
/// PayloadHash); PrevHash = the EntryHash of entry Seq - 1, 32 zero bytes for Seq 1. RecordHash = SHA-256 of the
/// canonical form of the proof row the entry records.
/// </para>
/// <para>
/// Fixed example (tests/Complice.Tests/ProofChainTests.cs): the fields <c>v1</c>, <c>x</c>, NULL, <c>a|b</c>,
/// <c>é</c> give <c>2:v1|1:x|-|3:a|b|1:é</c>.
/// </para>
/// </summary>
public static class ProofChain
{
    public const string Version = "v1";

    /// <summary>The PrevHash of the first entry: 32 zero bytes.</summary>
    public static readonly byte[] Genesis = new byte[32];

    /// <summary>The problems <see cref="Verify"/> reports.</summary>
    public static class Problems
    {
        /// <summary>An entry is missing (numbers do not follow 1, 2, 3...), or entries were added out of order.</summary>
        public const string Gap = "gap";
        /// <summary>An entry's content no longer matches its PayloadHash.</summary>
        public const string Payload = "payload";
        /// <summary>An entry does not point to the entry before it.</summary>
        public const string Link = "link";
        /// <summary>An entry's EntryHash is not the hash of its PrevHash, number and PayloadHash.</summary>
        public const string Entry = "entry";
        /// <summary>The proof row an entry records no longer exists.</summary>
        public const string RecordMissing = "record_missing";
        /// <summary>The proof row an entry records changed since.</summary>
        public const string RecordChanged = "record_changed";
        /// <summary>The chain head does not match the last entry: entries at the end were removed, or the head was changed.</summary>
        public const string Head = "head";
        /// <summary>
        /// An entry marked as erased does not match the <c>details.erased</c> entry it names (missing, not after it, or
        /// its fingerprint of what is left of the erased entries no longer matches), or an erasure entry erased nothing.
        /// </summary>
        public const string Erasure = "erasure";
    }

    public static string Field(string? value) =>
        value is null ? "-" : value.Length.ToString(CultureInfo.InvariantCulture) + ":" + value;

    public static string Canonical(params string?[] values) => string.Join("|", values.Select(Field));

    public static byte[] Hash(string canonical) => SHA256.HashData(Encoding.Unicode.GetBytes(canonical));

    public static byte[] EntryHash(byte[] prevHash, int seq, byte[] payloadHash)
    {
        var bytes = new byte[32 + 4 + 32];
        prevHash.CopyTo(bytes, 0);
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(32, 4), seq);
        payloadHash.CopyTo(bytes, 36);
        return SHA256.HashData(bytes);
    }

    private static string? Int(int? value) => value?.ToString(CultureInfo.InvariantCulture);
    private static string? Time(DateTime? value) => value?.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    private static string? Day(DateTime? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string? Hex(byte[]? value) => value is null ? null : Convert.ToHexStringLower(value);
    private static string? Bit(bool? value) => value is null ? null : value.Value ? "1" : "0";

    public static string EntryCanonical(ActivityEntry e) => Canonical(
        Version, "activity", Int(e.TenantId), Time(e.OccurredUtc), e.ActorKind, Int(e.ActorUserId), Int(e.ActorEmployeeId),
        e.Action, e.SubjectKind, Int(e.SubjectId), Int(e.EmployeeId), e.Detail, Int(e.RecordId), Bit(e.EmployerSignedIn),
        Hex(e.RecordHash));

    /// <summary>NameEntry (NH-05) is a last field only when set, so the signatures made before keep their form.</summary>
    public static string AcknowledgmentCanonical(AcknowledgmentRow a)
    {
        string?[] fields = [Version, "acknowledgment", Int(a.AcknowledgmentId), Int(a.TenantId), Int(a.EmployeeId), Int(a.AdoptedPolicyId),
            Time(a.SignedUtc), a.TypedName, a.Culture, Hex(a.DocumentHash), a.IpAddress, a.UserAgent, a.QuizJson, Int(a.SigningTokenId)];
        return Canonical(a.NameEntry is null ? fields : [.. fields, a.NameEntry]);
    }

    /// <summary>A paper signature as recorded (its removal is a separate form).</summary>
    public static string PaperCanonical(PaperSignatureRow p) => Canonical(
        Version, "paper", Int(p.PaperSignatureId), Int(p.TenantId), Int(p.EmployeeId), Int(p.AdoptedPolicyId), Day(p.SignedOn),
        p.Culture, p.FileKey, p.FileName, p.ContentType, Hex(p.FileHash), Time(p.RecordedUtc), Int(p.RecordedByUserId),
        p.SheetId?.ToString("D"));

    public static string PaperRemovalCanonical(PaperSignatureRow p) => Canonical(
        Version, "paper_removal", Int(p.PaperSignatureId), Time(p.RemovedUtc), Int(p.RemovedByUserId));

    public static string AdoptedPolicyCanonical(AdoptedPolicyRow a) => Canonical(
        Version, "adopted_policy", Int(a.AdoptedPolicyId), Int(a.TenantId), Int(a.TemplateVersionId), a.ValuesJson, Day(a.AdoptedOn),
        Time(a.AdoptedUtc), Int(a.AdoptedByUserId), Hex(a.ContentHashEn), Hex(a.ContentHashFr), Int(a.OwnPolicyId),
        a.TitleEn, a.TitleFr, a.BodyEn, a.BodyFr, Time(a.FormOpenedUtc), a.AdoptedVia);

    public static string ContractCanonical(ContractRow c) => Canonical(
        Version, "contract", Int(c.ContractId), Int(c.TenantId), c.Title, c.Description, c.FileKey, c.FileName, Int(c.FileSize),
        Int(c.PageCount), Hex(c.FileHash), Time(c.CreatedUtc), Int(c.CreatedByUserId));

    public static string ContractInitialCanonical(ContractInitialRow i) => Canonical(
        Version, "contract_initial", Int(i.ContractInitialId), Int(i.TenantId), Int(i.ContractSignerId), i.Party, Int(i.EmployeeId),
        Int(i.UserId), Int(i.PageNumber), Time(i.InitialledUtc), i.Method, i.InitialsText, i.MarkFileKey, Hex(i.MarkHash),
        Int(i.ContractTokenId));

    public static string ContractSignatureCanonical(ContractSignatureRow g) => Canonical(
        Version, "contract_signature", Int(g.ContractSignatureId), Int(g.TenantId), Int(g.ContractSignerId), g.Party, Int(g.EmployeeId),
        Int(g.UserId), Time(g.SignedUtc), g.TypedName, g.NameEntry, g.Culture, Hex(g.DocumentHash), g.Method, g.MarkFileKey,
        Hex(g.MarkHash), g.IpAddress, g.UserAgent, Int(g.ContractTokenId));

    /// <summary>The canonical form of the proof row an entry records, or null when it no longer exists.</summary>
    private static string? RecordCanonical(ActivityEntry e, ProofRows rows) => e.Action switch
    {
        "policy.signed" => rows.Acknowledgments.FirstOrDefault(a => a.AcknowledgmentId == e.RecordId) is { } a
            ? AcknowledgmentCanonical(a) : null,
        "paper.recorded" => rows.PaperSignatures.FirstOrDefault(p => p.PaperSignatureId == e.RecordId) is { } p
            ? PaperCanonical(p) : null,
        "paper.removed" => rows.PaperSignatures.FirstOrDefault(p => p.PaperSignatureId == e.RecordId && p.RemovedUtc is not null) is { } p
            ? PaperRemovalCanonical(p) : null,
        "policy.adopted" or "policy.updated" => rows.AdoptedPolicies.FirstOrDefault(a => a.AdoptedPolicyId == e.RecordId) is { } a
            ? AdoptedPolicyCanonical(a) : null,
        "contract.uploaded" => rows.Contracts?.FirstOrDefault(c => c.ContractId == e.RecordId) is { } c
            ? ContractCanonical(c) : null,
        "contract.initialled" => rows.ContractInitials?.FirstOrDefault(i => i.ContractInitialId == e.RecordId) is { } i
            ? ContractInitialCanonical(i) : null,
        "contract.signed" or "contract.countersigned" => rows.ContractSignatures?.FirstOrDefault(g => g.ContractSignatureId == e.RecordId) is { } g
            ? ContractSignatureCanonical(g) : null,
        _ => null,
    };

    /// <summary>The action of the entry that records an erasure of other entries' details (Law 25).</summary>
    public const string ErasedAction = "details.erased";

    /// <summary>
    /// What is left of an entry once its Detail is erased (docs/design/journal-erasure-2026-12-21.md): every field of
    /// <see cref="EntryCanonical"/> but Detail, with Seq first and the original PayloadHash last, so it stays tied to the
    /// entry as it was written. The same form in tenant.ActivityLog_EraseDetails.
    /// </summary>
    public static string ErasedCanonical(ActivityEntry e) => Canonical(
        Version, "activity_erased", Int(e.Seq), Int(e.TenantId), Time(e.OccurredUtc), e.ActorKind, Int(e.ActorUserId),
        Int(e.ActorEmployeeId), e.Action, e.SubjectKind, Int(e.SubjectId), Int(e.EmployeeId), Int(e.RecordId),
        Bit(e.EmployerSignedIn), Hex(e.RecordHash), Hex(e.PayloadHash));

    /// <summary>
    /// The form whose SHA-256 is the RecordHash of a <c>details.erased</c> entry: <c>v1|erasure</c>, then the SHA-256
    /// (lowercase hex) of each erased entry's <see cref="ErasedCanonical"/>, in Seq order.
    /// </summary>
    public static string ErasureCanonical(IEnumerable<ActivityEntry> erased) =>
        Canonical([Version, "erasure", .. erased.OrderBy(e => e.Seq).Select(e => Hex(Hash(ErasedCanonical(e))))]);

    /// <summary>
    /// Recomputes every hash of the journal, in number order, and reports the first break: a missing or extra entry, an
    /// entry whose content, link or hash does not match, a proof row changed or missing since its entry, an erasure that
    /// does not check out, or a head that is not the last entry. An entry whose details were erased cannot have its
    /// payload recomputed: instead, the <c>details.erased</c> entry it names, written after it and chained like any
    /// other, must fingerprint exactly what is left of it (and of every entry erased with it).
    /// </summary>
    public static ProofCheck Verify(IEnumerable<ActivityEntry> entries, ChainHead? head, ProofRows rows)
    {
        var ordered = entries.OrderBy(e => e.Seq).ToList();
        var erasedBy = ordered.Where(e => e.ErasedBySeq is not null).ToLookup(e => e.ErasedBySeq!.Value);
        var erasureOk = new Dictionary<int, bool>();
        bool ErasureChecksOut(int seq) => erasureOk.TryGetValue(seq, out var ok) ? ok : erasureOk[seq] =
            ordered.FirstOrDefault(x => x.Seq == seq) is { Action: ErasedAction, RecordHash: { } recorded }
            && erasedBy[seq].Any()
            && erasedBy[seq].All(x => x.Seq < seq && x.Detail is null)
            && Hash(ErasureCanonical(erasedBy[seq])).AsSpan().SequenceEqual(recorded);

        var prev = Genesis;
        var expectedSeq = 1;
        foreach (var e in ordered)
        {
            ProofCheck Broken(string problem) => new(false, ordered.Count, e.Seq, problem);

            if (e.Seq != expectedSeq) return new(false, ordered.Count, expectedSeq, Problems.Gap);
            if (e.ErasedBySeq is { } by)
            {
                if (!ErasureChecksOut(by)) return Broken(Problems.Erasure);
            }
            else if (!Hash(EntryCanonical(e)).AsSpan().SequenceEqual(e.PayloadHash)) return Broken(Problems.Payload);
            if (e.Action == ErasedAction && !ErasureChecksOut(e.Seq)) return Broken(Problems.Erasure);
            if (!e.PrevHash.AsSpan().SequenceEqual(prev)) return Broken(Problems.Link);
            if (!EntryHash(e.PrevHash, e.Seq, e.PayloadHash).AsSpan().SequenceEqual(e.EntryHash)) return Broken(Problems.Entry);
            if (e.RecordId is not null)
            {
                if (RecordCanonical(e, rows) is not { } record) return Broken(Problems.RecordMissing);
                if (e.RecordHash is null || !Hash(record).AsSpan().SequenceEqual(e.RecordHash)) return Broken(Problems.RecordChanged);
            }
            prev = e.EntryHash;
            expectedSeq++;
        }

        var lastSeq = expectedSeq - 1;
        if (head is null ? lastSeq != 0 : head.LastSeq != lastSeq || !head.LastHash.AsSpan().SequenceEqual(prev))
            return new(false, ordered.Count, lastSeq + 1, Problems.Head);
        return new(true, ordered.Count, null, null, ordered.Count(e => e.ErasedBySeq is not null));
    }
}
