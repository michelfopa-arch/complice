using System.Text.RegularExpressions;
using Complice.Core.Guides;
using Complice.Core.Security;

namespace Complice.Tests;

/// <summary>
/// The guide videos (roadmap #64): the published YouTube ids, the right language, the Québec site only, and nothing
/// from YouTube before the visitor clicks. No database.
/// </summary>
public partial class VideoTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
    private static readonly string WebRoot = Path.Combine(Root, "src", "Complice.Web");

    [Fact]
    public void Video_01_is_the_published_French_and_English_upload()
    {
        var video = Videos.QuebecEmployerObligations;
        Assert.Equal("OA6iy1bn8rs", video.YouTubeId("fr"));
        Assert.Equal("pVp08VS7SMw", video.YouTubeId("en"));
        Assert.Equal("https://www.youtube-nocookie.com/embed/OA6iy1bn8rs?autoplay=1&rel=0", video.EmbedUrl("fr"));
        Assert.Equal("https://www.youtube-nocookie.com/embed/pVp08VS7SMw?autoplay=1&rel=0", video.EmbedUrl("en"));
        Assert.Equal("https://www.youtube.com/watch?v=OA6iy1bn8rs", video.WatchUrl("fr"));
        Assert.Contains("Québec", video.Title("fr"));
        Assert.Contains("Québec", video.Title("en"));

        // Every id shown in the app is in the "Published" table of the channel plan, in its language.
        var readme = File.ReadAllText(Path.Combine(Root, "docs", "marketing", "videos", "README.md"));
        foreach (var v in Videos.All)
        {
            Assert.Matches($@"\|\s*FR\s*\|\s*{v.YouTubeIdFr}\s*\|", readme);
            Assert.Matches($@"\|\s*EN\s*\|\s*{v.YouTubeIdEn}\s*\|", readme);
        }
    }

    [Fact]
    public void Videos_02_and_03_are_on_the_Quebec_harassment_policy_guide_and_video_01_stays_the_overview()
    {
        Assert.Equal(("9S_S3SkYZH0", "5vqbOF5VMBU"), (Videos.QuebecHarassmentPolicy.YouTubeId("fr"), Videos.QuebecHarassmentPolicy.YouTubeId("en")));
        Assert.Equal(("1BpKmQstEPU", "mShUhvZQXIU"), (Videos.QuebecTeamSignatures.YouTubeId("fr"), Videos.QuebecTeamSignatures.YouTubeId("en")));
        Assert.Equal("Votre politique contre le harcèlement au Québec, en 5 minutes", Videos.QuebecHarassmentPolicy.Title("fr"));
        Assert.Equal("Adopt your Québec harassment policy in 5 minutes", Videos.QuebecHarassmentPolicy.Title("en"));
        Assert.Equal("Qui a signé? La preuve qui avance avec votre équipe", Videos.QuebecTeamSignatures.Title("fr"));
        Assert.Equal("Who signed? The proof that keeps up with your team", Videos.QuebecTeamSignatures.Title("en"));

        // The guide exists on the Québec site; it shows video 02, then video 03 below it, and not the overview.
        var guide = new GuideLibrary().Find(Videos.QuebecHarassmentPolicyGuide, "QC");
        Assert.NotNull(guide);
        Assert.Equal([Videos.QuebecHarassmentPolicy, Videos.QuebecTeamSignatures], Videos.ForGuide("QC", guide!.Slug));
        // The guide about proving staff signed the policies (batch 5) shows video 03 alone, on the Québec site only.
        Assert.NotNull(new GuideLibrary().Find(Videos.QuebecProofGuide, "QC"));
        Assert.Equal([Videos.QuebecTeamSignatures], Videos.ForGuide("QC", Videos.QuebecProofGuide));
        Assert.Empty(Videos.ForGuide("ON", "ontario-proof-staff-received-policies"));
        // Every other Québec guide and the guides list keep video 01.
        Assert.Equal([Videos.QuebecEmployerObligations], Videos.ForGuide("QC", "quebec-statutory-holidays"));
        Assert.Same(Videos.QuebecEmployerObligations, Videos.ForGuides("QC"));
    }

    [Fact]
    public void Videos_show_on_the_Quebec_site_only()
    {
        Assert.All(Videos.All, v => Assert.Equal("QC", v.Jurisdiction));
        Assert.Same(Videos.QuebecEmployerObligations, Videos.ForGuides("QC"));
        Assert.Null(Videos.ForGuides("ON"));

        // The guide pages take the videos of the guide's own province, never of the request alone.
        var detail = File.ReadAllText(Path.Combine(WebRoot, "Pages", "Guides", "Detail.cshtml"));
        Assert.Contains("Videos.ForGuide(guide.Jurisdiction, guide.Slug)", detail);
        Assert.Empty(Videos.ForGuide("ON", "workplace-harassment-policy"));
        Assert.Empty(Videos.ForGuide("ON", Videos.QuebecHarassmentPolicyGuide));   // a Québec guide's slug asked as Ontario
        var index = File.ReadAllText(Path.Combine(WebRoot, "Pages", "Guides", "Index.cshtml.cs"));
        Assert.Contains("Videos.ForGuides(RequestJurisdiction.Get(HttpContext))", index);
    }

    [Fact]
    public void Nothing_comes_from_YouTube_before_a_click()
    {
        // No page has a frame or a YouTube image: the player is created by page.js, in the click handler only.
        foreach (var file in Directory.EnumerateFiles(Path.Combine(WebRoot, "Pages"), "*.cshtml", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            // Roadmap #39: a business's own training video; the page puts the player in only after the person's click
            // (the click goes through ?handler=Open, which records it and comes back with ?play=true).
            if (Path.GetFileName(file) == "SignTraining.cshtml")
            {
                Assert.Matches(@"else if \(video is \{ IsEmbedded: true \} && Model\.Play\)\s*\{\s*<div[^>]*>\s*<iframe", text);
                Assert.Single(Regex.Matches(text, "<iframe"));
                continue;
            }
            Assert.DoesNotMatch(@"<iframe", text);
            Assert.DoesNotMatch(@"ytimg\.com|img\.youtube\.com", text);
        }

        var partial = File.ReadAllText(Path.Combine(WebRoot, "Pages", "Shared", "_GuideVideo.cshtml"));
        Assert.Contains("data-video=\"@video.EmbedUrl(culture)\"", partial);
        Assert.Contains("href=\"@video.WatchUrl(culture)\"", partial);
        Assert.DoesNotMatch(@"<img|src=", partial);

        var script = File.ReadAllText(Path.Combine(WebRoot, "wwwroot", "js", "page.js"));
        var handler = ClickHandler().Match(script);
        Assert.True(handler.Success, "page.js has no click handler for a[data-video]");
        Assert.Contains("createElement(\"iframe\")", handler.Value);
        Assert.Single(Regex.Matches(script, "createElement\\(\"iframe\"\\)"));

        // The content security policy lets in the youtube-nocookie.com player and no other frame.
        var csp = SecurityHeaders.ContentSecurityPolicy();
        Assert.Contains("frame-src https://www.youtube-nocookie.com https://player.vimeo.com;", csp);   // roadmap #39: Vimeo for own trainings
        Assert.DoesNotContain("youtube.com", csp.Replace("https://www.youtube-nocookie.com", ""));
    }

    [Fact]
    public void The_Quebec_privacy_policy_names_YouTube_after_a_click()
    {
        foreach (var name in new[] { "_PrivacyEn.cshtml", "_PrivacyFr.cshtml" })
        {
            var text = File.ReadAllText(Path.Combine(WebRoot, "Pages", "Legal", name));
            Assert.Matches(@"@if \(qc\)\s*\{\s*<li><strong>YouTube</strong>", text);
            Assert.Contains("youtube-nocookie.com", text);
        }
    }

    [GeneratedRegex(@"querySelectorAll\(""a\[data-video\]""\)\.forEach\(link => link\.addEventListener\(""click"", event => \{.*?\}\)\);", RegexOptions.Singleline)]
    private static partial Regex ClickHandler();
}
