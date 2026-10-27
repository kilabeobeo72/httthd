using HTTTHD.Api.Conversations;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Data;

public sealed class EfConversationRepository(AppDbContext db) : IConversationRepository
{
    public Task<Conversation?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.Conversations.Include(conversation => conversation.Messages)
            .SingleOrDefaultAsync(conversation => conversation.Id == id, cancellationToken);

    public async Task SaveExchangeAsync(Conversation conversation, ChatMessage user, ChatMessage assistant, CancellationToken cancellationToken)
    {
        if (db.Entry(conversation).State == EntityState.Detached)
        {
            conversation.Messages.Add(user);
            conversation.Messages.Add(assistant);
            db.Conversations.Add(conversation);
        }
        else
        {
            db.Messages.AddRange(user, assistant);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
