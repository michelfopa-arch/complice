using Complice.Core.Auth;
using Complice.Core.Billing;
using Complice.Core.Data;
using Complice.Core.Employees;
using Complice.Core.Policies;
using Complice.Core.Tenants;
using Dapper;

namespace Complice.Tests;

/// <summary>Trial, free plan limits and the Stripe mirror (AD-10), for a new test business each time.</summary>
public class BillingTests : IAsyncLifetime
{
    private static readonly SqlConnectionFactory Connections = new(
        Environment.GetEnvironmentVariable("COMPLICE_TEST_DB")
        ?? @"Server=.\SQLEXPRESS;Database=Complice;Trusted_Connection=True;TrustServerCertificate=True");

    private static readonly DateOnly Today = DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")));

    private readonly BillingData _billing = new(Connections);
    private readonly PolicyData _policies = new(Connections);
    private readonly EmployeeData _employees = new(Connections);
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private int _userId;
    private int _tenantId;

    public async Task InitializeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        _userId = await connection.QuerySingleAsync<int>(
            "INSERT INTO auth.AppUser (Email) OUTPUT inserted.UserId VALUES (@Email)", new { Email = $"owner-{_suffix}@test.complice.local" });
        _tenantId = (await new BusinessData(Connections).CreateAsync(_userId, "ON", "Billing Test", "en", new Dictionary<string, string>
        {
            ["all_in_province"] = "yes", ["headcount"] = "n25_49", ["sector"] = "retail",
            ["unionized"] = "no", ["ai_hiring"] = "no", ["vehicles_equipment"] = "no", ["subcontractors"] = "no",
        })).User!.TenantId!.Value;
    }

    public async Task DisposeAsync()
    {
        await using var connection = await Connections.OpenAsync();
        await connection.ExecuteAsync("""
            DELETE FROM billing.StripeEvent WHERE TenantId = @TenantId OR EventId LIKE @Events;
            DECLARE @outbox TABLE (Id INT); INSERT @outbox SELECT EmailOutboxId FROM ops.EmailOutbox WHERE ToAddress LIKE @Emails; DELETE FROM ops.EmailOutbox WHERE EmailOutboxId IN (SELECT Id FROM @outbox);
            DELETE FROM auth.SigningToken WHERE TenantId = @TenantId;
            UPDATE auth.AppUser SET TenantId = NULL WHERE UserId = @UserId;
            EXEC sp_set_session_context N'TenantId', @TenantId;
            DELETE FROM tenant.ActivityLog WHERE TenantId = @TenantId;
            DELETE FROM ops.ProofChainHead WHERE TenantId = @TenantId;
            DELETE FROM billing.PolicyPurchase WHERE TenantId = @TenantId;
            DELETE FROM billing.Subscription WHERE TenantId = @TenantId;
            DELETE FROM tenant.Employee WHERE TenantId = @TenantId;
            DELETE FROM tenant.AdoptedPolicy WHERE TenantId = @TenantId;
            DELETE FROM tenant.ObligationEvidence WHERE TenantId = @TenantId;
            DELETE FROM tenant.TenantProfileAnswer WHERE TenantId = @TenantId;
            DELETE FROM tenant.Tenant WHERE TenantId = @TenantId;
            DELETE FROM auth.AppUser WHERE UserId = @UserId;
            """, new { UserId = _userId, TenantId = _tenantId, Events = $"evt_{_suffix}%", Emails = $"%-{_suffix}@test.complice.local" });
    }

    /// <summary>Moves the business's creation date back, as if it had signed up that many days ago.</summary>
    private async Task AgeAsync(int days)
    {
        await using var connection = await Connections.OpenForTenantAsync(_tenantId);
        await connection.ExecuteAsync("UPDATE tenant.Tenant SET CreatedUtc = DATEADD(DAY, -@Days, SYSUTCDATETIME()) WHERE TenantId = @TenantId",
            new { Days = days, TenantId = _tenantId });
    }

    private async Task<AdoptResult> AdoptAsync(string templateCode)
    {
        var template = (await _policies.GetVersionAsync("ON", templateCode))!;
        return await _policies.AdoptAsync(_tenantId, _userId, template.TemplateVersionId,
            template.Fields.ToDictionary(f => f.FieldCode, f => "x"), Today);
    }

    private StripeSubscriptionEvent Event(string id, DateTime created, string status, string customer = "cus_test", string? plan = Plans.Plus) =>
        new($"evt_{_suffix}_{id}", "customer.subscription.updated", created, _tenantId,
            customer, "sub_test", plan, status, created.AddDays(30), false);

    [Fact]
    public async Task A_new_business_is_on_trial_and_gets_the_plan_for_its_size()
    {
        var plan = (await _billing.GetPlanAsync(_tenantId))!;

        Assert.Equal(Access.Trial, plan.Access);
        Assert.True(plan.HasPaidFeatures);
        Assert.Equal(14, plan.TrialDaysLeft(DateTime.UtcNow));
        Assert.Equal(Plans.Plus, plan.RecommendedPlan);  // 25 to 49 employees
    }

    [Fact]
    public async Task After_the_trial_the_free_plan_keeps_one_policy_and_no_signing_links()
    {
        await AgeAsync(15);
        Assert.Equal(Access.Free, (await _billing.GetPlanAsync(_tenantId))!.Access);

        Assert.Equal(AdoptStatus.Adopted, (await AdoptAsync("harassment_policy")).Status);
        var latest = await AdoptAsync("harassment_policy");  // updating the same policy is fine
        Assert.Equal(AdoptStatus.Adopted, latest.Status);
        Assert.Equal(AdoptStatus.PlanRequired, (await AdoptAsync("violence_policy")).Status);

        var employee = (await _employees.SaveAsync(_tenantId, null, "Ana", $"ana-{_suffix}@test.complice.local", null, "en")).EmployeeId!.Value;
        await Assert.ThrowsAsync<PlanRequiredException>(() => _employees.RequestSignaturesAsync(_tenantId, _userId, latest.AdoptedPolicyId!.Value,
            [new SignatureRequest(employee, LoginCodes.GenerateLinkToken(), "Sign", "<p>x</p>", "x")]));
    }

    [Fact]
    public async Task Stripe_events_apply_once_in_order_and_only_for_the_business_customer()
    {
        await AgeAsync(15);
        var t0 = DateTime.UtcNow.AddMinutes(-10);

        Assert.True(await _billing.ApplyEventAsync(Event("1", t0, "active")));
        var plan = (await _billing.GetPlanAsync(_tenantId))!;
        Assert.Equal((Access.Paid, Plans.Plus, "cus_test"), (plan.Access, plan.PlanCode, plan.StripeCustomerId));
        Assert.Null(plan.BillingInterval);
        Assert.True(await _billing.ApplyEventAsync(Event("1y", t0.AddSeconds(30), "active") with { BillingInterval = BillingIntervals.Year }));
        Assert.Equal(BillingIntervals.Year, (await _billing.GetPlanAsync(_tenantId))!.BillingInterval);  // switched to yearly (roadmap #26)

        Assert.False(await _billing.ApplyEventAsync(Event("1", t0.AddMinutes(1), "canceled")));                  // same event again
        Assert.False(await _billing.ApplyEventAsync(Event("0", t0.AddMinutes(-1), "canceled")));                 // older, arrived late
        Assert.False(await _billing.ApplyEventAsync(Event("x", t0.AddMinutes(2), "canceled", customer: "cus_other")));  // someone else's customer
        Assert.Equal(Access.Paid, (await _billing.GetPlanAsync(_tenantId))!.Access);

        Assert.True(await _billing.ApplyEventAsync(Event("2", t0.AddMinutes(3), "past_due")));
        Assert.Equal(Access.Paid, (await _billing.GetPlanAsync(_tenantId))!.Access);  // Stripe is still retrying the card

        Assert.True(await _billing.ApplyEventAsync(Event("3", t0.AddMinutes(4), "canceled")));
        Assert.Equal(Access.Free, (await _billing.GetPlanAsync(_tenantId))!.Access);
    }

    [Fact]
    public async Task The_customer_is_remembered_before_checkout()
    {
        await _billing.SetCustomerAsync(_tenantId, $"cus_{_suffix}");

        Assert.Equal($"cus_{_suffix}", (await _billing.GetPlanAsync(_tenantId))!.StripeCustomerId);
    }

    // --- Policies bought once (roadmap #23) ---

    private PaidPurchase Purchase(string id, string? templateCode, DateTime? when = null) =>
        new(_tenantId, templateCode, templateCode is null ? 9900 : 4900, "cad", $"cs_test_{_suffix}_{id}", $"pi_{_suffix}_{id}", when ?? DateTime.UtcNow);

    private async Task<PolicySummary> PolicyAsync(string templateCode) =>
        (await _policies.ListAsync(_tenantId)).Single(p => p.TemplateCode == templateCode);

    [Fact]
    public async Task A_policy_bought_once_is_adopted_on_the_free_plan_without_using_up_the_free_policy()
    {
        await AgeAsync(15);
        Assert.True(await _billing.RecordPurchaseAsync(Purchase("1", "violence_policy")));

        Assert.Equal(AdoptStatus.Adopted, (await AdoptAsync("harassment_policy")).Status);   // the one free policy
        Assert.Equal(AdoptStatus.Adopted, (await AdoptAsync("violence_policy")).Status);     // bought
        Assert.Equal(AdoptStatus.PlanRequired, (await AdoptAsync("ohs_policy")).Status);     // neither

        var violence = await PolicyAsync("violence_policy");
        Assert.True(violence.CanAdopt);
        Assert.Equal(DateTime.UtcNow.AddMonths(Purchases.UpdateMonths).Date, violence.BoughtUpdatesUntil!.Value.Date);
        Assert.False((await PolicyAsync("ohs_policy")).CanAdopt);
        Assert.Null((await PolicyAsync("ohs_policy")).BoughtUpdatesUntil);

        var listed = Assert.Single(await _billing.ListPurchasesAsync(_tenantId));
        Assert.Equal(("violence_policy", 4900, "CAD"), (listed.TemplateCode, listed.AmountCents, listed.Currency));
    }

    [Fact]
    public async Task A_purchase_is_recorded_once_per_checkout_session_and_only_for_a_policy_of_the_province()
    {
        Assert.True(await _billing.RecordPurchaseAsync(Purchase("1", "violence_policy")));
        Assert.False(await _billing.RecordPurchaseAsync(Purchase("1", "violence_policy")));   // the webhook after the return page
        Assert.Single(await _billing.ListPurchasesAsync(_tenantId));

        var error = await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => _billing.RecordPurchaseAsync(Purchase("2", "no_such_policy")));
        Assert.Equal(50100, error.Number);
    }

    [Fact]
    public async Task Every_policy_bought_once_unlocks_them_all_until_it_is_refunded()
    {
        await AgeAsync(15);
        Assert.True(await _billing.RecordPurchaseAsync(Purchase("all", null)));
        Assert.All(await _policies.ListAsync(_tenantId), p => Assert.True(p.CanAdopt));
        Assert.Equal(AdoptStatus.Adopted, (await AdoptAsync("violence_policy")).Status);
        Assert.Equal(AdoptStatus.Adopted, (await AdoptAsync("ohs_policy")).Status);

        Assert.True(await _billing.RefundPurchaseAsync(_tenantId, $"pi_{_suffix}_all"));
        Assert.False(await _billing.RefundPurchaseAsync(_tenantId, $"pi_{_suffix}_all"));   // already refunded
        Assert.Equal(AdoptStatus.PlanRequired, (await AdoptAsync("harassment_policy")).Status);
        Assert.NotNull(Assert.Single(await _billing.ListPurchasesAsync(_tenantId)).RefundedUtc);
    }

    [Fact]
    public async Task New_versions_are_included_for_12_months_after_buying()
    {
        await AgeAsync(15);
        await AdoptAsync("harassment_policy");   // the free policy is used, so only a purchase can unlock another one
        var published = (await PolicyAsync("violence_policy")).CurrentPublishedOn;

        // Bought 13 months before the current version came out: its updates ended a month before it.
        await _billing.RecordPurchaseAsync(Purchase("old", "violence_policy", published.AddMonths(-13)));
        Assert.False((await PolicyAsync("violence_policy")).CanAdopt);
        Assert.Equal(AdoptStatus.PlanRequired, (await AdoptAsync("violence_policy")).Status);

        // Bought 11 months before: the current version is still included.
        await _billing.RecordPurchaseAsync(Purchase("recent", "violence_policy", published.AddMonths(-11)));
        Assert.True((await PolicyAsync("violence_policy")).CanAdopt);
        Assert.Equal(AdoptStatus.Adopted, (await AdoptAsync("violence_policy")).Status);
    }

    [Fact]
    public void Prices_are_found_by_lookup_key()
    {
        Assert.Equal("complice_on_policy_once", Purchases.LookupKey("ON", "violence_policy"));
        Assert.Equal("complice_on_policies_all_once", Purchases.LookupKey("ON", null));
    }
}

/// <summary>Monthly or yearly (roadmap #26, decided 2026-12-12). No database.</summary>
public class BillingIntervalTests
{
    [Fact]
    public void A_year_costs_ten_months_and_has_its_own_lookup_key()
    {
        Assert.Equal([29000, 59000, 149000], new[] { 2900, 5900, 14900 }.Select(BillingIntervals.YearlyCents));
        Assert.Equal("complice_on_plus_monthly", Plans.LookupKey("ON", Plans.Plus));
        Assert.Equal("complice_on_plus_yearly", Plans.LookupKey("ON", Plans.Plus, BillingIntervals.Year));
        Assert.Equal("complice_on_accountant_yearly", Plans.LookupKey("ON", Practices.PlanCode, BillingIntervals.Year));
        Assert.False(BillingIntervals.IsKnown("week"));
    }
}
