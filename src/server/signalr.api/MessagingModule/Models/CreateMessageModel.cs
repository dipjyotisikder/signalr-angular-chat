using System.ComponentModel.DataAnnotations;

namespace SignalR.Api.MessagingModule.Models;

/// <summary>
/// Model for posting a new message. The conversation comes from the route.
/// </summary>
public class CreateMessageModel
{
    /// <summary>
    /// Gets or sets the text of the message.
    /// </summary>
    [Required]
    [MaxLength(2000)]
    public string Text { get; set; } = string.Empty;
}
