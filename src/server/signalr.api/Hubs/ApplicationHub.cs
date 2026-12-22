using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SignalR.Api.MessagingModule.Services;
using SignalR.Api.UserModule.Services;

namespace SignalR.Api.Hubs;

/// <summary>
/// The chat hub. Pages connect here to receive messages for the conversation they have open.
/// </summary>
[Authorize]
public class ApplicationHub : Hub<IChatClient>
{
    private readonly IConversationService _conversationService;
    private readonly IUserService _userService;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApplicationHub"/> class.
    /// </summary>
    public ApplicationHub(IConversationService conversationService, IUserService userService)
    {
        _conversationService = conversationService;
        _userService = userService;
    }

    private int CurrentUserId => int.TryParse(Context.UserIdentifier, out var id) ? id : 0;

    /// <summary>The group name for one conversation.</summary>
    public static string GroupFor(int conversationId) => $"conversation-{conversationId}";

    /// <summary>A page calls this when it opens a conversation.</summary>
    public async Task JoinConversation(int conversationId)
    {
        await EnsureMemberAsync(conversationId);

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupFor(conversationId));
    }

    /// <summary>
    /// A page calls this when it leaves a conversation.
    /// </summary>
    public Task LeaveConversation(int conversationId)
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupFor(conversationId));
    }

    /// <summary>
    /// A page calls this while its user types, and once more when they stop.
    /// </summary>
    public async Task SendTyping(int conversationId, bool isTyping)
    {
        await EnsureMemberAsync(conversationId);

        var user = await _userService.GetUser(CurrentUserId);
        if (user is null)
        {
            return;
        }

        user.IsTyping = isTyping;

        await Clients.OthersInGroup(GroupFor(conversationId)).UserIsTyping(user);
    }

    private async Task EnsureMemberAsync(int conversationId)
    {
        // Every group member gets every message, so check access first.
        if (!await _conversationService.IsAudience(conversationId, CurrentUserId))
        {
            throw new HubException("You are not a member of this conversation.");
        }
    }
}
