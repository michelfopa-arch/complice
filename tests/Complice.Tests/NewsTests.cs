using System.Text.RegularExpressions;
using Complice.Core;
using Complice.Core.Data;
using Complice.Core.Email;
using Complice.Core.Guides;
using Complice.Core.News;
using Complice.Core.Rules;
using Dapper;

namespace Complice.Tests;

/// <summary>The "What changed in Ontario/Québec law" items: complete in both languages and pointing at things that exist.</summary>
public partial class NewsTests
{
    private static readonly NewsLibrary Library = new();
    private static readonly GuideLibrary Guides = new();

    [Fact]
    public void Loads_the_items_newest_date_first_with_unique_slugs()
    {
        Assert.True(Library.All.Count >= 4);
        Assert.Equal(Library.All.OrderByDescending(i => i.Date).Select(i => i.Slug), Library.All.Select(i => i.Slug));
        Assert.Equal(Library.All.Count * 2, Library.All.SelectMany(i => new[] { i.Slug, i.SlugFr }).Distinct().Count());
    }

    [Fact]
    public void Each_item_is_complete_in_both_languages()
    {
        foreach (var item in Library.All)
        {
            Assert.Matches(SlugPattern(), item.Slug);
            Assert.Matches(SlugPattern(), item.SlugFr);
            Assert.True(item.Slug.Length <= 100, item.Slug);  // news.Issue.Slug
            Assert.Contains(item.Kind, NewsLibrary.Kinds);
            Assert.Contains(item.Jurisdiction, new[] { "ON", "QC" });
            Assert.NotEmpty(item.Sources);
            Assert.All(item.Sources, s => Assert.StartsWith("https://", s.Url));
            foreach (var text in new[] { item.En, item.Fr })
            {
                Assert.False(string.IsNullOrWhiteSpace(text.Title), item.Slug);
                Assert.False(string.IsNullOrWhiteSpace(text.Summary), item.Slug);
                Assert.NotEmpty(text.Body);
                Assert.NotEmpty(text.Steps);
            }
            Assert.Equal(item.En.Body.Count, item.Fr.Body.Count);
            Assert.Equal(item.En.Steps.Count, item.Fr.Steps.Count);
            Assert.NotEqual(item.En.Title, item.Fr.Title);
        }
    }

    [Fact]
    public void Linked_guides_exist() =>
        Assert.All(Library.All.SelectMany(i => i.Guides), slug => Assert.NotNull(Guides.Find(slug)));

    [Fact]
    public void Finds_items_by_either_slug_in_any_case()
    {
        var item = Library.All[0];
        Assert.Same(item, Library.Find(item.Slug.ToUpperInvariant()));
        Assert.Same(item, Library.Find(item.SlugFr));
        Assert.Null(Library.Find("nothing-here"));
    }

    [Fact]
    public void The_container_gets_the_full_library()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection()
            .AddCompliceCore(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        using var provider = Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(services);
        Assert.Equal(Library.All.Count, Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<NewsLibrary>(provider).All.Count);
        Assert.False(Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<NewsletterOptions>(provider).IsReady);
    }

    [Fact]
    public void Newsletter_needs_a_mailing_address()
    {
        Assert.False(new NewsletterOptions().IsReady);
        Assert.False(new NewsletterOptions { MailingAddress = "  " }.IsReady);
        Assert.True(new NewsletterOptions { MailingAddress = "PO Box 1, Toronto ON" }.IsReady);
    }

    [Fact]
    public void Linked_guides_are_from_the_same_province() =>
        Assert.All(Library.All, item => Assert.All(item.Guides, slug => Assert.Equal(item.Jurisdiction, Guides.Find(slug)!.Jurisdiction)));

    // Roadmap #65: Québec items on the Québec site, each from an official Québec source; never Ontario content.
    [Fact]
    public void Quebec_has_its_own_items_from_official_quebec_sources()
    {
        var quebec = Library.For("QC");
        Assert.True(quebec.Count >= 3, "fewer than 3 Québec news items");
        string[] official = ["www.legisquebec.gouv.qc.ca", "www.cnesst.gouv.qc.ca", "www.quebec.ca", "cdn-contenu.quebec.ca", "www.publicationsduquebec.gouv.qc.ca", "www.oqlf.gouv.qc.ca"];
        foreach (var item in quebec)
        {
            Assert.All(item.Sources, s =>
            {
                Assert.Contains(new Uri(s.Url).Host, official);
                if (s.UrlFr is not null) Assert.Contains(new Uri(s.UrlFr).Host, official);
            });
            foreach (var text in new[] { item.En, item.Fr })
                Assert.DoesNotContain("Ontario", string.Join(" ", [text.Title, text.Summary, .. text.Body, .. text.Steps]));
        }
        Assert.All(Library.For("ON"), item => Assert.DoesNotContain("Québec", item.Fr.Title + item.Fr.Summary + string.Join(" ", item.Fr.Body)));
    }

