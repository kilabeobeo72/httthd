using HTTTHD.Api.Conversations;

namespace HTTTHD.Tests;

public class ConversationServiceTests
{
    [Fact]
    public async Task FirstMessageCreatesConversationAndOrderedExchange()
    {
        var repository = new MemoryRepository();
        var agent = new RecordingAgent("Xin chào!");
        var service = new ConversationService(repository, agent);

        var result = await service.ChatAsync(null, "  Chào bạn  ", CancellationToken.None);

        Assert.Equal("Xin chào!", result.Reply);
        var saved = Assert.Single(repository.Items.Values);
        Assert.Equal(saved.Id, result.ConversationId);
        Assert.Equal(["user", "assistant"], saved.Messages.Select(m => m.Role));
        Assert.Equal(["Chào bạn", "Xin chào!"], saved.Messages.Select(m => m.Content));
        Assert.Equal("Chào bạn", Assert.Single(agent.LastMessages!).Content);
    }

    [Fact]
    public async Task ExistingHistoryIsSentInOrder()
    {
        var repository = new MemoryRepository();
        var conversation = new Conversation { Id = Guid.NewGuid(), CreatedAtUtc = DateTimeOffset.UtcNow };
        conversation.Messages.Add(new ChatMessage { Id = Guid.NewGuid(), ConversationId = conversation.Id, Position = 0, Role = "user", Content = "Câu 1", CreatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-2) });
        conversation.Messages.Add(new ChatMessage { Id = Guid.NewGuid(), ConversationId = conversation.Id, Position = 1, Role = "assistant", Content = "Đáp 1", CreatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-1) });
        repository.Items[conversation.Id] = conversation;
        var agent = new RecordingAgent("Đáp 2");

        await new ConversationService(repository, agent).ChatAsync(conversation.Id, "Câu 2", CancellationToken.None);

        Assert.Equal(["Câu 1", "Đáp 1", "Câu 2"], agent.LastMessages!.Select(m => m.Content));
        Assert.Equal(4, conversation.Messages.Count);
        Assert.Equal([2, 3], conversation.Messages.Skip(2).Select(m => m.Position));
    }

    [Fact]
    public async Task EqualTimestampHistoryUsesPositionForAgentContext()
    {
        var repository = new MemoryRepository();
        var conversation = new Conversation { Id = Guid.NewGuid(), CreatedAtUtc = DateTimeOffset.UtcNow };
        var sameTime = DateTimeOffset.UtcNow;
        conversation.Messages.Add(new ChatMessage { Id = Guid.NewGuid(), ConversationId = conversation.Id, Position = 1, Role = "assistant", Content = "Đáp", CreatedAtUtc = sameTime });
        conversation.Messages.Add(new ChatMessage { Id = Guid.NewGuid(), ConversationId = conversation.Id, Position = 0, Role = "user", Content = "Câu", CreatedAtUtc = sameTime });
        repository.Items[conversation.Id] = conversation;
        var agent = new RecordingAgent("Tiếp");

        await new ConversationService(repository, agent).ChatAsync(conversation.Id, "Câu mới", CancellationToken.None);

        Assert.Equal(["Câu", "Đáp", "Câu mới"], agent.LastMessages!.Select(m => m.Content));
    }

    [Fact]
    public async Task UnknownConversationIsRejectedBeforeAgentCall()
    {
        var agent = new RecordingAgent("unused");
        var service = new ConversationService(new MemoryRepository(), agent);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.ChatAsync(Guid.NewGuid(), "Hi", CancellationToken.None));

        Assert.Null(agent.LastMessages);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankMessageIsRejected(string? content)
    {
        var service = new ConversationService(new MemoryRepository(), new RecordingAgent("unused"));

        await Assert.ThrowsAsync<ArgumentException>(() => service.ChatAsync(null, content, CancellationToken.None));
    }

    [Fact]
    public async Task AgentFailureDoesNotSavePartialExchange()
    {
        var repository = new MemoryRepository();
        var service = new ConversationService(repository, new RecordingAgent(null));

        await Assert.ThrowsAsync<AgentUnavailableException>(() => service.ChatAsync(null, "Hi", CancellationToken.None));

        Assert.Empty(repository.Items);
    }

    private sealed class MemoryRepository : IConversationRepository
    {
        public Dictionary<Guid, Conversation> Items { get; } = [];

        public Task<Conversation?> GetAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Items.GetValueOrDefault(id));

        public Task SaveExchangeAsync(Conversation conversation, ChatMessage user, ChatMessage assistant, CancellationToken cancellationToken)
        {
            conversation.Messages.Add(user);
            conversation.Messages.Add(assistant);
            Items[conversation.Id] = conversation;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingAgent(string? reply) : IAgentClient
    {
        public IReadOnlyList<AgentMessage>? LastMessages { get; private set; }

        public Task<string> ReplyAsync(IReadOnlyList<AgentMessage> messages, CancellationToken cancellationToken)
        {
            LastMessages = messages;
            return reply is null
                ? Task.FromException<string>(new AgentUnavailableException("Unavailable"))
                : Task.FromResult(reply);
        }
    }
}
