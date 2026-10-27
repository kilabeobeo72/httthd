using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HTTTHD.Api.Conversations;

namespace HTTTHD.Api.Agent;

public sealed record AgentOptions(string BaseUrl, string ApiKey, string Model, string SystemPrompt);

public sealed class OpenAiCompatibleAgentClient(HttpClient httpClient, AgentOptions options) : IAgentClient
{
    public async Task<string> ReplyAsync(IReadOnlyList<AgentMessage> messages, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey) || string.IsNullOrWhiteSpace(options.Model))
            throw new AgentUnavailableException("AI provider is not configured.");

        if (!Uri.TryCreate(options.BaseUrl.TrimEnd('/') + "/chat/completions", UriKind.Absolute, out var endpoint)
            || endpoint.Scheme != Uri.UriSchemeHttps && !endpoint.IsLoopback)
            throw new AgentUnavailableException("AI provider URL is invalid.");

        var payload = new
        {
            model = options.Model,
            messages = new[] { new AgentMessage("system", options.SystemPrompt) }.Concat(messages)
                .Select(message => new { role = message.Role, content = message.Content })
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new AgentUnavailableException($"AI provider returned HTTP {(int)response.StatusCode}.");

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            if (!document.RootElement.TryGetProperty("choices", out var choices)
                || choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() == 0
                || !choices[0].TryGetProperty("message", out var message)
                || !message.TryGetProperty("content", out var content)
                || content.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(content.GetString()))
                throw new AgentUnavailableException("AI provider returned an invalid reply.");

            return content.GetString()!;
        }
        catch (HttpRequestException exception)
        {
            throw new AgentUnavailableException($"AI provider request failed: {exception.Message}");
        }
        catch (JsonException)
        {
            throw new AgentUnavailableException("AI provider returned invalid JSON.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AgentUnavailableException("AI provider timed out.");
        }
    }
}
