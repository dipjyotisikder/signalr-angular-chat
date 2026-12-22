using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SignalR.Api.UserModule.Models.Entities;

/// <summary>
/// A refresh token, stored so the user can get a new access token without signing in again.
/// </summary>
public class Token
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Token"/> class. It expires in 10 days.
    /// </summary>
    /// <param name="tokenUserId">The ID of the user the token belongs to.</param>
    /// <param name="refreshToken">The refresh token value.</param>
    public Token(int tokenUserId, string refreshToken)
    {
        ExpireAt = DateTime.UtcNow.AddDays(10);
        TokenUserId = tokenUserId;
        RefreshToken = refreshToken;
    }

    /// <summary>The refresh token value. It is also the key.</summary>
    public string RefreshToken { get; set; }

    /// <summary>The ID of the user the token belongs to.</summary>
    public int TokenUserId { get; set; }

    /// <summary>When the token stops working, in UTC.</summary>
    public DateTime ExpireAt { get; private set; }

    /// <summary>Whether the token has expired.</summary>
    public bool IsExpired => ExpireAt <= DateTime.UtcNow;
}

/// <summary>
/// The EF Core configuration for <see cref="Token"/>.
/// </summary>
public class TokenConfiguration : IEntityTypeConfiguration<Token>
{
    /// <inheritdoc/>
    public void Configure(EntityTypeBuilder<Token> builder)
    {
        builder.HasKey(x => x.RefreshToken);
        builder.Property(x => x.RefreshToken).ValueGeneratedNever();
    }
}
