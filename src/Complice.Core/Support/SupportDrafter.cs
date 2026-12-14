using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Azure.Core;

namespace Complice.Core.Support;

/// <summary>Azure OpenAI for the support drafts (roadmap #80). No Endpoint or Deployment: no AI is called.</summary>
public sealed class AiOptions
{
    public const string SectionName = "Ai";

    /// <summary>For example https://oai-complice-on-0bfba1.openai.azure.com/ (Canada East, scripts/azure-ai.ps1). Access uses managed identity.</summary>
    public string? Endpoint { get; set; }

    /// <summary>The model deployment's name, for example gpt-4o.</summary>
    public string? Deployment { get; set; }

    public bool Enabled => !string.IsNullOrWhiteSpace(Endpoint) && !string.IsNullOrWhiteSpace(Deployment);
}

/// <summary>The messages sent to the model: the rules and context, then the customer's message as data.</summary>
public sealed record SupportPrompt(string System, string User);

/// <param name="Category">The model's reading of the category (one of <see cref="SupportCategories.All"/>, else null).</param>
/// <param name="NeedsPerson">The model says a person must answer (legal, privacy, billing, complaint, unsure).</param>
public sealed record AiDraft(string? Category, bool NeedsPerson, string Answer);

/// <summary>Writes a draft answer. Only <see cref="AzureOpenAiDrafter"/> calls an AI service; tests use a fake.</summary>
public interface ISupportDrafter
{
    /// <summary>The draft, or null when no AI is set up.</summary>
    Task<AiDraft?> DraftAsync(SupportPrompt prompt, CancellationToken cancellationToken = default);
}

/// <summary>No AI set up (laptops, tests, Azure before scripts/azure-ai.ps1): no draft is written, only acknowledgements.</summary>
public sealed class NoSupportDrafter : ISupportDrafter
{
    public Task<AiDraft?> DraftAsync(SupportPrompt prompt, CancellationToken cancellationToken = default) => Task.FromResult<AiDraft?>(null);
}

/// <summary>
/// Azure OpenAI chat completions, key-less: the web app's managed identity has the "Cognitive Services OpenAI User"
/// role on the resource. The deployment is a regional Standard deployment in Canada East, so the text is processed in Canada.
/// </summary>
public sealed class AzureOpenAiDrafter(HttpClient http, TokenCredential credential, AiOptions options) : ISupportDrafter
{
    private const string ApiVersion = "2024-10-21";
    private static readonly string[] Scopes = ["https://cognitiveservices.azure.com/.default"];

    public async Task<AiDraft?> DraftAsync(SupportPrompt prompt, CancellationToken cancellationToken = default)
    {
        var url = $"{options.Endpoint!.TrimEnd('/')}/openai/deployments/{Uri.EscapeDataString(options.Deployment!)}/chat/completions?api-version={ApiVersion}";
        var body = new JsonObject
        {
            ["messages"] = new JsonArray(
                new JsonObject { ["role"] = "system", ["content"] = prompt.System },
                new JsonObject { ["role"] = "user", ["content"] = prompt.User }),
            ["temperature"] = 0.2,
            ["max_tokens"] = 900,
            ["response_format"] = new JsonObject { ["type"] = "json_object" },
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        var token = await credential.GetTokenAsync(new TokenRequestContext(Scopes), cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        using var response = await http.SendAsync(request, cancellationToken);
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Azure OpenAI answered {(int)response.StatusCode}.", null, response.StatusCode);
        var content = JsonNode.Parse(text)?["choices"]?[0]?["message"]?["content"]?.GetValue<string>();
        return Parse(content);
    }

    /// <summary>Reads the model's JSON answer; anything unreadable asks for a person.</summary>
    public static AiDraft Parse(string? content)
    {
        try
        {
            var json = JsonNode.Parse(content ?? "");
            var category = json?["category"]?.GetValue<string>();
            var needsPerson = json?["needs_person"]?.GetValue<bool>() ?? true;
            var answer = json?["answer"]?.GetValue<string>()?.Trim() ?? "";
            return new AiDraft(SupportCategories.All.Contains(category) ? category : null, needsPerson || answer.Length == 0, answer);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            return new AiDraft(null, true, "");
        }
    }
}
