namespace SignalR.Api.Configuration;

/// <summary>
/// App settings read from the "AppConfiguration" section.
/// </summary>
public class AppConfiguration
{
    /// <summary>
    /// Gets or sets the origins allowed to call the API and the hub from another address,
    /// such as the Angular development server.
    /// </summary>
    public string[] AllowedOrigins { get; set; } =
    [
        "http://localhost:4200",
        "https://localhost:4200",
    ];
}
