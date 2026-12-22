namespace SignalR.Api.UserModule.Models;

/// <summary>
/// The request to exchange a refresh token for new tokens.
/// </summary>
public class RefreshUserTokenModel
{
    /// <summary>The refresh token from the last sign-in or refresh.</summary>
    public string RefreshToken { get; set; } = string.Empty;
}
