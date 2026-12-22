namespace SignalR.Api.Constants;

/// <summary>
/// Constants for the SignalR hub.
/// </summary>
public static class HubConstants
{
    /// <summary>
    /// The address pages connect to. The event names live in <see cref="Hubs.IChatClient"/>.
    /// </summary>
    public const string HUB_ENDPOINT = "/signalR/applicationHub";
}
