using System.Net;
using System.Text;
using System.Text.Json;
using HTTTHD.Api.Agent;
using HTTTHD.Api.Conversations;

namespace HTTTHD.Tests;

public class OpenAiCompatibleAgentClientTests
{
    [Fact]
    public async Task MissingKeyFailsBeforeHttpRequest()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, "{}");
        var client = new OpenAiCompatibleAgentClient(new HttpClient(handler), new AgentOptions("https://example.test/v1", "", "test-model", "Help"));

        await Assert.ThrowsAsync<AgentUnavailableException>(() => client.ReplyAsync([new AgentMessage("user", "Hi")], CancellationToken.None));

        Assert.Null(handler.RequestBody);
    }

    [Fact]
    public async Task SendsOrderedMessagesAndReadsAssistantReply()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, """{"choices":[{"message":{"content":"Hello!"}}]}""");
        var client = new OpenAiCompatibleAgentClient(new HttpClient(handler), new AgentOptions("https://example.test/v1", "test-key", "test-model", "Be helpful"));

        var reply = await client.ReplyAsync([new AgentMessage("user", "Hi")], CancellationToken.None);

        Assert.Equal("Hello!", reply);
        Assert.Equal("https://example.test/v1/chat/completions", handler.RequestUrl);
        Assert.Equal("Bearer", handler.AuthorizationScheme);
        Assert.Equal("test-key", handler.AuthorizationParameter);
        using var request = JsonDocument.Parse(handler.RequestBody!);
        Assert.Equal("test-model", request.RootElement.GetProperty("model").GetString());
        var messages = request.RootElement.GetProperty("messages");
        Assert.Equal(["system", "user"], messages.EnumerateArray().Select(item => item.GetProperty("role").GetString()));
        Assert.Equal("Hi", messages[1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task UpstreamErrorBecomesAgentUnavailable()
    {
        var client = new OpenAiCompatibleAgentClient(
            new HttpClient(new RecordingHandler(HttpStatusCode.BadGateway, "bad gateway")),
            new AgentOptions("https://example.test/v1", "test-key", "test-model", "Help"));

        await Assert.ThrowsAsync<AgentUnavailableException>(() => client.ReplyAsync([new AgentMessage("user", "Hi")], CancellationToken.None));
    }

    [Fact]
    public async Task LoopbackHttpProviderWorksForLocalDevelopment()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, """{"choices":[{"message":{"content":"Local reply"}}]}""");
        var client = new OpenAiCompatibleAgentClient(new HttpClient(handler), new AgentOptions("http://127.0.0.1:8765/v1", "test-key", "test-model", "Help"));

        var reply = await client.ReplyAsync([new AgentMessage("user", "Hi")], CancellationToken.None);

        Assert.Equal("Local reply", reply);
    }

    private sealed class RecordingHandler(HttpStatusCode status, string response) : HttpMessageHandler
    {
        public string? RequestBody { get; private set; }
        public string? RequestUrl { get; private set; }
        public string? AuthorizationScheme { get; private set; }
        public string? AuthorizationParameter { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            RequestUrl = request.RequestUri!.ToString();
            AuthorizationScheme = request.Headers.Authorization?.Scheme;
            AuthorizationParameter = request.Headers.Authorization?.Parameter;
            return new HttpResponseMessage(status) { Content = new StringContent(response, Encoding.UTF8, "application/json") };
        }
    }
}
