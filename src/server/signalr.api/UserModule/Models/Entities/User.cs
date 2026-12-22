using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SignalR.Api.UserModule.Models.Entities;

/// <summary>
/// A chat user. The database creates the ID.
/// </summary>
public class User
{
    /// <summary>
    /// Initializes a new instance of the <see cref="User"/> class.
    /// </summary>
    /// <param name="fullName">The user's full name.</param>
    /// <param name="photoUrl">The address of the user's photo.</param>
    public User(string fullName, string photoUrl)
    {
        SetFullName(fullName);
        PhotoUrl = photoUrl;
    }

    /// <summary>
    /// Gets or sets the user ID.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets the user's full name.
    /// </summary>
    public string FullName { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the full name in capitals, used to find a user by name.
    /// </summary>
    public string FullNameNormalized { get; private set; } = string.Empty;

    /// <summary>
    /// Gets or sets the address of the user's photo.
    /// </summary>
    public string PhotoUrl { get; set; }

    /// <summary>
    /// Sets the full name and its normalized form.
    /// </summary>
    /// <param name="fullName">The user's full name.</param>
    public void SetFullName(string fullName)
    {
        FullName = fullName;
        FullNameNormalized = fullName.ToUpperInvariant();
    }
}

/// <summary>
/// Database configuration for <see cref="User"/>.
/// </summary>
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <inheritdoc/>
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.FullNameNormalized).IsUnique();
    }
}
