using HTTTHD.Api.Conversations;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ChatMessage> Messages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.HasKey(conversation => conversation.Id);
            entity.Property(conversation => conversation.CreatedAtUtc).IsRequired();
            entity.HasMany(conversation => conversation.Messages)
                .WithOne().HasForeignKey(message => message.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Role).HasMaxLength(16).IsRequired();
            entity.Property(message => message.Content).IsRequired();
            entity.Property(message => message.CreatedAtUtc).IsRequired();
            entity.Property(message => message.Position).IsRequired();
            entity.HasIndex(message => new { message.ConversationId, message.Position }).IsUnique();
        });
    }
}
