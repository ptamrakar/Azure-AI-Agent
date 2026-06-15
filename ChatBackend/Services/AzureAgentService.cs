using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ChatBackend.Services;

/// <summary>
/// Calls the Azure AI Foundry agent via its OpenAI-compatible Responses REST API.
/// Authenticates with the project API key as a Bearer token.
/// Conversation continuity is maintained via previous_response_id stored per conversationId.
/// </summary>
public class AzureAgentService
{
    private readonly ILogger<AzureAgentService> _logger;
    private readonly HttpClient _http;
    private readonly string _responsesUrl;
    private readonly string _agentName;

    // Maps conversationId -> last response ID for chaining turns
    private readonly ConcurrentDictionary<string, string> _previousResponseIds = new();

    public AzureAgentService(ILogger<AzureAgentService> logger, IConfiguration configuration)
    {
        _logger = logger;

        var apiKey   = configuration["AzureAI:ApiKey"]          ?? throw new InvalidOperationException("AzureAI:ApiKey is not configured.");
        var endpoint = configuration["AzureAI:ProjectEndpoint"] ?? throw new InvalidOperationException("AzureAI:ProjectEndpoint is not configured.");
        _agentName = configuration["AzureAI:AgentName"] ?? "Agent007";

        // The Responses API lives under <project-endpoint>/openai/v1/responses
        _responsesUrl = $"{endpoint.TrimEnd('/')}/openai/v1/responses";

        _http = new HttpClient();
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    public async Task<(string Reply, string ConversationId)> SendMessageAsync(
        string message, string? conversationId)
    {
        var id = conversationId ?? Guid.NewGuid().ToString();

        try
        {
            var payload = new Dictionary<string, object?>
            {
                ["agent_reference"] = new Dictionary<string, string>
                {
                    ["type"] = "agent_reference",
                    ["name"] = _agentName
                },
                ["input"] = message
            };

            if (_previousResponseIds.TryGetValue(id, out var prevResponseId))
            {
                _logger.LogInformation("Continuing conversation {Id}, prev={Prev}", id, prevResponseId);
                payload["previous_response_id"] = prevResponseId;
            }
            else
            {
                _logger.LogInformation("Starting new conversation {Id}", id);
            }

            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var httpResponse = await _http.PostAsync(_responsesUrl, content);
            var body = await httpResponse.Content.ReadAsStringAsync();

            if (!httpResponse.IsSuccessStatusCode)
            {
                _logger.LogError("Agent API returned {Status}: {Body}", (int)httpResponse.StatusCode, body);
                throw new HttpRequestException($"Agent API returned {(int)httpResponse.StatusCode}.");
            }

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            var responseId = root.GetProperty("id").GetString() ?? id;
            _previousResponseIds[id] = responseId;

            var reply = ExtractReply(root);
            return (reply, id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Agent call failed for conversation {Id}", id);
            throw;
        }
    }

    /// <summary>
    /// Pulls the assistant's text out of the Responses payload:
    /// output[] -> (type == "message") -> content[] -> (type == "output_text") -> text
    /// </summary>
    private static string ExtractReply(JsonElement root)
    {
        if (!root.TryGetProperty("output", out var output) || output.ValueKind != JsonValueKind.Array)
            return string.Empty;

        var sb = new StringBuilder();
        foreach (var item in output.EnumerateArray())
        {
            if (!item.TryGetProperty("type", out var t) || t.GetString() != "message")
                continue;

            if (!item.TryGetProperty("content", out var contentArr) || contentArr.ValueKind != JsonValueKind.Array)
                continue;

            foreach (var c in contentArr.EnumerateArray())
            {
                if (c.TryGetProperty("type", out var ct) && ct.GetString() == "output_text"
                    && c.TryGetProperty("text", out var txt))
                {
                    sb.Append(txt.GetString());
                }
            }
        }

        return sb.ToString();
    }
}
