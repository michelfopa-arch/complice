using System.Text;
using Complice.Core.Jurisdictions;
using Complice.Core.Storage;

namespace Complice.Tests;

public class FileKeyTests
{
    [Theory]
    [InlineData("tenants/abc/binders/file.pdf")]
    [InlineData("file.txt")]
    public void Accepts_relative_forward_slash_keys(string key) => Assert.Equal(key, FileKey.Validate(key));

    [Theory]
    [InlineData("")]
    [InlineData("/absolute/file.pdf")]
    [InlineData("tenants/../secrets.txt")]
    [InlineData(@"tenants\abc\file.pdf")]
    [InlineData("C:/file.pdf")]
    [InlineData("tenants//file.pdf")]
    public void Rejects_unsafe_keys(string key) => Assert.Throws<ArgumentException>(() => FileKey.Validate(key));
}

public class LocalFileStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "complice-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Saves_and_reads_back_a_file()
    {
        var store = new LocalFileStore(_root);
        await store.SaveAsync("tenants/t1/hello.txt", new MemoryStream(Encoding.UTF8.GetBytes("bonjour")), "text/plain");

        Assert.True(await store.ExistsAsync("tenants/t1/hello.txt"));
        await using var stream = await store.OpenReadAsync("tenants/t1/hello.txt");
        Assert.NotNull(stream);
        using var reader = new StreamReader(stream!);
        Assert.Equal("bonjour", await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task Deletes_one_file_and_ignores_a_missing_one()   // roadmap #33: a replaced logo
    {
        var store = new LocalFileStore(_root);
        await store.SaveAsync("tenants/t1/logo/a.png", new MemoryStream([1, 2, 3]), "image/png");
        await store.SaveAsync("tenants/t1/logo/b.png", new MemoryStream([4, 5, 6]), "image/png");

        await store.DeleteAsync("tenants/t1/logo/a.png");
        await store.DeleteAsync("tenants/t1/logo/a.png");

        Assert.False(await store.ExistsAsync("tenants/t1/logo/a.png"));
        Assert.True(await store.ExistsAsync("tenants/t1/logo/b.png"));
    }

    [Fact]
    public async Task Returns_null_for_a_missing_file()
    {
        var store = new LocalFileStore(_root);
        Assert.Null(await store.OpenReadAsync("tenants/t1/missing.txt"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}

public class JurisdictionResolverTests
{
    private static JurisdictionResolver Resolver(bool allowOverride) => new(new JurisdictionOptions
    {
        Default = "ON",
        Hosts = new(StringComparer.OrdinalIgnoreCase) { ["compliceontario.ca"] = "ON", ["complicequebec.ca"] = "QC" },
        AllowQueryOverride = allowOverride,
    });

    [Fact]
    public void Picks_the_province_from_the_host() => Assert.Equal("QC", Resolver(false).Resolve("complicequebec.ca"));

    [Fact]
    public void Falls_back_to_the_default_for_unknown_hosts() => Assert.Equal("ON", Resolver(false).Resolve("example.com"));

    [Fact]
    public void Ignores_the_query_override_unless_allowed() => Assert.Equal("ON", Resolver(false).Resolve("compliceontario.ca", "QC"));

    [Fact]
    public void Uses_the_query_override_when_allowed() => Assert.Equal("QC", Resolver(true).Resolve("localhost", "qc"));
}
