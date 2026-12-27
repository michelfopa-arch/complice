using System.Globalization;
using System.Net;
using System.Text;
using Complice.Core.Reminders;
using Complice.Web.Localization;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Reminders;

/// <summary>Builds the weekly reminder email in the recipient's language, with links back to the app.</summary>
public static class ReminderEmailText
{
    public static (string Subject, string Html, string Text) Build(
        IStringLocalizer<SharedResource> t, string language, string businessName, string jurisdictionCode, ReminderDigest digest, string baseUrl,
        string? unsubscribeUrl = null)
    {
        var brand = Complice.Core.Email.EmailBrand.Color(jurisdictionCode);
        var (culture, uiCulture) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Cultures.ToCultureInfo(language);
        try
        {
            var app = $"{baseUrl.TrimEnd('/')}/{language}/app";
            var sections = new List<(string Title, List<(string Text, string Link)> Items)>();

            void Add(string titleKey, IEnumerable<(string Text, string Link)> items)
            {
                var list = items.ToList();
                if (list.Count > 0) sections.Add((t[titleKey], list));
            }

            Add("ReminderDeadlines", digest.Deadlines.Select(o =>
                (t[DateOnly.FromDateTime(o.DueOn!.Value) < OntarioClock.Today ? "ReminderDeadlinePassedItem" : "ReminderDeadlineItem",
                    o.Title(language), o.DueOn.Value.ToLongText()].Value, $"{app}/obligation/{o.ObligationCode}")));
            Add("ReminderOverdue", digest.Overdue.Select(o =>
                (t["ReminderOverdueItem", o.Title(language), o.NextReviewOn?.ToLongText() ?? ""].Value, $"{app}/obligation/{o.ObligationCode}")));
            Add("ReminderUpcoming", digest.Upcoming.Select(o =>
                (t["ReminderUpcomingItem", o.Title(language), o.NextReviewOn!.Value.ToLongText()].Value, $"{app}/obligation/{o.ObligationCode}")));
            // Roadmap item 108: the reviews the owner chose for their own policies (their choice, not a legal requirement).
            Add("ReminderOwnReviews", digest.OwnReviews.Select(p =>
                (t[p.IsReviewDue(OntarioClock.Today) ? "ReminderOwnReviewDueItem" : "ReminderOwnReviewItem", p.Title(language), p.NextReviewOn!.Value.ToLongText()].Value,
                    $"{app}/ownpolicy/{p.OwnPolicyId}")));
            Add("ReminderChanged", digest.Changed.Select(o =>
                (t["ReminderChangedItem", o.Title(language)].Value, $"{app}/obligation/{o.ObligationCode}")));
            Add("ReminderNewVersions", digest.Outdated.Select(p =>
                (t["ReminderNewVersionItem", p.Title(language), p.VersionLabel].Value, $"{app}/policyupdate/{p.TemplateCode}")));
            Add("ReminderUnsigned", UnsignedPeople(t, digest, app));
            Add("ReminderTraining", digest.Training.Select(c =>
                (t["ReminderTrainingItem", c.Title(language), TrainingCounts(t, c.Expired, c.Missing, c.ExpiringSoon)].Value, $"{app}/training")));
            Add("ReminderNewHires", digest.NewHires.Select(h =>
                (t[h.DueOn < OntarioClock.Today ? "ReminderNewHireLateItem" : "ReminderNewHireItem",
                    h.FullName, t["NewHireStep_" + h.StepCode].Value, h.DueOn.ToLongText()].Value, $"{app}/employee/{h.EmployeeId}")));
            // QA pre-pilot m-06: subcontractor documents expired or ending within 30 days, as on the dashboard.
            Add("ReminderSubcontractors", digest.SubcontractorDocs.Select(d =>
                (t[d.Expired ? "ReminderSubDocExpiredItem" : "ReminderSubDocItem",
                    d.ContractorName, SubcontractorReminderText.DocName(t, d.DocTypeCode, d.Label), d.ExpiresOn.ToLongText()].Value, $"{app}/subcontractors")));
            Add("ReminderComplaints", digest.Complaints.Where(c => c.NextDueOn is not null).Select(c =>
                (t[(c.IsLate(OntarioClock.Today) ? "ReminderComplaintLate_" : "ReminderComplaint_") + c.NextStep, c.Reference, c.NextDueOn!.Value.ToLongText()].Value,
                    $"{app}/complaints")));
            Add("ReminderPrivacyRequests", digest.PrivacyRequests.Select(r =>
                (t[r.IsLate(OntarioClock.Today) ? "ReminderPrivacyRequestLate" : "ReminderPrivacyRequestItem", r.Reference, r.DueOn.ToLongText()].Value,
                    $"{app}/privacyrequests")));
            Add("ReminderPosters", digest.PostersMissing > 0
                ? [(t["ReminderPostersItem", digest.PostersMissing].Value, $"{app}/posters")]
                : Array.Empty<(string, string)>());

            var subject = t["ReminderSubject", businessName].Value;
            var intro = t["ReminderIntro", businessName].Value;
            var missing = digest.MissingCount > 0 ? t["ReminderMissing", digest.MissingCount].Value : null;
            var button = t["ReminderButton"].Value;
            var footer = t["ReminderFooter", businessName].Value;
            var stop = t["ReminderStop"].Value;
            var manage = t["ReminderManage"].Value;
            var account = $"{app}/account#emails";

            var text = new StringBuilder().Append(intro).Append("\n\n");
            foreach (var (title, items) in sections)
            {
                text.Append(title).Append('\n');
                foreach (var (item, link) in items) text.Append("- ").Append(item).Append("\n  ").Append(link).Append('\n');
                text.Append('\n');
            }
            if (missing is not null) text.Append(missing).Append("\n\n");
            text.Append(button).Append(Cultures.Colon(language)).Append(app).Append("\n\n").Append(footer).Append('\n');
            if (unsubscribeUrl is not null) text.Append(stop).Append(Cultures.Colon(language)).Append(unsubscribeUrl).Append('\n');
            text.Append(manage).Append(Cultures.Colon(language)).Append(account).Append('\n');

            var html = new StringBuilder()
                .Append("<div style='font-family:Segoe UI,Arial,sans-serif;color:#1d2a33;max-width:560px'>")
                .Append("<p>").Append(Encode(intro)).Append("</p>");
            foreach (var (title, items) in sections)
            {
                html.Append("<h3 style='font-size:15px;margin:18px 0 6px'>").Append(Encode(title)).Append("</h3><ul style='padding-left:18px;margin:0'>");
                foreach (var (item, link) in items)
                {
                    html.Append("<li style='margin-bottom:4px'><a style='color:").Append(brand).Append("' href='").Append(Encode(link)).Append("'>")
                        .Append(Encode(item)).Append("</a></li>");
                }
                html.Append("</ul>");
            }
            if (missing is not null) html.Append("<p style='margin-top:18px'>").Append(Encode(missing)).Append("</p>");
            html.Append("<p style='margin-top:18px'><a href='").Append(Encode(app))
                .Append("' style='display:inline-block;background:").Append(brand).Append(";color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none'>")
                .Append(Encode(button)).Append("</a></p>")
                .Append("<p style='color:#5d6b75;font-size:13px'>").Append(Encode(footer)).Append("<br>");
            if (unsubscribeUrl is not null)
                html.Append("<a style='color:#5d6b75' href='").Append(Encode(unsubscribeUrl)).Append("'>").Append(Encode(stop)).Append("</a> · ");
            html.Append("<a style='color:#5d6b75' href='").Append(Encode(account)).Append("'>").Append(Encode(manage)).Append("</a></p></div>");

            return (subject, html.ToString(), text.ToString());
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, uiCulture);
        }
    }

    /// <summary>
    /// Roadmap #87, slice G: one line per person ("Dana Côté: 3 policies to sign (link sent 10 December 2026, reminded
    /// 13 December 2026)"), at most <see cref="ReminderDigest.PeopleShown"/>, then one link to "Signatures by person",
    /// where the owner reminds them. The email never acts by itself: the page has the confirm button.
    /// </summary>
    public static IEnumerable<(string Text, string Link)> UnsignedPeople(
        IStringLocalizer<SharedResource> t, ReminderDigest digest, string app)
    {
        if (digest.UnsignedPeople.Count == 0) yield break;
        var page = $"{app}/signatures";
        foreach (var person in digest.PeopleNamed)
        {
            var when = new List<string>();
            if (person.LinkSentUtc is { } sent) when.Add(t["ReminderPersonLinkSent", OntarioClock.FromUtc(sent).ToLongText()].Value);
            if (person.RemindedUtc is { } reminded) when.Add(t["ReminderPersonReminded", OntarioClock.FromUtc(reminded).ToLongText()].Value);
            var line = t["ReminderPersonItem", person.FullName, person.Policies].Value;
            if (when.Count > 0) line += " (" + string.Join(", ", when) + ")";
            yield return (line, $"{page}#person-{person.EmployeeId}");
        }
        var more = digest.PeopleNotNamed;
        yield return (more > 0 ? t["ReminderPeopleMore", more].Value : t["ReminderPeopleSee"].Value, page);
    }

    /// <summary>"1 expired, 2 missing": only the counts that are not zero, as on the training page.</summary>
    public static string TrainingCounts(IStringLocalizer<SharedResource> t, int expired, int missing, int expiringSoon) =>
        string.Join(", ", new[]
        {
            expired > 0 ? t["TrainingExpiredCount", expired].Value : null,
            missing > 0 ? t["TrainingMissingCount", missing].Value : null,
            expiringSoon > 0 ? t["TrainingExpiringCount", expiringSoon].Value : null,
        }.OfType<string>());

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
