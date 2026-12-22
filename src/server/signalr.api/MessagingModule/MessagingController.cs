using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SignalR.Api.MessagingModule.Models;
using SignalR.Api.MessagingModule.Services;
using SignalR.Api.UserModule.Services;

namespace SignalR.Api.MessagingModule;

/// <summary>
/// Conversations and their messages.
/// </summary>
[Authorize]
[ApiController]
[Route("[controller]")]
public class MessagingController : ControllerBase
{
    private readonly IConversationService _conversationService;
    private readonly IMessageService _messageService;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new instance of the <see cref="MessagingController"/> class.
    /// </summary>
    /// <param name="conversationService">The conversation service.</param>
    /// <param name="messageService">The message service.</param>
    /// <param name="currentUser">The current user.</param>
    public MessagingController(
        IConversationService conversationService,
        IMessageService messageService,
        ICurrentUser currentUser)
    {
        _conversationService = conversationService;
        _messageService = messageService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Creates a conversation. The creator becomes its first member.
    /// </summary>
    /// <param name="request">The conversation title.</param>
    /// <returns>The new conversation.</returns>
    [HttpPost("conversations")]
    [ProducesResponseType(typeof(ConversationModel), StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateConversation([FromBody] CreateConversationModel request)
    {
        return Ok(await _conversationService.Create(request));
    }

    /// <summary>
    /// Lists every conversation.
    /// </summary>
    /// <returns>All conversations.</returns>
    [HttpGet("conversations")]
    [ProducesResponseType(typeof(IEnumerable<ConversationModel>), StatusCodes.Status200OK)]
    public IActionResult GetConversations()
    {
        return Ok(_conversationService.GetAll());
    }

    /// <summary>
    /// Gets a conversation with its members. The first visit adds the caller as a member.
    /// </summary>
    /// <param name="conversationId">The conversation ID.</param>
    /// <returns>The conversation with its members.</returns>
    [HttpGet("conversations/{conversationId:int}/audiences")]
    [ProducesResponseType(typeof(ConversationAudienceModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAudiences([FromRoute] int conversationId)
    {
        var conversation = await _conversationService.GetAudiences(conversationId);
        return conversation is null ? NotFound() : Ok(conversation);
    }

    /// <summary>
    /// Lists the messages of a conversation, oldest first.
    /// </summary>
    /// <param name="conversationId">The conversation ID.</param>
    /// <returns>The messages.</returns>
    [HttpGet("conversations/{conversationId:int}/messages")]
    [ProducesResponseType(typeof(IEnumerable<MessageModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMessages([FromRoute] int conversationId)
    {
        if (!await _conversationService.IsAudience(conversationId, _currentUser.Id))
        {
            return Forbid();
        }

        return Ok(_conversationService.GetMessages(conversationId));
    }

    /// <summary>
    /// Posts a message. Every page with the conversation open receives it through SignalR.
    /// </summary>
    /// <param name="conversationId">The conversation ID.</param>
    /// <param name="request">The message text.</param>
    /// <returns>The new message.</returns>
    [HttpPost("conversations/{conversationId:int}/messages")]
    [ProducesResponseType(typeof(MessageModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateMessage([FromRoute] int conversationId, [FromBody] CreateMessageModel request)
    {
        var message = await _messageService.Create(conversationId, request);
        return message is null ? Forbid() : Ok(message);
    }
}
