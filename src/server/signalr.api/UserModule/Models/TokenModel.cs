namespace SignalR.Api.UserModule.Models;

/// <summary>
/// The tokens returned when a user signs in or refreshes.
/// </summary>
public class TokenModel
{
    /// <summary>The short-lived JSON Web Token sent with every request and hub connection.</summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>The token used to get a new access token.</summary>
    public string RefreshToken { get; set; } = string.Empty;
}
