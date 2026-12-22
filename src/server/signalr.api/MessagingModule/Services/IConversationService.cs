using SignalR.Api.MessagingModule.Models;

namespace SignalR.Api.MessagingModule.Services;

/// <summary>
/// Provides methods for managing conversations and their messages.
/// </summary>
public interface IConversationService
{
    /// <summary>
    /// Gets all conversations.
    /// </summary>
    /// <returns>A collection of all conversations.</returns>
    IEnumerable<ConversationModel> GetAll();

    /// <summary>
    /// Gets the messages for a specific conversation, oldest first.
    /// </summary>
    /// <param name="conversationId">The ID of the conversation.</param>
    /// <returns>A collection of messages for the specified conversation.</returns>
    IEnumerable<MessageModel> GetMessages(int conversationId);

    /// <summary>
    /// Gets the audience of a conversation, and adds the current user to it on their first visit.
    /// </summary>
    /// <param name="conversationId">The ID of the conversation.</param>
    /// <returns>The conversation with its audience, or null when the conversation does not exist.</returns>
    Task<ConversationAudienceModel?> GetAudiences(int conversationId);

    /// <summary>
    /// Checks whether a user is in the audience of a conversation.
    /// </summary>
    /// <param name="conversationId">The ID of the conversation.</param>
    /// <param name="userId">The ID of the user.</param>
    /// <returns>True when the user is in the audience.</returns>
    Task<bool> IsAudience(int conversationId, int userId);

    /// <summary>
    /// Creates a new conversation.
    /// </summary>
    /// <param name="request">The details of the conversation to create.</param>
    /// <returns>The created conversation.</returns>
    Task<ConversationModel> Create(CreateConversationModel request);
}
