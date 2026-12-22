using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SignalR.Api.Hubs;
using SignalR.Api.MessagingModule.Models;
using SignalR.Api.MessagingModule.Models.Entities;
using SignalR.Api.UserModule.Models;
using SignalR.Api.UserModule.Services;

namespace SignalR.Api.MessagingModule.Services;

/// <summary>
/// Service for managing conversations.
/// </summary>
public class ConversationService : IConversationService
{
    private readonly IDataContext _context;
    private readonly ICurrentUser _currentUser;
    private readonly IHubContext<ApplicationHub, IChatClient> _hubContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConversationService"/> class.
    /// </summary>
    /// <param name="context">The data context.</param>
    /// <param name="currentUser">The current user.</param>
    /// <param name="hubContext">The hub context, for sending to pages.</param>
    public ConversationService(
        IDataContext context,
        ICurrentUser currentUser,
        IHubContext<ApplicationHub, IChatClient> hubContext)
    {
        _context = context;
        _currentUser = currentUser;
        _hubContext = hubContext;
    }

    /// <inheritdoc/>
    public async Task<ConversationModel> Create(CreateConversationModel request)
    {
        var conversation = new Conversation
        {
            CreatedAt = DateTime.UtcNow,
            Title = request.Title,
            CreatorUserId = _currentUser.Id,
        };

        _context.Conversations.Add(conversation);
        await _context.SaveChangesAsync();

        // The creator is the first member of the conversation.
        _context.ConversationAudiences.Add(new ConversationAudience
        {
            ConversationId = conversation.Id,
            AudienceUserId = _currentUser.Id,
        });
        await _context.SaveChangesAsync();

        return new ConversationModel
        {
            Id = conversation.Id,
            CreatedAt = conversation.CreatedAt,
            Title = conversation.Title,
            CreatorUser = GetUserModel(conversation.CreatorUserId),
        };
    }

    /// <inheritdoc/>
    public IEnumerable<ConversationModel> GetAll()
    {
        return from c in _context.Conversations
               join cu in _context.Users
               on c.CreatorUserId equals cu.Id into creatorUsers
               from cu in creatorUsers.DefaultIfEmpty()
               orderby c.Id
               select new ConversationModel
               {
                   Id = c.Id,
                   Title = c.Title,
                   CreatedAt = c.CreatedAt,
                   CreatorUser = cu == null
                       ? null
                       : new UserModel
                       {
                           Id = cu.Id,
                           FullName = cu.FullName,
                           PhotoUrl = cu.PhotoUrl,
                       },
               };
    }

    /// <inheritdoc/>
    public Task<bool> IsAudience(int conversationId, int userId)
    {
        return _context.ConversationAudiences
            .AnyAsync(x => x.ConversationId == conversationId && x.AudienceUserId == userId);
    }

    /// <inheritdoc/>
    public async Task<ConversationAudienceModel?> GetAudiences(int conversationId)
    {
        var conversation = await _context.Conversations.FirstOrDefaultAsync(x => x.Id == conversationId);
        if (conversation == null)
        {
            return null;
        }

        // The first visit adds the current user to the conversation.
        if (!await IsAudience(conversationId, _currentUser.Id))
        {
            _context.ConversationAudiences.Add(new ConversationAudience
            {
                AudienceUserId = _currentUser.Id,
                ConversationId = conversation.Id,
            });
            await _context.SaveChangesAsync();

            var joinedUser = GetUserModel(_currentUser.Id);
            if (joinedUser != null)
            {
                await _hubContext.Clients
                    .Group(ApplicationHub.GroupFor(conversationId))
                    .UserIsJoined(joinedUser);
            }
        }

        var audiences = (from ca in _context.ConversationAudiences.Where(x => x.ConversationId == conversationId)
                         join au in _context.Users on ca.AudienceUserId equals au.Id
                         select new UserModel
                         {
                             Id = au.Id,
                             FullName = au.FullName,
                             PhotoUrl = au.PhotoUrl,
                         }).ToList();

        return new ConversationAudienceModel
        {
            Id = conversation.Id,
            Title = conversation.Title,
            CreatedAt = conversation.CreatedAt,
            CreatorUser = GetUserModel(conversation.CreatorUserId),
            AudienceUsers = audiences,
        };
    }

    /// <inheritdoc/>
    public IEnumerable<MessageModel> GetMessages(int conversationId)
    {
        return from m in _context.Messages.Where(x => x.ConversationId == conversationId)
               join cu in _context.Users on m.CreatorUserId equals cu.Id into creatorUsers
               from cu in creatorUsers.DefaultIfEmpty()
               orderby m.Id
               select new MessageModel
               {
                   Id = m.Id,
                   ConversationId = m.ConversationId,
                   Text = m.Text,
                   CreatedAt = m.CreatedAt,
                   CreatorUser = cu == null
                       ? null
                       : new UserModel
                       {
                           Id = cu.Id,
                           FullName = cu.FullName,
                           PhotoUrl = cu.PhotoUrl,
                       },
               };
    }

    private UserModel? GetUserModel(int userId)
    {
        return _context.Users
            .Where(x => x.Id == userId)
            .Select(x => new UserModel
            {
                Id = x.Id,
                FullName = x.FullName,
                PhotoUrl = x.PhotoUrl,
            })
            .FirstOrDefault();
    }
}
