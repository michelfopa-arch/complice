using Complice.Core.Auth;
using Complice.Core.Billing;
using Complice.Core.Data;
using Complice.Core.Email;
using Complice.Core.Employees;
using Complice.Core.Health;
using Complice.Core.Jurisdictions;
using Complice.Core.Policies;
using Complice.Core.Posters;
using Complice.Core.Reminders;
using Complice.Core.Rules;
using Complice.Core.Storage;
using Complice.Core.Tenants;
using Complice.Core.Training;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Complice.Core;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers data access and the providers chosen in configuration (AD-8).</summary>
    public static IServiceCollection AddCompliceCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<SqlConnectionFactory>();
        services.AddSingleton<JurisdictionData>();
        services.AddSingleton<AuthData>();
        services.AddSingleton<Complice.Core.Legal.TermsAcceptanceData>();
        services.AddSingleton<TeamData>();
        services.AddSingleton<Complice.Core.Proof.ProofData>();
        services.AddSingleton<PracticeData>();
        services.AddSingleton<Complice.Core.Complaints.ComplaintData>();
        services.AddSingleton<Complice.Core.Privacy.IncidentData>();
        services.AddSingleton<Complice.Core.Privacy.PrivacyRequestData>();
        services.AddSingleton<Complice.Core.Hiring.JobPostingData>();
        // Explicit factory: the container would otherwise pick the IEnumerable<Guide> constructor and pass no guides.
        services.AddSingleton(_ => new Complice.Core.Guides.GuideLibrary());
        services.AddSingleton(_ => new Complice.Core.News.NewsLibrary());
        services.AddSingleton<Complice.Core.News.NewsletterData>();
        services.AddSingleton<Complice.Core.Suggestions.SuggestionData>();
        services.AddSingleton<Complice.Core.Tools.ToolEmailData>();
        services.AddSingleton(configuration.GetSection(Complice.Core.News.NewsletterOptions.SectionName).Get<Complice.Core.News.NewsletterOptions>() ?? new());
        var support = configuration.GetSection(Complice.Core.Support.SupportOptions.SectionName).Get<Complice.Core.Support.SupportOptions>() ?? new();
        services.AddSingleton(support);
        AddSupportAgent(services, configuration, support);
        services.AddSingleton(configuration.GetSection(Complice.Core.Support.PilotOptions.SectionName).Get<Complice.Core.Support.PilotOptions>() ?? new());
        services.AddSingleton(configuration.GetSection(Complice.Core.Admin.OperatorOptions.SectionName).Get<Complice.Core.Admin.OperatorOptions>() ?? new());
        services.AddSingleton<Complice.Core.Admin.OperatorEmails>();
        services.AddSingleton<BusinessData>();
        services.AddSingleton<ObligationData>();
        services.AddSingleton<PolicyData>();
        services.AddSingleton<KeyPeopleData>();
        services.AddSingleton<PolicyQuiz>();
        services.AddSingleton<PosterData>();
        services.AddSingleton<TrainingData>();
        services.AddSingleton<TrainingOverview>();
        services.AddSingleton<OwnTrainingData>();
        services.AddSingleton<OwnTrainingFiles>();
        services.AddSingleton<Subcontractors.SubcontractorData>();
        services.AddSingleton<EmployeeData>();
        services.AddSingleton<NewHireData>();
        services.AddSingleton<Proof.SignatureProofData>();
        services.AddSingleton<Contracts.ContractData>();
        services.AddSingleton<Contracts.ContractFiles>();
        services.AddSingleton<Policies.OwnPolicyFiles>();
        services.AddSingleton<ReminderData>();
        services.AddSingleton<StaffReminderData>();
        services.AddSingleton<BillingData>();
        services.AddSingleton<Calendar.CalendarData>();
        services.AddSingleton<OutboxData>();
        services.AddSingleton<OutboxSignal>();
        services.AddSingleton<RetentionData>();
        services.AddSingleton<Complice.Core.Account.AccountData>();
        services.AddSingleton<Complice.Core.Support.ContactData>();
        services.AddSingleton<Complice.Core.Support.PilotData>();
        services.AddSingleton<ChecklistData>();
        services.AddSingleton<TrialEmailData>();
        services.AddSingleton<PolicyUpdateEmailData>();
        services.AddSingleton<Complice.Core.Admin.AdminData>();
        services.AddSingleton<Complice.Core.Account.ClosedBusinessPurge>();
        services.AddSingleton<Complice.Core.Admin.TestBusinessData>();
        services.AddSingleton<Complice.Core.Monitoring.MonitoringData>();
        services.AddSingleton(_ => new Complice.Core.Monitoring.UsageCounter());
        services.AddSingleton<Complice.Core.Monitoring.ErrorQueue>();
        services.AddSingleton<Complice.Core.Deploys.DeployNotice>();

        var jurisdictions = configuration.GetSection(JurisdictionOptions.SectionName).Get<JurisdictionOptions>() ?? new();
        services.AddSingleton(jurisdictions);
        services.AddSingleton<JurisdictionResolver>();
        services.AddSingleton(configuration.GetSection(Complice.Core.Seo.SeoOptions.SectionName).Get<Complice.Core.Seo.SeoOptions>() ?? new());

        var storage = configuration.GetSection(StorageOptions.SectionName).Get<StorageOptions>() ?? new();
        services.AddSingleton<IFileStore>(_ => storage.Provider switch
        {
            "Local" => new LocalFileStore(storage.LocalRoot),
            "AzureBlob" => new AzureBlobFileStore(
                new Uri(storage.BlobServiceUri ?? throw new InvalidOperationException("Storage:BlobServiceUri is required for AzureBlob.")),
                storage.BlobContainer),
            _ => throw new InvalidOperationException($"Unknown Storage:Provider '{storage.Provider}'. Use Local or AzureBlob."),
        });

        var email = configuration.GetSection(EmailOptions.SectionName).Get<EmailOptions>() ?? new();
        services.AddSingleton(email);
        services.AddSingleton<IEmailSender>(sp => email.Provider switch
        {
            "File" => new FileEmailSender(email.FileFolder, email.FromAddress, sp.GetRequiredService<ILogger<FileEmailSender>>()),
            "Smtp" => new SmtpEmailSender(
                email.Smtp.Username is null || email.Smtp.Password is null
                    ? throw new InvalidOperationException("Email:Smtp:Username and Email:Smtp:Password are required for Smtp. Set them with dotnet user-secrets.")
                    : email.Smtp,
                email.FromAddress),
            "AzureCommunicationServices" => new AcsEmailSender(
                new Uri(email.AcsEndpoint ?? throw new InvalidOperationException("Email:AcsEndpoint is required for AzureCommunicationServices.")),
                email.FromAddress),
            _ => throw new InvalidOperationException($"Unknown Email:Provider '{email.Provider}'. Use File, Smtp or AzureCommunicationServices."),
        });

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");
        return services;
    }

    /// <summary>
    /// The support agent (roadmap #80). Microsoft Graph only with Support:Mailbox, Azure OpenAI only with Ai:Endpoint and
    /// Ai:Deployment; both use the web app's managed identity. Without them nothing outside the app is called.
    /// </summary>
    private static void AddSupportAgent(IServiceCollection services, IConfiguration configuration, Complice.Core.Support.SupportOptions support)
    {
        var ai = configuration.GetSection(Complice.Core.Support.AiOptions.SectionName).Get<Complice.Core.Support.AiOptions>() ?? new();
        services.AddSingleton(ai);
        services.AddSingleton<Complice.Core.Support.SupportTicketData>();
        services.TryAddSingleton<Complice.Core.Support.ISupportHelpText, Complice.Core.Support.NoSupportHelpText>();
        var credential = new Lazy<Azure.Core.TokenCredential>(() => new Azure.Identity.DefaultAzureCredential());
        services.AddSingleton<Complice.Core.Support.ISupportMailbox>(_ => support.AgentEnabled
            ? new Complice.Core.Support.GraphSupportMailbox(new HttpClient { Timeout = TimeSpan.FromSeconds(60) }, credential.Value, support.Mailbox!.Trim())
            : new Complice.Core.Support.DisabledSupportMailbox());
        services.AddSingleton<Complice.Core.Support.ISupportDrafter>(_ => ai.Enabled
            ? new Complice.Core.Support.AzureOpenAiDrafter(new HttpClient { Timeout = TimeSpan.FromSeconds(90) }, credential.Value, ai)
            : new Complice.Core.Support.NoSupportDrafter());
        services.AddSingleton<Complice.Core.Support.SupportAgent>();
    }
}
