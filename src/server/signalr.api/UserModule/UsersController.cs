using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SignalR.Api.UserModule.Models;
using SignalR.Api.UserModule.Services;

namespace SignalR.Api.UserModule;

/// <summary>
/// Sign-in and user profiles.
/// </summary>
[ApiController]
[Route("[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersController"/> class.
    /// </summary>
    /// <param name="userService">The user service.</param>
    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>
    /// Lists every user.
    /// </summary>
    /// <returns>All users.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<UserModel>), StatusCodes.Status200OK)]
    public IActionResult GetUsers()
    {
        return Ok(_userService.GetUsers());
    }

    /// <summary>
    /// Signs in by name. A new name creates a new user.
    /// </summary>
    /// <param name="request">The user's name and photo.</param>
    /// <returns>An access token and a refresh token.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(TokenModel), StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateUsers([FromBody] CreateUserModel request)
    {
        return Ok(await _userService.CreateUser(request));
    }

    /// <summary>
    /// Changes the signed-in user's name or photo.
    /// </summary>
    /// <param name="request">The new name and photo.</param>
    /// <returns>The updated user.</returns>
    [Authorize]
    [HttpPut]
    [ProducesResponseType(typeof(UserModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUsers([FromBody] UpdateUserModel request)
    {
        var user = await _userService.UpdateUser(request);
        return user is null ? NotFound() : Ok(user);
    }

    /// <summary>
    /// Issues a new access token for a refresh token.
    /// </summary>
    /// <param name="request">The refresh token.</param>
    /// <returns>New tokens.</returns>
    [HttpPost("refreshToken")]
    [ProducesResponseType(typeof(TokenModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult RefreshToken([FromBody] RefreshUserTokenModel request)
    {
        var token = _userService.RefreshUserToken(request);
        return token is null ? Unauthorized() : Ok(token);
    }
}
