using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SignalR.Api.Configuration;
using SignalR.Api.UserModule.Models;
using SignalR.Api.UserModule.Models.Entities;

namespace SignalR.Api.UserModule.Services;

/// <summary>
/// Signs users in and manages their profile.
/// </summary>
public class UserService : IUserService
{
    private readonly IDataContext _context;
    private readonly ICurrentUser _currentUser;
    private readonly JwtOptions _jwtOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserService"/> class.
    /// </summary>
    /// <param name="context">The data context.</param>
    /// <param name="currentUser">The current user.</param>
    /// <param name="jwtOptions">The token settings.</param>
    public UserService(IDataContext context, ICurrentUser currentUser, JwtOptions jwtOptions)
    {
        _context = context;
        _currentUser = currentUser;
        _jwtOptions = jwtOptions;
    }

    /// <inheritdoc/>
    public async Task<TokenModel> CreateUser(CreateUserModel request)
    {
        var normalizedName = request.FullName.ToUpperInvariant();

        var user = await _context.Users.FirstOrDefaultAsync(x => x.FullNameNormalized == normalizedName);
        if (user == null)
        {
            user = new User(fullName: request.FullName, photoUrl: request.PhotoUrl);
            _context.Users.Add(user);

            // Save first, so the database gives the user an ID for the token.
            await _context.SaveChangesAsync();
        }

        var token = new Token(user.Id, Guid.NewGuid().ToString());
        _context.Tokens.Add(token);
        await _context.SaveChangesAsync();

        return PrepareToken(user, token.RefreshToken);
    }

    /// <inheritdoc/>
    public IEnumerable<UserModel> GetUsers()
    {
        return _context.Users
            .OrderBy(x => x.Id)
            .Select(x => new UserModel { Id = x.Id, FullName = x.FullName, PhotoUrl = x.PhotoUrl });
    }

    /// <inheritdoc/>
    public Task<UserModel?> GetUser(int userId)
    {
        return _context.Users
            .Where(x => x.Id == userId)
            .Select(x => new UserModel { Id = x.Id, FullName = x.FullName, PhotoUrl = x.PhotoUrl })
            .FirstOrDefaultAsync();
    }

    /// <inheritdoc/>
    public async Task<UserModel?> UpdateUser(UpdateUserModel request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == _currentUser.Id);
        if (user == null)
        {
            return null;
        }

        user.SetFullName(request.FullName);
        user.PhotoUrl = request.PhotoUrl;

        await _context.SaveChangesAsync();

        return new UserModel { Id = user.Id, FullName = user.FullName, PhotoUrl = user.PhotoUrl };
    }

    /// <inheritdoc/>
    public TokenModel? RefreshUserToken(RefreshUserTokenModel request)
    {
        var existedToken = _context.Tokens.FirstOrDefault(x => x.RefreshToken == request.RefreshToken);
        if (existedToken == null || existedToken.IsExpired)
        {
            return null;
        }

        var user = _context.Users.FirstOrDefault(x => x.Id == existedToken.TokenUserId);
        if (user == null)
        {
            return null;
        }

        return PrepareToken(user, request.RefreshToken);
    }

    private TokenModel PrepareToken(User user, string refreshToken)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SecretKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        // SignalR uses NameIdentifier as Context.UserIdentifier.
        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
            ],
            expires: DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes),
            signingCredentials: credentials);

        return new TokenModel
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            RefreshToken = refreshToken,
        };
    }
}
