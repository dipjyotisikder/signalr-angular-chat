using SignalR.Api.MessagingModule.Models;
using SignalR.Api.UserModule.Models;

namespace SignalR.Api.Hubs;

/// <summary>
/// The methods the server can call on a connected chat page.
/// </summary>
public interface IChatClient
{
    /// <summary>A new message was posted.</summary>
    Task MessageIsCreated(MessageModel message);

    /// <summary>A user joined the conversation.</summary>
    Task UserIsJoined(UserModel user);

    /// <summary>A user started or stopped typing.</summary>
    Task UserIsTyping(UserModel user);
}
