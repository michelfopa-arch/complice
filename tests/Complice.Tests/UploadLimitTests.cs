namespace Complice.Tests;

/// <summary>
/// Security review L9 (2026-12-14): an upload page states its own request size limit, so a request far above the file
/// limit is refused before it is read, instead of being buffered up to Kestrel's 30 MB default.
/// </summary>
public class UploadLimitTests
{
    private static string Root()
    {
        var dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "src", "Complice.Web"))) dir = Path.GetDirectoryName(dir)!;
        return dir;
    }

    [Fact]
    public void Every_page_that_takes_a_file_limits_the_request_size()
    {
        var pages = Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Web", "Pages"), "*.cshtml.cs", SearchOption.AllDirectories)
            .Where(f => File.ReadAllText(f).Contains("IFormFile"))
            .ToList();
        Assert.True(pages.Count >= 10, $"only {pages.Count} upload pages found");
        Assert.All(pages, f => Assert.True(File.ReadAllText(f).Contains("[RequestSizeLimit("), $"{Path.GetFileName(f)} has no [RequestSizeLimit]"));
    }
}
