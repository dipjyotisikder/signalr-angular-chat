namespace SignalR.Api.Configuration;

/// <summary>
/// Settings for the JSON Web Tokens that sign users in, read from the "Jwt" section.
/// </summary>
public class JwtOptions
{
    /// <summary>
    /// The configuration section that holds these settings.
    /// </summary>
    public const string SectionName = "Jwt";

    /// <summary>
    /// Gets or sets the key that signs every token. It must be at least 32 characters.
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the issuer written into every token.
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the audience written into every token.
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets how long an access token stays valid, in minutes.
    /// </summary>
    public int AccessTokenMinutes { get; set; } = 15;
}
