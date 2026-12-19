using System.Text.RegularExpressions;
using System.Xml.Linq;
using Complice.Core.Seo;

namespace Complice.Tests;

/// <summary>
/// Roadmap #91: the sample documents for a made-up business (scripts/make-samples.ps1). Each linked file is there and
/// small, each province's site links only its own samples and serves no other, and the link texts promise nothing
/// about the law. Reads the web project's files; no database.
/// </summary>
public partial class SampleDocumentTests
{
    private static readonly string WebRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Complice.Web"));
    private static string Served(string path) => Path.Combine(WebRoot, "wwwroot", path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
    private static string Page(params string[] parts) => File.ReadAllText(Path.Combine([WebRoot, "Pages", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(WebRoot, "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    [Theory]
    [InlineData("QC")]
    [InlineData("ON")]
    public void Each_linked_sample_is_a_small_pdf_that_exists(string jurisdiction)
    {
        var documents = SampleDocuments.For(jurisdiction);
        Assert.Contains(documents, d => d.Kind == "binder");
        Assert.Contains(documents, d => d.Kind == "certificate");
        foreach (var document in documents)
        {
            var file = new FileInfo(Served(document.Path));
            Assert.True(file.Exists, $"{document.Path} is linked but not in wwwroot");
            Assert.InRange(file.Length, 2_000, 1024 * 1024);
            using var stream = file.OpenRead();
            var head = new byte[5];
            stream.ReadExactly(head);
            Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(head));
        }
    }

    [Fact]
    public void Quebec_has_the_adopted_harassment_policy_in_French_and_Ontario_its_samples_in_English()
    {
        Assert.Contains(SampleDocuments.Quebec, d => d.Kind == "policy");
        // QT18-07: an Ontario visitor sees what a policy looks like too, first in the list as in Québec.
        Assert.Equal("policy", SampleDocuments.Ontario[0].Kind);
        Assert.Equal("policy", SampleDocuments.Quebec[0].Kind);
        Assert.All(SampleDocuments.Quebec, d => Assert.Equal("fr", d.Language));
        Assert.All(SampleDocuments.Ontario, d => Assert.Equal("en", d.Language));
        Assert.Contains("Exemple", SampleDocuments.BusinessName("QC"));
        Assert.Contains("Sample", SampleDocuments.BusinessName("ON"));
    }

    [Fact]
    public void Each_site_links_and_serves_only_its_own_province_samples()
    {
        Assert.All(SampleDocuments.For("QC"), d => Assert.StartsWith("/samples/qc/", d.Path));
        Assert.All(SampleDocuments.For("ON"), d => Assert.StartsWith("/samples/on/", d.Path));
        Assert.Same(SampleDocuments.Ontario, SampleDocuments.For("XX"));   // any other host is Ontario, as RequestJurisdiction

        foreach (var document in SampleDocuments.Quebec)
        {
            Assert.True(SampleDocuments.IsOtherProvince(document.Path, "ON"), $"the Ontario domain would serve {document.Path}");
            Assert.False(SampleDocuments.IsOtherProvince(document.Path, "QC"));
        }
        foreach (var document in SampleDocuments.Ontario)
        {
            Assert.True(SampleDocuments.IsOtherProvince(document.Path, "QC"), $"the Québec domain would serve {document.Path}");
            Assert.False(SampleDocuments.IsOtherProvince(document.Path, "ON"));
        }
        Assert.True(SampleDocuments.IsOtherProvince("/SAMPLES/QC/x.pdf", "ON"));
        Assert.True(SampleDocuments.IsOtherProvince("/samples/x.pdf", "ON"));
        Assert.False(SampleDocuments.IsOtherProvince("/css/site.css", "ON"));

        // Every file in a province's folder is one of its listed samples: nothing unlisted is served.
        foreach (var (folder, documents) in new[] { ("qc", SampleDocuments.Quebec), ("on", SampleDocuments.Ontario) })
        {
            var listed = documents.Select(d => Path.GetFileName(d.Path)).Order().ToArray();
            var present = Directory.GetFiles(Served($"/samples/{folder}")).Select(f => Path.GetFileName(f)).Order().ToArray();
            Assert.Equal(listed, present);
        }
        Assert.Empty(Directory.GetFiles(Served("/samples")));

        // The pages link the samples through the one partial, which reads the request's province.
        var partial = Page("Shared", "_SampleDocuments.cshtml");
        Assert.Contains("SampleDocuments.For(jurisdiction)", partial);
        Assert.Contains("var jurisdiction = RequestJurisdiction.Get(ViewContext.HttpContext);", partial);
        Assert.Contains("data-samples-note", partial);
        foreach (var page in new[] { Page("Index.cshtml"), Page("Pilot.cshtml") })
        {
            Assert.Contains("<partial name=\"_SampleDocuments\" />", page);
            Assert.DoesNotContain("/samples/", page);
        }
        Assert.Contains("SampleDocuments.IsOtherProvince", File.ReadAllText(Path.Combine(WebRoot, "Program.cs")));
    }

    [GeneratedRegex(@"\b(compliant|compliance|conforme|conformité|guarantee|garanti\w*|meets? the law|respecte la loi|Ontario|Québec|Quebec)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Forbidden();

    [Theory]
    [InlineData("SharedResource.resx", "made-up", "not legal advice")]
    [InlineData("SharedResource.fr.resx", "fictive", "pas des conseils juridiques")]
    public void The_link_texts_say_it_is_an_example_and_promise_nothing(string file, string madeUp, string notAdvice)
    {
        var texts = Texts(file);
        string[] keys = ["SamplesIntro", "SamplesNote", "Sample_policy", "Sample_certificate", "Sample_binder", "SampleLanguage_fr", "SampleLanguage_en"];
        foreach (var key in keys)
        {
            Assert.True(texts.ContainsKey(key), $"{file} has no {key}");
            Assert.DoesNotMatch(Forbidden(), texts[key]);
            Assert.DoesNotContain("·", texts[key]);   // gender-neutral French without point médian
        }
        Assert.Contains("{0}", texts["SamplesIntro"]);
        Assert.Contains(madeUp, texts["SamplesIntro"]);
        Assert.Contains(notAdvice, texts["SamplesNote"]);
    }
}
