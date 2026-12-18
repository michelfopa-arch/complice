using Complice.Core.Employees;

namespace Complice.Tests;

/// <summary>
/// Quality round 9, from the timed test of 2026-12-18 (QT18-01): "Send for signature" in the message after adding someone
/// emailed the last person added only. It emails the person added and everyone else still waiting; someone emailed in the
/// last 24 hours with nothing new to sign is left out, and so is anyone without an address. The browser path "Quality
/// round 9: ..." runs it for real.
/// </summary>
public class QualityRound9SendTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 15, 0, 0, DateTimeKind.Utc);

    private static PersonToSign Person(int id, string? email, DateTime? emailed = null, DateTime? newestPolicy = null) =>
        new(id, $"Person {id}", email, "en", 1, emailed, null, emailed, 0, null) { NewestPolicyUtc = newestPolicy };

    private static int[] Ids(int added, params PersonToSign[] people) =>
        [.. PersonToSign.StillWaiting(people, added, Now, 24).Select(p => p.EmployeeId)];

    [Fact]
    public void Everyone_still_waiting_is_sent_with_the_person_added_first() =>
        Assert.Equal([3, 1, 2], Ids(3, Person(1, "a@x.ca"), Person(2, "b@x.ca"), Person(3, "c@x.ca")));

    [Fact]
    public void Someone_without_an_address_or_emailed_today_is_left_out() =>
        Assert.Equal([4], Ids(4, Person(1, null), Person(2, "b@x.ca", Now.AddHours(-2), Now.AddDays(-3)), Person(4, "d@x.ca")));

    [Fact]
    public void Someone_emailed_over_a_day_ago_or_with_a_new_policy_since_is_sent() =>
        Assert.Equal([4, 1, 2], Ids(4, Person(1, "a@x.ca", Now.AddHours(-30), Now.AddDays(-3)),
            Person(2, "b@x.ca", Now.AddHours(-2), Now.AddHours(-1)), Person(4, "d@x.ca")));
}