    [Fact]
    public void French_news_is_gender_neutral()
    {
        var problems = Library.All.SelectMany(i => new[] { i.Fr.Title, i.Fr.Summary }.Concat(i.Fr.Body).Concat(i.Fr.Steps)
            .SelectMany(text => GenderNeutralFrenchTests.Problems(i.SlugFr, text))).ToList();
        Assert.True(problems.Count == 0, "Gendered French in the news:\n" + string.Join("\n", problems));
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();
}

/// <summary>Newsletter procedures against the local database. Uses Quebec, which has no real subscribers, and its own addresses.</summary>
// news.Subscriber_Request deletes every unconfirmed request older than 30 days, as ops.Retention_Purge does: run in
// parallel, it took RetentionTests' old request before that test's purge could count it.
[Collection(RetentionPurge.Collection)]
public class NewsletterDatabaseTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private readonly NewsletterData _data = new(Connections);
    private readonly string _email = $"news-{Guid.NewGuid():N}@example.com";
    private readonly string _slug = $"test-{Guid.NewGuid():N}";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM ops.EmailOutbox WHERE ToAddress = @Email;
            DELETE FROM news.Subscriber WHERE Email = @Email;
            DELETE FROM news.Issue WHERE Slug = @Slug;
            """, new { Email = _email, Slug = _slug });
    }

    private Task<SubscribeOutcome> RequestAsync(string token) =>
        _data.RequestAsync(_email, "QC", "fr", "Consent text", token, new EmailMessage(_email, "Confirm", "<p>Confirm</p>", "Confirm"));

    private static IssueText Text(string language) => new(
        $"Subject {language}", $"<a href='https://x/{language}/news/unsubscribe/{NewsletterData.TokenPlaceholder}'>stop</a>",
        $"stop: https://x/{language}/news/unsubscribe/{NewsletterData.TokenPlaceholder}",
        $"https://x/{language}/news/unsubscribe/{NewsletterData.TokenPlaceholder}");

    private async Task<int> OutboxCountAsync()
    {
        await using var connection = await Connections.OpenAsync();
        return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @Email", new { Email = _email });
    }

    [Fact]
    public async Task Request_queues_one_confirmation_and_throttles_repeats()
    {
        Assert.Equal(SubscribeOutcome.Queued, await RequestAsync(NewsletterData.NewToken()));
        Assert.Equal(SubscribeOutcome.Throttled, await RequestAsync(NewsletterData.NewToken()));
        Assert.Equal(1, await OutboxCountAsync());

        await using var connection = await Connections.OpenAsync();
        var row = await connection.QuerySingleAsync<(string Status, string ConsentText, string Culture)>(
            "SELECT Status, ConsentText, Culture FROM news.Subscriber WHERE Email = @Email", new { Email = _email });
        Assert.Equal(("P", "Consent text", "fr"), row);
    }

    [Fact]
    public async Task Confirm_starts_the_subscription_once()
    {
        var token = NewsletterData.NewToken();
        await RequestAsync(token);

        Assert.Equal(ConfirmOutcome.Invalid, await _data.ConfirmAsync(NewsletterData.NewToken()));
        Assert.Equal(ConfirmOutcome.Confirmed, await _data.ConfirmAsync(token));
        Assert.Equal(ConfirmOutcome.AlreadyConfirmed, await _data.ConfirmAsync(token));

        // Asking again once subscribed sends nothing.
        Assert.Equal(SubscribeOutcome.AlreadyConfirmed, await RequestAsync(NewsletterData.NewToken()));
        Assert.Equal(1, await OutboxCountAsync());
    }

    [Fact]
    public async Task Expired_links_do_not_confirm()
    {
        var token = NewsletterData.NewToken();
        await RequestAsync(token);
        await using (var connection = await Connections.OpenAsync())
        {
            await connection.ExecuteAsync("UPDATE news.Subscriber SET ConfirmExpiresUtc = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Email = @Email", new { Email = _email });
        }
        Assert.Equal(ConfirmOutcome.Expired, await _data.ConfirmAsync(token));
    }

    [Fact]
    public async Task An_issue_goes_once_to_confirmed_subscribers_with_their_own_unsubscribe_link()
    {
        var token = NewsletterData.NewToken();
        await RequestAsync(token);
        await _data.ConfirmAsync(token);

        Assert.True(await _data.QueueIssueAsync("QC", _slug, Text("en"), Text("fr")) >= 1);
        Assert.Null(await _data.QueueIssueAsync("QC", _slug, Text("en"), Text("fr")));

        await using var connection = await Connections.OpenAsync();
        var email = await connection.QuerySingleAsync<(string Subject, string HtmlBody, string TextBody, string ListUnsubscribeUrl)>(
            "SELECT Subject, HtmlBody, TextBody, ListUnsubscribeUrl FROM ops.EmailOutbox WHERE ToAddress = @Email AND ListUnsubscribeUrl IS NOT NULL",
            new { Email = _email });
        var unsubscribe = await connection.QuerySingleAsync<string>("SELECT UnsubscribeToken FROM news.Subscriber WHERE Email = @Email", new { Email = _email });

        Assert.Equal("Subject fr", email.Subject);  // the subscriber's language
        Assert.Equal($"https://x/fr/news/unsubscribe/{unsubscribe}", email.ListUnsubscribeUrl);
        Assert.Contains(unsubscribe, email.HtmlBody);
        Assert.Contains(unsubscribe, email.TextBody);
        Assert.DoesNotContain(NewsletterData.TokenPlaceholder, email.HtmlBody + email.TextBody);

        var subscriber = await _data.GetByTokenAsync(unsubscribe);
        Assert.Equal(new NewsletterSubscriber(_email, "QC", "fr", true), subscriber);
    }

    [Fact]
    public async Task Unsubscribe_stops_waiting_issues_and_later_ones()
    {
        var token = NewsletterData.NewToken();
        await RequestAsync(token);
        await _data.ConfirmAsync(token);
        await _data.QueueIssueAsync("QC", _slug, Text("en"), Text("fr"));

        await using var connection = await Connections.OpenAsync();
        var unsubscribe = await connection.QuerySingleAsync<string>("SELECT UnsubscribeToken FROM news.Subscriber WHERE Email = @Email", new { Email = _email });

        Assert.True(await _data.UnsubscribeAsync(unsubscribe));
        Assert.True(await _data.UnsubscribeAsync(unsubscribe));  // a second click changes nothing
        Assert.False(await _data.UnsubscribeAsync(NewsletterData.NewToken()));
        Assert.False(await _data.UnsubscribeAsync("not a token"));
        Assert.False((await _data.GetByTokenAsync(unsubscribe))!.IsSubscribed);

        // The waiting issue is gone; the confirmation email (not a newsletter) is untouched.
        Assert.Equal(0, await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM ops.EmailOutbox WHERE ToAddress = @Email AND ListUnsubscribeUrl IS NOT NULL", new { Email = _email }));
        Assert.Equal(1, await OutboxCountAsync());

        // Later issues skip the address.
        await connection.ExecuteAsync("DELETE FROM news.Issue WHERE Slug = @Slug", new { Slug = _slug });
        await _data.QueueIssueAsync("QC", _slug, Text("en"), Text("fr"));
        Assert.Equal(1, await OutboxCountAsync());

        // Asking again later is a new request that needs a new confirmation.
        Assert.Equal(SubscribeOutcome.Queued, await RequestAsync(NewsletterData.NewToken()));
    }

    [Fact]
    public async Task Every_rule_a_news_item_names_exists()
    {
        var obligations = new ObligationData(Connections);
        foreach (var jurisdiction in new[] { "ON", "QC" })
        {
            // Each item names rules of its own province: the news page lists them from that province only.
            var codes = (await obligations.PublicListAsync(jurisdiction)).Select(o => o.ObligationCode).ToHashSet();
            Assert.All(new NewsLibrary().For(jurisdiction).SelectMany(i => i.Obligations), code => Assert.Contains(code, codes));
        }
    }
}
