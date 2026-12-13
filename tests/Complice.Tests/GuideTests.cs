using System.Text.RegularExpressions;
using Complice.Core;
using Complice.Core.Data;
using Complice.Core.Guides;
using Complice.Core.Rules;

namespace Complice.Tests;

/// <summary>The public answer pages, 20 for Ontario and 16 for Québec: complete in both languages and pointing at things that exist.</summary>
public partial class GuideTests
{
    private static readonly GuideLibrary Library = new();

    public static TheoryData<string> Slugs()
    {
        var data = new TheoryData<string>();
        foreach (var guide in Library.All) data.Add(guide.Slug);
        return data;
    }

    [Fact]
    public void Loads_the_20_Ontario_guides_and_the_16_Quebec_guides()
    {
        Assert.Equal(36, Library.All.Count);
        Assert.Equal(Enumerable.Range(1, 20), Library.For("ON").Select(g => g.Order).Order());
        Assert.Equal(Enumerable.Range(1, 16), Library.For("QC").Select(g => g.Order).Order());
        Assert.All(Library.All, g => Assert.Contains(g.Jurisdiction, new[] { "ON", "QC" }));
        Assert.Equal(72, Library.All.SelectMany(g => new[] { g.Slug, g.SlugFr }).Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(Slugs))]
    public void Each_guide_is_complete_in_both_languages(string slug)
    {
        var guide = Library.Find(slug)!;
        Assert.Matches(SlugPattern(), guide.Slug);
        Assert.Matches(SlugPattern(), guide.SlugFr);
        Assert.Contains(guide.Group, GuideLibrary.Groups);
        Assert.True(guide.Updated <= DateOnly.FromDateTime(DateTime.Today.AddDays(1)));

        foreach (var text in new[] { guide.En, guide.Fr })
        {
            Assert.False(string.IsNullOrWhiteSpace(text.Title));
            Assert.InRange(text.Description.Length, 50, 300);
            Assert.False(string.IsNullOrWhiteSpace(text.Answer));
            Assert.NotEmpty(text.Who);
            Assert.InRange(text.Steps.Count, 3, 5);
            Assert.False(string.IsNullOrWhiteSpace(text.NextText));
            Assert.False(string.IsNullOrWhiteSpace(text.NextButton));
            Assert.All(text.Who.Concat(text.Steps).Concat(text.Notes ?? []), line => Assert.False(string.IsNullOrWhiteSpace(line)));
        }
        Assert.Equal(guide.En.Who.Count, guide.Fr.Who.Count);
        Assert.Equal(guide.En.Steps.Count, guide.Fr.Steps.Count);
        Assert.Equal(guide.En.Notes?.Count ?? 0, guide.Fr.Notes?.Count ?? 0);
    }

    [Theory]
    [MemberData(nameof(Slugs))]
    public void Each_guide_has_official_sources_and_a_known_next_step(string slug)
    {
        var guide = Library.Find(slug)!;
        Assert.NotEmpty(guide.Sources);
        Assert.All(guide.Sources, s =>
        {
            Assert.StartsWith("https://", s.Url);
            Assert.True(s.UrlFr is null || s.UrlFr.StartsWith("https://"));
            Assert.False(string.IsNullOrWhiteSpace(s.En));
            Assert.False(string.IsNullOrWhiteSpace(s.Fr));
        });
        Assert.Contains(guide.Next.Page, GuideLibrary.NextPages);
        Assert.Equal(guide.Next.Page == "/Obligations/Detail", guide.Next.Slug is not null);
    }

    [Theory]
    [MemberData(nameof(Slugs))]
    public void Each_Quebec_guide_is_gender_neutral_in_French(string slug)
    {
        var guide = Library.Find(slug)!;
        if (guide.Jurisdiction != "QC") return; // The Ontario guides still quote the statutes' wording (legal review, roadmap #54).
        var fr = guide.Fr;
        var lines = new[] { fr.Title, fr.Description, fr.Answer, fr.NextText, fr.NextButton }.Concat(fr.Who).Concat(fr.Steps).Concat(fr.Notes ?? []);
        var problems = lines.SelectMany(line => GenderNeutralFrenchTests.Problems(slug, line)).ToList();
        Assert.True(problems.Count == 0, "Gendered French:\n" + string.Join("\n", problems));
    }

    [Fact]
    public void Finds_guides_by_slug_and_by_obligation()
    {
        Assert.Equal("vacation-pay", Library.Find("Vacation-Pay")?.Slug);
        Assert.Equal("vacation-pay", Library.Find("paie-de-vacances")?.Slug);
        Assert.Equal("paie-de-vacances", Library.Find("vacation-pay")!.SlugFor("fr"));
        Assert.Null(Library.Find("nothing-here"));
        var harassment = Library.ForObligation("ON", "harassment_policy").Select(g => g.Slug).ToList();
        Assert.Contains("workplace-harassment-policy", harassment);
        Assert.Contains("harassment-complaint-next-steps", harassment);
        Assert.Equal(["quebec-hiring-your-first-employee", "quebec-harassment-policy", "quebec-harassment-complaint"], Library.ForObligation("QC", "harassment_policy").Select(g => g.Slug));

        // Each province's site finds only its own guides.
        Assert.NotNull(Library.Find("jours-feries-quebec", "QC"));
        Assert.Null(Library.Find("jours-feries-quebec", "ON"));
        Assert.Null(Library.Find("vacation-pay", "QC"));
    }

    [Fact]
    public void The_app_container_gives_the_full_library()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection()
            .AddCompliceCore(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        using var provider = Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(services);
        Assert.Equal(36, Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<GuideLibrary>(provider).All.Count);
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();
}

/// <summary>Guides against the rules of their province in the database.</summary>
public class GuideRuleTests
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    [Fact]
    public async Task Every_rule_a_guide_names_exists_in_its_province()
    {
        foreach (var guide in new GuideLibrary().All)
        {
            var rules = (await new ObligationData(Connections).PublicListAsync(guide.Jurisdiction)).ToDictionary(o => o.ObligationCode, o => o.Slug);
            Assert.All(guide.Obligations, code => Assert.True(rules.ContainsKey(code), $"{guide.Slug}: unknown rule {code}"));
            if (guide.Next.Slug is { } slug) Assert.Contains(slug, rules.Values);
        }
    }
}
