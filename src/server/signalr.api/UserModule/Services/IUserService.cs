using SignalR.Api.UserModule.Models;

namespace SignalR.Api.UserModule.Services;

/// <summary>
/// Signs users in and manages their profile.
/// </summary>
public interface IUserService
{
    /// <summary>
    /// Gets all users.
    /// </summary>
    /// <returns>Every user.</returns>
    IEnumerable<UserModel> GetUsers();

    /// <summary>
    /// Gets one user.
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <returns>The user, or null when there is none.</returns>
    Task<UserModel?> GetUser(int userId);

    /// <summary>
    /// Signs a user in by name. A new name creates a new user.
    /// </summary>
    /// <param name="request">The user's name and photo.</param>
    /// <returns>An access token and a refresh token.</returns>
    Task<TokenModel> CreateUser(CreateUserModel request);

    /// <summary>
    /// Changes the signed-in user's name or photo.
    /// </summary>
    /// <param name="request">The new name and photo.</param>
    /// <returns>The updated user, or null when the user does not exist.</returns>
    Task<UserModel?> UpdateUser(UpdateUserModel request);

    /// <summary>
    /// Issues a new access token for a valid refresh token.
    /// </summary>
    /// <param name="request">The refresh token.</param>
    /// <returns>New tokens, or null when the refresh token is unknown or expired.</returns>
    TokenModel? RefreshUserToken(RefreshUserTokenModel request);
}
