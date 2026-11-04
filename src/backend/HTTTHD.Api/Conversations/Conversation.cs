namespace HTTTHD.Api.Conversations;

public sealed class Conversation
{
    public Guid Id { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public List<ChatMessage> Messages { get; set; } = [];
}

public sealed class ChatMessage
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public int Position { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
}

public sealed record AgentMessage(string Role, string Content);
public sealed record ChatResult(Guid ConversationId, string Reply);

public interface IConversationRepository
{
    Task<Conversation?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task SaveExchangeAsync(Conversation conversation, ChatMessage user, ChatMessage assistant, CancellationToken cancellationToken);
}

public interface IAgentClient
{
    Task<string> ReplyAsync(IReadOnlyList<AgentMessage> messages, CancellationToken cancellationToken);
}

public sealed class AgentUnavailableException(string message) : Exception(message);
