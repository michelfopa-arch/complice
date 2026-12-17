using Complice.Core.Policies;

namespace Complice.Tests;

/// <summary>Answers to translate: one box per language, and each version of the policy reads its own language.</summary>
public class BilingualAnswerTests
{
    private static readonly TemplateField Title = new("signed_by_title", 20, "Their job title", "Son poste", null, null, true, 100, null, IsTranslatable: true);
    private static readonly TemplateField Name = new("signed_by_name", 10, "Signed by", "Signé par", null, null, true, 100, null);

    private static Dictionary<string, string?> Answers(params (string Key, string? Value)[] answers) =>
        answers.ToDictionary(a => a.Key, a => a.Value);

    [Fact]
    public void Each_language_reads_its_own_answer()
    {
        var values = Answers(("signed_by_title:en", "Owner"), ("signed_by_title:fr", "Propriétaire"), ("signed_by_name", "Sophie"));

        Assert.Equal("Owner", PolicyValues.ForCulture(values, "en")["signed_by_title"]);
        Assert.Equal("Propriétaire", PolicyValues.ForCulture(values, "fr")["signed_by_title"]);
        Assert.Equal("Sophie", PolicyValues.ForCulture(values, "fr")["signed_by_name"]);
    }

    [Fact]
    public void A_missing_translation_shows_the_other_language()
    {
        var values = Answers(("signed_by_title:en", "Owner"), ("signed_by_title:fr", " "));

        // QA pre-pilot m-04: a person's title is the exception: the French text says « responsable », not "de Owner".
        Assert.Equal(PolicyValues.FrenchTitleFallback, PolicyValues.Answer(values, "signed_by_title", "fr"));
        Assert.Equal("Owner", PolicyValues.Answer(Answers(("workplace:en", "Owner")), "workplace", "fr"));
        Assert.True(PolicyValues.HasAnswer(values, "signed_by_title"));
        Assert.Equal([Title], PolicyValues.Untranslated([Title, Name], values, "fr"));
        Assert.Empty(PolicyValues.Untranslated([Title, Name], values, "en"));
    }

    [Fact]
    public void Answers_saved_before_the_two_boxes_still_show_in_both_languages()
    {
        var values = Answers(("signed_by_title", "Owner"));

        Assert.Equal("Owner", PolicyValues.ForCulture(values, "en")["signed_by_title"]);
        Assert.Equal("Owner", PolicyValues.ForCulture(values, "fr")["signed_by_title"]);
        Assert.Equal(values, PolicyValues.ForCulture(values, "fr"));  // nothing else changes, so earlier signatures still match
    }

    [Fact]
    public void The_form_has_one_box_per_language_only_for_words_to_translate()
    {
        var form = Answers(("signed_by_title:en", " Owner "), ("signed_by_title:fr", ""), ("signed_by_name", "Sophie"));

        Assert.Equal(
            [KeyValuePair.Create("signed_by_title:en", "Owner"), KeyValuePair.Create("signed_by_title:fr", "")],
            PolicyValues.FromForm(Title, form));
        Assert.Equal([KeyValuePair.Create("signed_by_name", "Sophie")], PolicyValues.FromForm(Name, form));
    }

    [Fact]
    public void An_earlier_single_answer_goes_in_the_box_of_the_page_language()
    {
        var earlier = Answers(("signed_by_title", "Propriétaire"));

        var boxes = PolicyValues.ToForm(Title, earlier, "fr").ToDictionary();

        Assert.Equal("Propriétaire", boxes["signed_by_title:fr"]);
        Assert.Null(boxes["signed_by_title:en"]);

        var both = PolicyValues.ToForm(Title, Answers(("signed_by_title:en", "Owner"), ("signed_by_title:fr", "Propriétaire")), "en").ToDictionary();
        Assert.Equal(("Owner", "Propriétaire"), (both["signed_by_title:en"], both["signed_by_title:fr"]));
    }

    [Fact]
    public void A_newer_version_keeps_the_answers_in_both_languages()
    {
        var version = new TemplateVersion { Fields = [Name, Title] };
        var plan = PolicyUpdate.Plan(version, version,
            Answers(("signed_by_name", "Sophie"), ("signed_by_title:en", "Owner"), ("signed_by_title:fr", "Propriétaire")));

        Assert.Equal("Owner", plan.Values["signed_by_title:en"]);
        Assert.Equal("Propriétaire", plan.Values["signed_by_title:fr"]);
        Assert.Empty(plan.MissingFields);

        var onlyFrench = PolicyUpdate.Plan(version, version, Answers(("signed_by_name", "Sophie"), ("signed_by_title:fr", "Propriétaire")));
        Assert.Empty(onlyFrench.MissingFields);  // one language is enough
    }
}
