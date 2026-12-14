using System.Globalization;
using System.Xml.Linq;
using Complice.Core.Text;

namespace Complice.Tests;

/// <summary>QA-011 and QA-014: interface texts write real plurals and never end a sentence with "..".</summary>
public class TextFormatTests
{
    private static readonly CultureInfo En = new("en-CA");
    private static readonly CultureInfo Fr = new("fr-CA");

    private static string Format(string format, CultureInfo language, params object?[] arguments) =>
        TextFormat.Format(format, arguments, language, language);

    [Theory]
    [InlineData(0, "Free trial: 0 days left", "Essai gratuit : 0 jour restant")]
    [InlineData(1, "Free trial: 1 day left", "Essai gratuit : 1 jour restant")]
    [InlineData(14, "Free trial: 14 days left", "Essai gratuit : 14 jours restants")]
    public void Counts_take_the_singular_or_the_plural_of_each_language(int days, string english, string french)
    {
        Assert.Equal(english, Format("Free trial: {0} {0:plural:day|days} left", En, days));
        Assert.Equal(french, Format("Essai gratuit : {0} {0:plural:jour restant|jours restants}", Fr, days));
    }

    [Fact]
    public void A_count_written_as_text_or_with_decimals_works_too()
    {
        Assert.Equal("1.5 weeks", Format("{0} {0:plural:week|weeks}", En, "1.5"));
        Assert.Equal("1,5 semaine", Format("{0} {0:plural:semaine|semaines}", Fr, "1,5"));
        Assert.Equal("2 years and 1 month.", Format("{0} {0:plural:year|years} and {1} {1:plural:month|months}.", En, 2, 1));
        Assert.Equal("3,5", Format("{0:0.0}", Fr, 3.5m));
    }

    [Theory]
    [InlineData("Boulangerie Côté & Fils inc.", "Sent by Complice for Boulangerie Côté & Fils inc.")]
    [InlineData("Maple & Thyme Bistro Ltd.", "Sent by Complice for Maple & Thyme Bistro Ltd.")]
    [InlineData("Café Soleil", "Sent by Complice for Café Soleil.")]
    public void A_name_ending_with_a_period_does_not_double_it(string business, string expected) =>
        Assert.Equal(expected, Format("Sent by Complice for {0}.", En, business));

    [Fact]
    public void A_period_is_kept_where_the_name_does_not_end_the_sentence()
    {
        Assert.Equal("You get this because Acme Ltd. started a trial.", Format("You get this because {0} started a trial.", En, "Acme Ltd."));
        Assert.Equal("Wait...", Format("{0}.", En, "Wait..."));
    }

    private static Dictionary<string, string> Texts(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return XDocument.Load(Path.Combine(dir!.FullName, "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");
    }

    [Theory]
    [InlineData("SharedResource.resx")]
    [InlineData("SharedResource.fr.resx")]
    public void No_text_writes_a_plural_in_brackets(string file)
    {
        var bracketed = Texts(file).Where(kv => System.Text.RegularExpressions.Regex.IsMatch(kv.Value, @"\w\((s|e|es|x)\)")).Select(kv => kv.Key).ToList();
        Assert.True(bracketed.Count == 0, $"Use {{0:plural:one|many}} instead of (s) in {file}: {string.Join(", ", bracketed)}");
    }

    [Theory]
    [InlineData("SharedResource.resx")]
    [InlineData("SharedResource.fr.resx")]
    public void Every_text_still_formats(string file)
    {
        var language = file.Contains(".fr.") ? Fr : En;
        var arguments = Enumerable.Range(0, 6).Select(i => (object?)(i + 1)).ToArray();
        foreach (var (key, value) in Texts(file).Where(kv => kv.Value.Contains("{0")))
        {
            var ex = Record.Exception(() => Format(value, language, arguments));
            Assert.True(ex is null, $"{key} in {file} does not format: {ex?.Message}");
        }
    }
}
