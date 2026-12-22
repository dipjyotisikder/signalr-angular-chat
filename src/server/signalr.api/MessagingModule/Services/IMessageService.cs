using SignalR.Api.MessagingModule.Models;

namespace SignalR.Api.MessagingModule.Services;

/// <summary>
/// Defines the contract for message-related operations in the messaging module.
/// </summary>
public interface IMessageService
{
    /// <summary>
    /// Saves a new message and sends it to every page that has the conversation open.
    /// </summary>
    /// <param name="conversationId">The ID of the conversation.</param>
    /// <param name="request">The model containing the text of the message.</param>
    /// <returns>The created message, or null when the current user is not in the conversation.</returns>
    Task<MessageModel?> Create(int conversationId, CreateMessageModel request);
}
