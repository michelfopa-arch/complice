using System.Data;
using System.Text.Json;
using Complice.Core.Auth;
using Complice.Core.Data;
using Complice.Core.Policies;
using Dapper;

namespace Complice.Core.Proof;

/// <summary>Who reads the proof: the owner's signature certificate (everything recorded) or the employee's receipt
/// (their own address in full, no IP address or browser).</summary>
public enum ProofMode { Certificate, Receipt }

/// <summary>One signature as recorded (tenant.SignatureProof_Get): an electronic signature (AcknowledgmentId) or a
/// paper record (PaperSignatureId), with the adoption it signed.</summary>
public sealed record SignatureRecord
{
    public int? AcknowledgmentId { get; init; }
    public int? PaperSignatureId { get; init; }
    public int EmployeeId { get; init; }
    /// <summary>The name on file today.</summary>
    public string EmployeeName { get; init; } = "";
    public string? EmployeeEmail { get; init; }
    public string LegalName { get; init; } = "";
    public string JurisdictionCode { get; init; } = "";
    public int AdoptedPolicyId { get; init; }
    /// <summary>The template code, or "own-{OwnPolicyId}" for a policy the business wrote itself.</summary>
    public string TemplateCode { get; init; } = "";
    public int? TemplateVersionId { get; init; }
    public string? VersionLabel { get; init; }
    public string ValuesJson { get; init; } = "{}";
    public DateTime AdoptedOn { get; init; }
    public int? OwnPolicyId { get; init; }
    public string TitleEn { get; init; } = "";
    public string TitleFr { get; init; } = "";
    public string? BodyEn { get; init; }
    public string? BodyFr { get; init; }
    /// <summary>Roadmap #109: the PDF of an own policy that is a file; its signatures record PolicyFileHash as DocumentHash.</summary>
    public string? PolicyFileKey { get; init; }
    public string? PolicyFileName { get; init; }
    public int? PolicyPageCount { get; init; }
    public byte[]? PolicyFileHash { get; init; }
    /// <summary>When it was signed (UTC); for a paper record, the date written on the sheet.</summary>
    public DateTime SignedUtc { get; init; }
    /// <summary>The language of the text read.</summary>
    public string Culture { get; init; } = "en";
    public string? TypedName { get; init; }
    /// <summary>NH-05: "typed" (typed in an empty box), "kept" (typed on an earlier policy of the same link and kept); null
    /// for an electronic signature made before 2026-12-15, while the box was prefilled (the certificate says "confirmed").</summary>
    public string? NameEntry { get; init; }
    /// <summary>SHA-256 of the exact text shown, kept with the electronic signature. Null on paper.</summary>
    public byte[]? DocumentHash { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    /// <summary>[{"question":…,"answer":…}] in the language read; null when the policy had no quiz.</summary>
    public string? QuizJson { get; init; }
    public int? SigningTokenId { get; init; }
    public string? LinkChannel { get; init; }
    public bool? LinkIsShown { get; init; }
    public string? LinkSentTo { get; init; }
    public DateTime? LinkCreatedUtc { get; init; }
    public string? LinkCreatedBy { get; init; }
    public DateTime? PaperRecordedUtc { get; init; }
    public string? PaperRecordedBy { get; init; }
    public string? PaperFileKey { get; init; }
    public string? PaperFileName { get; init; }
    /// <summary>SHA-256 of the scan computed when it was uploaded (PaperSignature.FileHash); null before the journal.</summary>
    public byte[]? PaperFileHash { get; init; }
    /// <summary>The journal entry that recorded the signature (policy.signed or paper.recorded); null before the journal.</summary>
    public int? JournalSeq { get; init; }
    public byte[]? JournalEntryHash { get; init; }
    /// <summary>policy.signed: the signing browser was also signed in to Complice as a user of this business (true), or
    /// not (false); null when not recorded. Says nothing about whose device it was.</summary>
    public bool? EmployerSignedIn { get; init; }

    public bool IsOnPaper => PaperSignatureId is not null;
    public bool IsOwnPolicy => OwnPolicyId is not null;
    /// <summary>The PDF signed, when the policy is a file (roadmap #109).</summary>
    public Policies.PolicyPdf? Pdf => Policies.PolicyPdf.Of(PolicyFileKey, PolicyFileName, PolicyPageCount, PolicyFileHash);
    public string Title(string culture) => culture == "fr" ? TitleFr : TitleEn;

    public Dictionary<string, string?> Values => JsonSerializer.Deserialize<Dictionary<string, string?>>(ValuesJson) ?? [];

    /// <summary>The questions and the answers given, in the language read.</summary>
    public IReadOnlyList<(string Question, string Answer)> Quiz =>
        QuizJson is null ? [] : (JsonSerializer.Deserialize<List<QuizLine>>(QuizJson) ?? []).Select(q => (q.question ?? "", q.answer ?? "")).ToList();

    // Matches the JSON names written by tenant.Acknowledgment_Sign.
    private sealed record QuizLine(string? question, string? answer);
}

/// <summary>A journal entry recording the signature (slice 4, activity log with its hash chain): its number and fingerprint.</summary>
public sealed record JournalEntry(int Seq, byte[] EntryHash);

/// <summary>
/// A signature with the exact text rebuilt from its adoption (<see cref="ProofText"/>). For an electronic signature,
/// <see cref="TextMatches"/> says whether that text hashes to the fingerprint recorded; when it does not, the text is
/// never printed or offered as the text signed. A paper record has no fingerprint of its own: the text is the
/// adoption's text in the language recorded, whose fingerprint the sign-off sheet printed.
/// </summary>
public sealed record ProofSignature(SignatureRecord Record, string Text)
{
    public byte[] TextHash { get; } = ProofText.Hash(Text);

