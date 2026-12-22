using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SignalR.Api.MessagingModule.Models.Entities;
using SignalR.Api.UserModule.Models.Entities;

namespace SignalR.Api.Data.SqLite;

/// <summary>
/// Represents the Database context class handle data.
/// </summary>
public class SqLiteDataContext : DbContext, IDataContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SqLiteDataContext"/> class.
    /// </summary>
    /// <param name="options">The context options.</param>
    public SqLiteDataContext(DbContextOptions<SqLiteDataContext> options)
        : base(options)
    {
    }

    /// <inheritdoc/>
    public DbSet<User> Users { get; set; }

    /// <inheritdoc/>
    public DbSet<Token> Tokens { get; set; }

    /// <inheritdoc/>
    public DbSet<Conversation> Conversations { get; set; }

    /// <inheritdoc/>
    public DbSet<ConversationAudience> ConversationAudiences { get; set; }

    /// <inheritdoc/>
    public DbSet<Message> Messages { get; set; }

    /// <inheritdoc/>
    public DbSet<MessageAudience> MessageAudiences { get; set; }

    /// <inheritdoc/>
    public Task<int> SaveChangesAsync() => SaveChangesAsync(cancellationToken: default);

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new TokenConfiguration());

        modelBuilder.ApplyConfiguration(new ConversationConfiguration());
        modelBuilder.ApplyConfiguration(new ConversationAudienceConfiguration());

        modelBuilder.ApplyConfiguration(new MessageConfiguration());
        modelBuilder.ApplyConfiguration(new MessageAudienceConfiguration());

        base.OnModelCreating(modelBuilder);
    }
}
