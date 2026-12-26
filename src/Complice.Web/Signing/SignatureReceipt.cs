using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Email;
using Complice.Core.Employees;
using Complice.Core.Proof;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Signing;

/// <summary>
/// Roadmap #93, slice 3: after signing, the person gets their receipt by email, a copy of the proof kept outside our
/// database. The email is queued with the signature (tenant.Acknowledgment_Sign) when the person has an address on file;
/// the receipt PDF is built from the signature when the email is sent (<see cref="SignatureReceiptAttachments"/>), so no
/// file is stored for it.
/// </summary>
public static class SignatureReceipt
{
    /// <summary>The email in the language the person signed in; it holds no link.</summary>
    public static SignatureReceiptEmail Build(IStringLocalizer<SharedResource> t, string language, string jurisdictionCode, string businessName, string policyTitle)
    {
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var subject = t["SignReceiptEmailSubject", policyTitle, businessName].Value;
            var body = t["SignReceiptEmailBody", policyTitle, businessName].Value;
            var keep = t["SignReceiptEmailKeep"].Value;
            var footer = t["SignEmailFooter", businessName].Value;
            var text = new StringBuilder().Append(body).Append("\n\n").Append(keep).Append("\n\n").Append(footer).Append('\n').ToString();
            var html = new StringBuilder()
                .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:520px'>")
                .Append("<p>").Append(Encode(body)).Append("</p>")
                .Append("<p>").Append(Encode(keep)).Append("</p>")
                .Append("<p style='color:#5d6b75;font-size:13px'>").Append(Encode(footer)).Append("</p></div>").ToString();
            return new SignatureReceiptEmail(subject, html, text, EmailMessage.SenderName(businessName), language == "fr" ? "recu-signature.pdf" : "signature-receipt.pdf");
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}

/// <summary>Builds the receipt PDF attached to a receipt email ("proof-receipt/{tenant}/{signature}"), when it is sent.</summary>
public sealed class SignatureReceiptAttachments(SignatureProofData proof, IStringLocalizer<SharedResource> t)
{
    public const string KeyPrefix = "proof-receipt/";

    /// <summary>The tenant and signature named by an attachment key; null when the key is not a receipt's.</summary>
    public static (int TenantId, int AcknowledgmentId)? Parse(string? key)
    {
        if (key is null || !key.StartsWith(KeyPrefix, StringComparison.Ordinal)) return null;
        var parts = key[KeyPrefix.Length..].Split('/');
        return parts.Length == 2 && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var tenant)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var signature)
            ? (tenant, signature) : null;
    }

    /// <summary>The receipt of one signature, in the language it was signed in. Throws when the signature is gone (the
    /// business was deleted before the email left): the email then fails, never leaves without its receipt.</summary>
    public async Task<EmailAttachment> BuildAsync(int tenantId, int acknowledgmentId, CancellationToken cancellationToken)
    {
        var signature = await proof.GetAsync(tenantId, acknowledgmentId, null, cancellationToken)
            ?? throw new InvalidOperationException("The signature of this receipt no longer exists.");
        var language = Cultures.IsSupported(signature.Record.Culture?.Trim()) ? signature.Record.Culture!.Trim() : "en";
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var content = ProofDocument.Build([signature], ProofMode.Receipt, SignatureProof.Words(t), language, DateTime.UtcNow);
            return new EmailAttachment(ProofFileName.Pdf([signature], ProofMode.Receipt, language), "application/pdf", ProofDocument.Generate(content));
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }
}