    /// <summary>The fingerprint to print: the one recorded with the signature, else (paper) the text's.</summary>
    public byte[] Fingerprint => Record.DocumentHash ?? TextHash;

    /// <remarks>Roadmap #109: for a PDF policy the fingerprint recorded is the file's SHA-256: it matches when it is the
    /// adoption's file fingerprint (the file itself is checked against it when it is read).</remarks>
    public bool TextMatches => Record.IsOnPaper || (Record.Pdf is { } pdf
        ? Record.DocumentHash is { Length: 32 } signed && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(signed, pdf.FileHash)
        : ProofText.Matches(Text, Record.DocumentHash));

    /// <summary>An electronic signature of a PDF policy (roadmap #109): what was signed is the file, not a text.</summary>
    public bool SignedPdf => !Record.IsOnPaper && Record.Pdf is not null;

    /// <summary>SHA-256 (hex) of the scanned sheet as stored today, read only when no hash was kept at upload (set by the web app).</summary>
    public string? ScanSha256Today { get; init; }

    /// <summary>The journal entry that recorded this signature (tenant.ActivityLog); null for signatures made before the journal.</summary>
    public JournalEntry? Journal => Record is { JournalSeq: { } seq, JournalEntryHash: { } hash } ? new JournalEntry(seq, hash) : null;
}

/// <summary>Reads the proof of signatures for the certificate and the receipt (roadmap #93). Read only.</summary>
public sealed class SignatureProofData(SqlConnectionFactory connections, PolicyData policies)
{
    /// <summary>One electronic signature (<paramref name="acknowledgmentId"/>) or paper record
    /// (<paramref name="paperSignatureId"/>) of this business; null when it is not one of its own.</summary>
    public async Task<ProofSignature?> GetAsync(int tenantId, int? acknowledgmentId, int? paperSignatureId, CancellationToken cancellationToken = default)
    {
        if (acknowledgmentId is null && paperSignatureId is null) return null;
        var rows = await ReadAsync(tenantId, new { TenantId = tenantId, AcknowledgmentId = acknowledgmentId, PaperSignatureId = paperSignatureId }, cancellationToken);
        return rows.Count == 0 ? null : await BuildAsync(rows[0], cancellationToken);
    }

    /// <summary>
    /// Every signature made through a signing link, for the employee's receipt on the signing page. Null when the
    /// token is unknown or the link is past its date: the receipt can be downloaded only while the link is valid,
    /// and only with the link's own signatures.
    /// </summary>
    public async Task<IReadOnlyList<ProofSignature>?> ForLinkAsync(string token, CancellationToken cancellationToken = default)
    {
        LinkRow? link;
        await using (var connection = await connections.OpenAsync(cancellationToken))
        {
            link = await connection.QuerySingleOrDefaultAsync<LinkRow>(new CommandDefinition(
                "auth.SigningToken_Find", new { TokenHash = LoginCodes.HashLinkToken(token) },
                commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        }
        if (link is null || DateTime.SpecifyKind(link.ExpiresUtc, DateTimeKind.Utc) <= DateTime.UtcNow) return null;

        var rows = await ReadAsync(link.TenantId, new { link.TenantId, link.SigningTokenId }, cancellationToken);
        var signatures = new List<ProofSignature>();
        foreach (var row in rows.Where(r => r.EmployeeId == link.EmployeeId))
            signatures.Add(await BuildAsync(row, cancellationToken));
        return signatures;
    }

    private async Task<List<SignatureRecord>> ReadAsync(int tenantId, object parameters, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenForTenantAsync(tenantId, cancellationToken);
        return (await connection.QueryAsync<SignatureRecord>(new CommandDefinition("tenant.SignatureProof_Get", parameters,
            commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken))).AsList();
    }

    /// <summary>Rebuilds the text exactly as the signing page did: the adoption's version (or own text), its answers,
    /// the business's name, the adoption date, in the language read.</summary>
    private async Task<ProofSignature> BuildAsync(SignatureRecord record, CancellationToken cancellationToken)
    {
        var version = record.OwnPolicyId is { } ownPolicyId
            ? OwnPolicies.AsVersion(ownPolicyId, null, record.TitleEn, record.TitleFr, record.BodyEn, record.BodyFr, record.AdoptedOn, record.Pdf)
            : await policies.GetVersionAsync(record.JurisdictionCode, record.TemplateCode, record.TemplateVersionId, cancellationToken);
        var text = version is null ? "" : ProofText.Build(version, record.Values, record.LegalName, record.AdoptedOn, record.Culture);
        return new ProofSignature(record, text);
    }

    private sealed record LinkRow(int SigningTokenId, int TenantId, int EmployeeId, int? AdoptedPolicyId, DateTime? UsedUtc, DateTime ExpiresUtc, string? Channel, string Status);
}
