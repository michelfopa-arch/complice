using System.Xml.Linq;

namespace Complice.Tests;

/// <summary>
/// Sally's simplification review before the pilots (docs/design/simplify-2026-12-16.md): the bugs B1 to B8 and the
/// ranked changes that live in the pages and their texts.
/// </summary>
public class SimplifyTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Complice.slnx"))) dir = dir.Parent;
        return dir!.FullName;
    }

    private static string Web(params string[] parts) => File.ReadAllText(Path.Combine([Root(), "src", "Complice.Web", .. parts]));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(Root(), "src", "Complice.Web", "Resources", file)).Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? "");

    private static readonly Dictionary<string, string> English = Texts("SharedResource.resx");
    private static readonly Dictionary<string, string> French = Texts("SharedResource.fr.resx");

    /// <summary>B1: Razor writes a data-* attribute even when its value is null, so a conditional marker must go
    /// through the scroll-on-load / focus-on-load tag helper; otherwise every element is marked and the sign page
    /// opens at the quiz.</summary>
    [Fact]
    public void B1_no_page_writes_an_on_load_marker_with_a_null_value()
    {
        var pages = Directory.GetFiles(Path.Combine(Root(), "src", "Complice.Web", "Pages"), "*.cshtml", SearchOption.AllDirectories);
        var pattern = new System.Text.RegularExpressions.Regex("data-[a-z-]+-on-load=\"@");
        foreach (var page in pages) Assert.False(pattern.IsMatch(File.ReadAllText(page)), Path.GetFileName(page));
        var sign = Web("Pages", "Sign.cshtml");
        Assert.Contains("id=\"quiz\" scroll-on-load=\"@(Model.FocusOn == \"quiz\")\"", sign);
        var helper = Web("TagHelpers", "OnLoadTagHelper.cs");
        Assert.Contains("if (ScrollOnLoad)", helper);
        Assert.Contains("if (FocusOnLoad)", helper);
    }

    /// <summary>B2: every section a quiz hint points to ("See "X"" / « Voir « X » ») is a heading of the newest
    /// version of that policy, in the same language.</summary>
    [Theory]
    [InlineData("PolicyQuestionsOntario.sql", "")]
    [InlineData("PolicyQuestionsQuebec.sql", "qc-")]
    public void B2_quiz_hints_point_to_headings_of_the_newest_policy_version(string seed, string prefix)
    {
        var database = Path.Combine(Root(), "src", "Complice.Database");
        var folders = Directory.GetDirectories(Path.Combine(database, "LawChanges"))
            .Select(path => (path, match: System.Text.RegularExpressions.Regex.Match(Path.GetFileName(path), @"^\d{4}-\d{2}-\d{2}-template-(.+)-(\d{4})\.(\d+)$")))
            .Where(f => f.match.Success)
            .ToList();
        string Newest(string code, string language)
        {
            var folder = folders.Where(f => f.match.Groups[1].Value == prefix + code)
                .OrderBy(f => int.Parse(f.match.Groups[2].Value)).ThenBy(f => int.Parse(f.match.Groups[3].Value)).Last().path;
            return File.ReadAllText(Path.Combine(folder, $"body.{language}.md"));
        }
        static HashSet<string> Headings(string body) =>
            body.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.StartsWith('#')).Select(l => l.TrimStart('#').Trim()).ToHashSet();

        var code = "";
        var checkedHints = 0;
        foreach (var raw in File.ReadAllLines(Path.Combine(database, "Seed", seed)))
        {
            var line = raw.Trim().Replace("''", "'");
            var start = System.Text.RegularExpressions.Regex.Match(line, @"^\('([a-z_]+)', '[a-z_]+', \d+,$");
            if (start.Success) { code = start.Groups[1].Value; continue; }
            if (line.StartsWith("N'See ", StringComparison.Ordinal))
            {
                var hint = line[..line.IndexOf(':')];
                foreach (System.Text.RegularExpressions.Match quoted in System.Text.RegularExpressions.Regex.Matches(hint, "\"([^\"]+)\""))
                {
                    Assert.Contains(quoted.Groups[1].Value, Headings(Newest(code, "en")));
                    checkedHints++;
                }
            }
            else if (line.StartsWith("N'Voir ", StringComparison.Ordinal))
            {
                var hint = line[..line.IndexOf(" :", StringComparison.Ordinal)];
                foreach (System.Text.RegularExpressions.Match quoted in System.Text.RegularExpressions.Regex.Matches(hint, "« (.+?) »"))
                {
                    Assert.Contains(quoted.Groups[1].Value, Headings(Newest(code, "fr")));
                    checkedHints++;
                }
            }
        }
        Assert.True(checkedHints >= 8, $"{checkedHints} hints checked");
    }

    /// <summary>B3: a link with one policy says "See your policy", not "See the 1 policies".</summary>
    [Fact]
    public void B3_one_policy_is_not_counted_in_the_plural()
    {
        Assert.Contains("all.Count == 1 ? T[\"SignListTitleOne\"] : T[\"SignListTitle\", all.Count]", Web("Pages", "Sign.cshtml"));
        Assert.Equal("See your policy", English["SignListTitleOne"]);
        Assert.Equal("Voir votre politique", French["SignListTitleOne"]);
    }

    /// <summary>B4: once a policy is adopted, the signatures tile says nobody is there to sign, not "No policy adopted yet".</summary>
    [Fact]
    public void B4_the_signatures_tile_knows_a_policy_is_adopted()
    {
        var page = Web("Pages", "App", "Index.cshtml");
        Assert.True(page.IndexOf("Model.AdoptedPolicies > 0", StringComparison.Ordinal) < page.IndexOf("T[\"SignaturesKpiNone\"]", StringComparison.Ordinal));
        Assert.Contains("T[\"SignaturesKpiNoStaff\"]", page);
        // Quality round 7: the policies in force (templates adopted and own policies), not every template of the province.
        Assert.Contains("AdoptedPolicies = adopted.Count(p => p.AdoptedPolicyId is not null) + own.Count;", Web("Pages", "App", "Index.cshtml.cs"));
        Assert.Equal("No employees yet", English["SignaturesKpiNoStaff"]);
    }

    /// <summary>B5: the subcontractors note does not point to links "above" that an empty page does not show.</summary>
    [Fact]
    public void B5_the_subcontractors_note_points_to_each_document_link()
    {
        Assert.DoesNotContain("above", English["SubToolsNote"]);
        Assert.DoesNotContain("ci-dessus", French["SubToolsNote"]);
        Assert.Contains("linked with each document", English["SubToolsNote"]);
        Assert.Contains("exige : consultez", French["SubToolsNote"]);
    }

    /// <summary>Change 2 (and B8): no "This person is" radios; the first day tells who is a new hire, with one hint.</summary>
    [Fact]
    public void Change2_the_first_day_alone_tells_who_is_a_new_hire()
    {
        var fields = Web("Pages", "App", "_EmployeeFields.cshtml");
        Assert.DoesNotContain("name=\"Hire\"", fields);
        Assert.DoesNotContain("data-hire-hint", fields);
        Assert.DoesNotContain("data-hire-choice", Web("wwwroot", "js", "page.js"));
        Assert.DoesNotContain("HireKindLegend", English.Keys);
        Assert.DoesNotContain("StartedOnExistingHint", French.Keys);
        Assert.Equal("Tells us who is a new hire. An approximate date is fine.", English["StartedOnHint"]);
        Assert.Equal("Indique qui est une nouvelle embauche. Une date approximative suffit.", French["StartedOnHint"]);
        var model = Web("Pages", "App", "Employees.cshtml.cs");
        Assert.DoesNotContain("HireKindRequired", model);
        Assert.DoesNotContain("addedAsNewHire: isNewHire", model);   // null: NewHireData.IsNewHire applies the same 30-day rule
    }

    /// <summary>Change 3 and B6: one send for everyone, "Send for signature"; for a new hire it is the pack email and it
    /// records the pack as sent, so the owner's side no longer says "pack not sent" after it. The second send path is gone.</summary>
    [Fact]
    public void Change3_the_new_hire_pack_is_sent_by_send_for_signature()
    {
        Assert.False(File.Exists(Path.Combine(Root(), "src", "Complice.Database", "tenant", "Procedures", "NewHirePack_Send.sql")));
        var person = Web("Pages", "App", "Employee.cshtml");
        Assert.DoesNotContain("SendPack", person);
        Assert.DoesNotContain("SendPack", Web("Pages", "App", "Employee.cshtml.cs"));
        Assert.Contains("data-send-for-signature", person);
        var added = Web("Pages", "App", "Employees.cshtml");
        Assert.DoesNotContain("handler=SendPack", added);
        Assert.Contains("asp-page=\"/App/Signatures\" asp-route-culture=\"@culture\" asp-fragment=\"person-@added.Id\"", added);
        var requests = Web("Signing", "SigningRequests.cs");
        Assert.Contains("NewHirePackEmail.Build(", requests);
        Assert.Contains("kind == SigningEmailKind.Request", requests);
        var send = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "tenant", "Procedures", "SigningBundle_Send.sql"));
        Assert.Contains("WHERE r.[IsPack] = 1", send);
        Assert.DoesNotContain("DashNewHirePackNotSent", Web("Pages", "App", "Index.cshtml"));
        Assert.DoesNotContain("NewHirePackSendTo", English.Keys);
        Assert.Equal("{0} fait partie du personnel comme nouvelle embauche. Aucun courriel n'est encore envoyé : envoyez pour signature pour lui transmettre son lien.", French["EmployeeAddedNewHire"]);   // LR2-03
    }

    /// <summary>B6: once the person opened the poster from their link (their list says done), the owner's side says so and
    /// asks how it was given, instead of a due date.</summary>
    [Fact]
    public void B6_an_opened_poster_reads_as_to_record_on_the_owner_side()
    {
        Assert.Contains("T[\"DashNewHirePosterOpened\"", Web("Pages", "App", "Index.cshtml"));
        Assert.Contains("T[\"NewHirePosterOpenedToRecord\"", Web("Pages", "App", "Employee.cshtml"));
    }

    /// <summary>Change 4: while the checklist shows, the dashboard drops the binder, complaint kit, Law 25 and reminder cards
    /// (unless something needs attention) and folds the obligations to the titles to do; the notice and sources stay.</summary>
    [Fact]
    public void Change4_the_dashboard_is_the_checklist_during_setup()
    {
        var page = Web("Pages", "App", "Index.cshtml");
        Assert.Contains("var setup = Model.Checklist is { IsVisible: true };", page);
        Assert.Contains("@if (!setup || Model.OpenComplaints.Count > 0)", page);
        Assert.Contains("(!setup || Model.IncidentsToHandle > 0)", page);
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(page, @"@if \(!setup\)").Count);   // tiles (quality round 1), binder, reminders
        Assert.Contains("data-obligations-to-do", page);
        Assert.Contains("<partial name=\"_ObligationWhy\" model=\"obligation\" />", page);   // the sources, one tap away
        Assert.Contains("Information, not legal advice.", English["ObligationsIntro"]);
    }

    /// <summary>Change 5: on a phone the whole policy folds under "See the whole policy"; the template notice and the
    /// disclaimer stay outside the fold. Change 7: one short line above the form.</summary>
    [Fact]
    public void Change5_and_7_the_policy_form_fits_a_phone()
    {
        var page = Web("Pages", "App", "Policy.cshtml");
        var fold = page.IndexOf("data-fold-on-phone", StringComparison.Ordinal);
        Assert.True(page.IndexOf("_TemplateNotice", StringComparison.Ordinal) < fold);
        Assert.True(page.IndexOf("T[\"PolicyDisclaimer\"]", StringComparison.Ordinal) > page.IndexOf("</details>", StringComparison.Ordinal));
        Assert.Contains("details[data-fold-on-phone=\"true\"]", Web("wwwroot", "js", "page.js"));
        Assert.Equal("Fill in the blanks and adopt.", English["PolicyFormIntro"]);
        Assert.Equal("French and English: one is enough.", English["TranslateHintOnce"]);
        Assert.Equal("Remplissez les espaces et adoptez.", French["PolicyFormIntro"]);
        Assert.Equal("Français et anglais : une langue suffit.", French["TranslateHintOnce"]);
    }

    /// <summary>Change 6: required policies first, "Start here" on the first before any is adopted, and the key people
    /// line only once a policy is adopted.</summary>
    [Fact]
    public void Change6_the_policies_list_says_where_to_start()
    {
        var page = Web("Pages", "App", "Policies.cshtml");
        Assert.Contains("PoliciesModel.Ordered(Model.Policies)", page);   // quality round 7: Core PolicyList.Ordered
        Assert.Contains("@foreach (var policy in ordered)", page);
        Assert.True(page.IndexOf("@if (anyAdopted)", StringComparison.Ordinal) < page.IndexOf("id=\"key-people-link\"", StringComparison.Ordinal));
        Assert.Equal("Commencez ici", French["PolicyStartHere"]);
    }

    /// <summary>Change 8: no "Remind" before a link was emailed, the 24-hour rule said once (above the list since QT18-05), and the
    /// back link goes to the dashboard when the checklist led here.</summary>
    [Fact]
    public void Change8_the_signatures_page_has_no_small_doubts()
    {
        var page = Web("Pages", "App", "Signatures.cshtml");
        Assert.True(page.IndexOf("@if (person.LastEmailedUtc is not null)", StringComparison.Ordinal) < System.Text.RegularExpressions.Regex.Match(page, @"data-remind\s").Index);
        Assert.DoesNotContain("SignaturesByEmailHint", page);
        Assert.DoesNotContain("24", English["SignaturesByPersonIntro"]);
        Assert.Contains("24 hours", English["SignaturesRecentUnchecked"]);   // QT18-05: above the list, no longer under the button
        Assert.Contains("data-back-dashboard", page);
        Assert.Contains("asp-route-from=\"dashboard\"", Web("Pages", "App", "_Checklist.cshtml"));
    }

    /// <summary>Change 9: "How did you hear about Complice?" leaves the set-up for the first adopted policy (optional,
    /// once); every "Why we ask" is folded behind "Why?".</summary>
    [Fact]
    public void Change9_the_setup_questions_are_shorter()
    {
        var setup = Web("Pages", "App", "Business.cshtml");
        Assert.DoesNotContain("HeardFrom", setup);
        Assert.Contains("<summary class=\"text-brand\">@T[\"WhyWeAskLink\"]</summary>", setup);
        Assert.DoesNotContain("HeardFrom", Web("Pages", "App", "Business.cshtml.cs"));
        var adopted = Web("Pages", "App", "PolicyDocument.cshtml");
        Assert.True(adopted.IndexOf("@if (Model.AskHeardFrom)", StringComparison.Ordinal) < adopted.IndexOf("id=\"heard-from\"", StringComparison.Ordinal));
        var procedure = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "tenant", "Procedures", "Tenant_HeardFrom.sql"));
        Assert.Contains("[HeardFrom] IS NULL", procedure);   // once: an answer is never replaced
        Assert.Equal("Pourquoi?", French["WhyWeAskLink"]);
    }

    /// <summary>Change 10: one button opens the poster (or the CNESST page) and continues; no "Done, next step" to refuse.</summary>
    [Fact]
    public void Change10_one_button_opens_the_rights_and_continues()
    {
        var step = Web("Pages", "_SignPackRights.cshtml");
        Assert.DoesNotContain("data-pack-next", step);
        Assert.Contains("data-rights-continue=", step);
        Assert.Contains("a[data-rights-continue]", Web("wwwroot", "js", "page.js"));
        Assert.DoesNotContain("PackRightsDoneNext", English.Keys);
        Assert.Equal("Ouvrir l'affiche, puis continuer", French["PackRightsOpenContinue"]);
    }

    /// <summary>B7: the French count reads without an agreement to get wrong ("0 sur 3 notée comme affichée").</summary>
    [Fact]
    public void B7_the_french_poster_count_has_no_agreement()
    {
        Assert.Equal("Affichage noté\u00a0: {0} sur {1}", French["PostersProgress"]);
        Assert.DoesNotContain("plural", French["PostersProgress"]);
    }

    /// <summary>Change 12: each poster card records itself; no second form with a poster list at the bottom.</summary>
    [Fact]
    public void Change12_each_poster_card_has_its_own_record_form()
    {
        var page = Web("Pages", "App", "Posters.cshtml");
        Assert.DoesNotContain("id=\"record-poster\"", page);
        Assert.DoesNotContain("<select", page);
        Assert.Contains("data-record-poster=\"@code\"", page);
        Assert.Contains("<input type=\"hidden\" name=\"Code\" value=\"@code\" />", page);
        Assert.DoesNotContain("PosterRecordTitle", English.Keys);
    }

    /// <summary>Change 11: the dashboard tile and the menu go to the one Signatures page; "Who has not signed" is its print view.</summary>
    [Fact]
    public void Change11_one_signatures_page_with_a_print_view()
    {
        Assert.DoesNotContain("asp-page=\"/App/Unsigned\"", Web("Pages", "App", "Index.cshtml"));
        Assert.DoesNotContain("asp-page=\"/App/Unsigned\"", Web("Pages", "Shared", "_Layout.cshtml"));
        Assert.Contains("data-print-unsigned", Web("Pages", "App", "Signatures.cshtml"));
        Assert.Equal("Qui n'a pas signé\u00a0: imprimer pour une inspection", French["UnsignedPrintLink"]);
    }

    /// <summary>Change 13: a course's validity is said once, in the list of courses, not again under each course.</summary>
    [Fact]
    public void Change13_training_validity_is_said_once()
    {
        var page = Web("Pages", "App", "Training.cshtml");
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(page, "T\\[\"TrainingValidFor\""));
    }

    /// <summary>Change 14: one terms box above both purchase choices; the buy buttons submit the subscribe form.</summary>
    [Fact]
    public void Change14_one_terms_box_for_both_purchases()
    {
        var page = Web("Pages", "App", "Billing.cshtml");
        Assert.Contains("id=\"purchase\"", page);
        Assert.Contains("form=\"@buyForm\" formaction=\"@buyAction\"", page);
        Assert.Contains("@if (!oneTermsBox)", page);
        Assert.Contains("TermsMissingFor is not null", Web("Pages", "App", "Billing.cshtml.cs"));
    }

    /// <summary>Change 15: the poster block on a new hire's page is the status, the due date, one line with the source
    /// and "Record as given".</summary>
    [Fact]
    public void Change15_the_poster_block_is_short()
    {
        Assert.DoesNotContain("NewHirePosterPath", Web("Pages", "App", "Employee.cshtml"));
        Assert.DoesNotContain("NewHirePosterPathEmail", English.Keys);
        Assert.DoesNotContain("Ontario's guide", English["NewHireStepHint_esa_poster"]);
        Assert.Contains("s. 2(5) and (7)", English["NewHireStepHint_esa_poster"]);
        Assert.Equal("Record as given:", English["NewHirePosterRecordHow"]);
    }

    /// <summary>Change 16 and 17, and the shorter wording table.</summary>
    [Fact]
    public void Changes16_17_and_the_shorter_wording()
    {
        Assert.DoesNotContain("LegalInfoOnly", English.Keys);
        Assert.DoesNotContain("from the menu", English["AccountSessionsHelp"]);
        Assert.StartsWith("Essai gratuit\u00a0: {0}", French["BillingTrial"]);
        Assert.Equal("Once a week at most: what is due and who has not signed.", English["RemindersHint"]);
        Assert.Equal("Fill in, review and adopt. Adopting marks the obligation done.", English["PoliciesIntro"]);
        Assert.Equal("Policy adopted. Post it where workers can see it.", English["PolicyAdoptedMessage"] + " " + English["PostReminder"]);
        Assert.Equal("{0} questions rapides. Vous pouvez réessayer.", French["SignQuizIntro"]);
        Assert.Contains("T[\"SignQuizIntro\", Model.Questions.Count]", Web("Pages", "Sign.cshtml"));
        var questions = File.ReadAllText(Path.Combine(Root(), "src", "Complice.Database", "Seed", "ReferenceData.sql"));
        Assert.Contains("Count full-time, part-time and seasonal staff. Near a threshold, check the rule''s source.", questions);
    }
}
