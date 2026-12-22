using System.ComponentModel.DataAnnotations;

namespace SignalR.Api.UserModule.Models;

/// <summary>
/// Model for signing in with a name. A new name creates a new user.
/// </summary>
public class CreateUserModel
{
    /// <summary>
    /// Gets or sets the user's full name.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the address of the user's photo.
    /// </summary>
    [MaxLength(500)]
    public string PhotoUrl { get; set; } = string.Empty;
}
