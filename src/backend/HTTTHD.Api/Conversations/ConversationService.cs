namespace HTTTHD.Api.Conversations;

public sealed class ConversationService(IConversationRepository repository, IAgentClient agent)
{
    public async Task<ChatResult> ChatAsync(Guid? conversationId, string? content, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > 4000)
            throw new ArgumentException("Message must contain 1 to 4000 characters.", nameof(content));

        var trimmed = content.Trim();
        var conversation = conversationId is Guid id
            ? await repository.GetAsync(id, cancellationToken) ?? throw new KeyNotFoundException("Conversation not found.")
            : new Conversation { Id = Guid.NewGuid(), CreatedAtUtc = DateTimeOffset.UtcNow };

        var context = conversation.Messages
            .OrderBy(message => message.Position)
            .Select(message => new AgentMessage(message.Role, message.Content))
            .Append(new AgentMessage("user", trimmed))
            .ToArray();

        var reply = await agent.ReplyAsync(context, cancellationToken);
        if (string.IsNullOrWhiteSpace(reply))
            throw new AgentUnavailableException("The AI provider returned an empty reply.");

        var now = DateTimeOffset.UtcNow;
        var nextPosition = conversation.Messages.Count == 0 ? 0 : conversation.Messages.Max(message => message.Position) + 1;
        await repository.SaveExchangeAsync(
            conversation,
            new ChatMessage { Id = Guid.NewGuid(), ConversationId = conversation.Id, Position = nextPosition, Role = "user", Content = trimmed, CreatedAtUtc = now },
            new ChatMessage { Id = Guid.NewGuid(), ConversationId = conversation.Id, Position = nextPosition + 1, Role = "assistant", Content = reply, CreatedAtUtc = now },
            cancellationToken);

        return new ChatResult(conversation.Id, reply);
    }
}
