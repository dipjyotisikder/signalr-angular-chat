using System.ComponentModel.DataAnnotations;

namespace SignalR.Api.MessagingModule.Models;

/// <summary>
/// Model for creating a new conversation.
/// </summary>
public class CreateConversationModel
{
    /// <summary>
    /// Gets or sets the title of the conversation.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;
}
