using Complice.Core.Email;
using Complice.Core.Employees;
using Complice.Core.Proof;

namespace Complice.Tests;

/// <summary>QA findings of the new hire's first day (docs/qa/qa-report-new-hire-2026-12-15.md): the parts without a database.</summary>
public class NewHireFixesTests
{
    [Theory]   // NH-05: small differences are fine; only a name with nothing in common is asked about.
    [InlineData("Léa Tremblay", "Léa Tremblay", true)]
    [InlineData("lea   TREMBLAY", "Léa Tremblay", true)]
    [InlineData("Léa", "Léa Tremblay", true)]
    [InlineData("Tremblay-Roy Léa", "Léa Tremblay", true)]
    [InlineData("Alex Côté", "Alexandra Côté", true)]
    [InlineData("Noemie Cote", "Noémie Côté", true)]
    [InlineData("Jean-François", "Jean François Roy", true)]
    [InlineData("Bob Smith", "Léa Tremblay", false)]
    [InlineData("x", "Léa Tremblay", false)]
    [InlineData("", "Léa Tremblay", false)]
    [InlineData("Anyone", "", true)]
    public void A_typed_name_resembles_the_name_on_file_despite_case_accents_and_spaces(string typed, string onFile, bool resembles) =>
        Assert.Equal(resembles, TypedNames.Resembles(typed, onFile));

    [Fact]   // NH-07: one display name per email; the address stays the province's.
    public void Emails_to_staff_come_from_the_business_via_Complice_and_the_others_from_Complice()
    {
        var options = new EmailOptions { FromAddress = "no-reply@complice.local" };
        options.FromAddresses["QC"] = "no-reply@quebec.complice.local";
        Assert.Equal("Boulangerie Lavoie via Complice", options.SenderNameFor("Boulangerie Lavoie"));
        Assert.Equal("Complice", options.SenderNameFor(null));
        Assert.Equal("Complice", options.SenderNameFor("  "));
        Assert.Equal("no-reply@quebec.complice.local", options.FromFor("QC"));
        // Nothing that breaks a header.
        Assert.Equal("Café A B via Complice", EmailMessage.SenderName("Café \"A\" <B>\r\n"));
    }

    [Fact]
    public async Task The_file_provider_writes_the_display_name_encoded_and_no_reply_to()
    {
        var folder = Path.Combine(Path.GetTempPath(), "complice-nh07-" + Guid.NewGuid().ToString("N"));
        try
        {
            var sender = new FileEmailSender(folder, "no-reply@complice.local", Microsoft.Extensions.Logging.Abstractions.NullLogger<FileEmailSender>.Instance);
            await sender.SendAsync(new EmailMessage("lea@example.com", "Bienvenue", "<p>x</p>", "x", From: "no-reply@quebec.complice.local",
                FromName: "Café Lavoie via Complice"));
            var eml = await File.ReadAllTextAsync(Directory.GetFiles(folder).Single());
            var from = eml.Split('\n').Select(l => l.TrimEnd('\r')).First(l => l.StartsWith("From:"));
            Assert.EndsWith("<no-reply@quebec.complice.local>", from.Trim());
            var encoded = from[(from.IndexOf("=?utf-8?B?", StringComparison.Ordinal) + 10)..from.IndexOf("?=", StringComparison.Ordinal)];
            Assert.Equal("Café Lavoie via Complice", System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(encoded)));
            Assert.DoesNotContain("Reply-To", eml);
            Assert.Equal("Complice <no-reply@complice.local>", FileEmailSender.FromHeader("Complice", "no-reply@complice.local"));   // a plain name stays readable
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    [Fact]   // NH-05: the new NameEntry joins the proof chain only when set, so earlier signatures keep their hash.
    public void The_name_entry_is_in_the_canonical_form_only_when_set()
    {
        var before = new AcknowledgmentRow { AcknowledgmentId = 1, TenantId = 2, EmployeeId = 3, AdoptedPolicyId = 4, TypedName = "Léa", Culture = "fr", DocumentHash = new byte[32] };
        var typed = ProofChain.AcknowledgmentCanonical(new AcknowledgmentRow
        {
            AcknowledgmentId = 1, TenantId = 2, EmployeeId = 3, AdoptedPolicyId = 4, TypedName = "Léa", Culture = "fr", DocumentHash = new byte[32], NameEntry = "typed",
        });
        Assert.Equal(ProofChain.AcknowledgmentCanonical(before) + "|5:typed", typed);
    }
}
