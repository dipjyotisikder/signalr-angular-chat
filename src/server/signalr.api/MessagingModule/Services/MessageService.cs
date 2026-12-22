using Microsoft.AspNetCore.SignalR;
using SignalR.Api.Hubs;
using SignalR.Api.MessagingModule.Models;
using SignalR.Api.MessagingModule.Models.Entities;
using SignalR.Api.UserModule.Models;
using SignalR.Api.UserModule.Services;

namespace SignalR.Api.MessagingModule.Services;

/// <summary>
/// Service for handling message-related operations.
/// </summary>
public class MessageService : IMessageService
{
    private readonly IDataContext _context;
    private readonly IConversationService _conversationService;
    private readonly ICurrentUser _currentUser;
    private readonly IHubContext<ApplicationHub, IChatClient> _hubContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageService"/> class.
    /// </summary>
    /// <param name="context">The data context.</param>
    /// <param name="conversationService">The conversation service.</param>
    /// <param name="currentUser">The current user.</param>
    /// <param name="hubContext">The hub context, for sending to pages.</param>
    public MessageService(
        IDataContext context,
        IConversationService conversationService,
        ICurrentUser currentUser,
        IHubContext<ApplicationHub, IChatClient> hubContext)
    {
        _context = context;
        _conversationService = conversationService;
        _currentUser = currentUser;
        _hubContext = hubContext;
    }

    /// <inheritdoc/>
    public async Task<MessageModel?> Create(int conversationId, CreateMessageModel request)
    {
        if (!await _conversationService.IsAudience(conversationId, _currentUser.Id))
        {
            return null;
        }

        var message = new Message
        {
            CreatedAt = DateTime.UtcNow,
            Text = request.Text,
            ConversationId = conversationId,
            CreatorUserId = _currentUser.Id,
        };
        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        // One row per member, to track who has seen the message.
        var audienceUserIds = _context.ConversationAudiences
            .Where(x => x.ConversationId == conversationId)
            .Select(x => x.AudienceUserId)
            .ToList();

        _context.MessageAudiences.AddRange(audienceUserIds.Select(userId => new MessageAudience
        {
            MessageId = message.Id,
            AudienceUserId = userId,
        }));
        await _context.SaveChangesAsync();

        var messageModel = new MessageModel
        {
            Id = message.Id,
            ConversationId = message.ConversationId,
            Text = message.Text,
            CreatedAt = message.CreatedAt,
            CreatorUser = _context.Users
                .Where(x => x.Id == message.CreatorUserId)
                .Select(x => new UserModel { Id = x.Id, FullName = x.FullName, PhotoUrl = x.PhotoUrl })
                .FirstOrDefault(),
        };

        // Saved first, so a page that misses the push can still load it.
        await _hubContext.Clients
            .Group(ApplicationHub.GroupFor(conversationId))
            .MessageIsCreated(messageModel);

        return messageModel;
    }
}
