namespace SignalR.Api.UserModule.Services
{
    /// <summary>
    /// Current User object.
    /// </summary>
    public interface ICurrentUser
    {
        /// <summary>
        /// Gets the ID of the signed-in user, or 0 when no one is signed in.
        /// </summary>
        int Id { get; }
    }
}
