-- The canonical form v1 of every proof row of a business, and its SHA-256 (roadmap #93; the same forms as
-- Complice.Core.Proof.ProofChain, which recomputes them to check the journal). Fields joined by '|', each written by
-- tenant.fn_ProofField; hashed as NVARCHAR, so UTF-16LE bytes. The first two fields name the version and the kind.
--   acknowledgment  every column of tenant.Acknowledgment (an electronic signature; never changes); NameEntry last,
--                   only when set.
--   paper           tenant.PaperSignature as recorded: every column except RemovedUtc and RemovedByUserId.
--   paper_removal   a removed paper signature: its id, RemovedUtc, RemovedByUserId.
--   adopted_policy  every column of tenant.AdoptedPolicy (never changes).
-- tenant.Activity_Record stores RecordHash from here when the entry is written.
CREATE FUNCTION [tenant].[fn_ProofRecord] (@TenantId INT)
RETURNS TABLE
AS
RETURN
    SELECT 'acknowledgment' AS [RecordKind], a.[AcknowledgmentId] AS [RecordId], c.[Canonical],
           HASHBYTES('SHA2_256', c.[Canonical]) AS [RecordHash]
    FROM [tenant].[Acknowledgment] a
    CROSS APPLY (SELECT CONCAT_WS(N'|',
        [tenant].[fn_ProofField](N'v1'), [tenant].[fn_ProofField](N'acknowledgment'),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), a.[AcknowledgmentId])),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), a.[TenantId])),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), a.[EmployeeId])),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), a.[AdoptedPolicyId])),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(19), a.[SignedUtc], 126) + N'Z'),
        [tenant].[fn_ProofField](a.[TypedName]),
        [tenant].[fn_ProofField](a.[Culture]),
        [tenant].[fn_ProofField](LOWER(CONVERT(NVARCHAR(64), a.[DocumentHash], 2))),
        [tenant].[fn_ProofField](a.[IpAddress]),
        [tenant].[fn_ProofField](a.[UserAgent]),
        [tenant].[fn_ProofField](a.[QuizJson]),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), a.[SigningTokenId])),
        -- NH-05: added only when set, so the rows signed before keep their canonical form (CONCAT_WS skips NULL).
        CASE WHEN a.[NameEntry] IS NOT NULL THEN [tenant].[fn_ProofField](a.[NameEntry]) END) AS [Canonical]) c
    WHERE a.[TenantId] = @TenantId
    UNION ALL
    SELECT 'paper', p.[PaperSignatureId], c.[Canonical], HASHBYTES('SHA2_256', c.[Canonical])
    FROM [tenant].[PaperSignature] p
    CROSS APPLY (SELECT CONCAT_WS(N'|',
        [tenant].[fn_ProofField](N'v1'), [tenant].[fn_ProofField](N'paper'),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), p.[PaperSignatureId])),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), p.[TenantId])),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), p.[EmployeeId])),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), p.[AdoptedPolicyId])),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(10), p.[SignedOn], 23)),
        [tenant].[fn_ProofField](p.[Culture]),
        [tenant].[fn_ProofField](p.[FileKey]),
        [tenant].[fn_ProofField](p.[FileName]),
        [tenant].[fn_ProofField](p.[ContentType]),
        [tenant].[fn_ProofField](LOWER(CONVERT(NVARCHAR(64), p.[FileHash], 2))),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(19), p.[RecordedUtc], 126) + N'Z'),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), p.[RecordedByUserId])),
        [tenant].[fn_ProofField](LOWER(CONVERT(NVARCHAR(36), p.[SheetId])))) AS [Canonical]) c
    WHERE p.[TenantId] = @TenantId
    UNION ALL
    SELECT 'paper_removal', p.[PaperSignatureId], c.[Canonical], HASHBYTES('SHA2_256', c.[Canonical])
    FROM [tenant].[PaperSignature] p
    CROSS APPLY (SELECT CONCAT_WS(N'|',
        [tenant].[fn_ProofField](N'v1'), [tenant].[fn_ProofField](N'paper_removal'),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), p.[PaperSignatureId])),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(19), p.[RemovedUtc], 126) + N'Z'),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), p.[RemovedByUserId]))) AS [Canonical]) c
    WHERE p.[TenantId] = @TenantId AND p.[RemovedUtc] IS NOT NULL
    UNION ALL
    SELECT 'adopted_policy', ap.[AdoptedPolicyId], c.[Canonical], HASHBYTES('SHA2_256', c.[Canonical])
    FROM [tenant].[AdoptedPolicy] ap
    CROSS APPLY (SELECT CONCAT_WS(N'|',
        [tenant].[fn_ProofField](N'v1'), [tenant].[fn_ProofField](N'adopted_policy'),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), ap.[AdoptedPolicyId])),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), ap.[TenantId])),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), ap.[TemplateVersionId])),
        [tenant].[fn_ProofField](ap.[ValuesJson]),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(10), ap.[AdoptedOn], 23)),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(19), ap.[AdoptedUtc], 126) + N'Z'),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), ap.[AdoptedByUserId])),
        [tenant].[fn_ProofField](LOWER(CONVERT(NVARCHAR(64), ap.[ContentHashEn], 2))),
        [tenant].[fn_ProofField](LOWER(CONVERT(NVARCHAR(64), ap.[ContentHashFr], 2))),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(11), ap.[OwnPolicyId])),
        [tenant].[fn_ProofField](ap.[TitleEn]),
        [tenant].[fn_ProofField](ap.[TitleFr]),
        [tenant].[fn_ProofField](ap.[BodyEn]),
        [tenant].[fn_ProofField](ap.[BodyFr]),
        [tenant].[fn_ProofField](CONVERT(NVARCHAR(19), ap.[FormOpenedUtc], 126) + N'Z'),
        [tenant].[fn_ProofField](ap.[AdoptedVia])) AS [Canonical]) c
    WHERE ap.[TenantId] = @TenantId;
