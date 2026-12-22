namespace SignalR.Api.UserModule.Models;

/// <summary>
/// A user, as the API and the hub send it to pages.
/// </summary>
public class UserModel
{
    /// <summary>The user ID.</summary>
    public int Id { get; set; }

    /// <summary>The name shown in the chat.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>The address of the user's photo, if any.</summary>
    public string PhotoUrl { get; set; } = string.Empty;

    /// <summary>Whether the user is typing. Only set in typing events.</summary>
    public bool IsTyping { get; set; }
}
