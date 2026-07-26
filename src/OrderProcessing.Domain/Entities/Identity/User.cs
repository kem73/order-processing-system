using OrderProcessing.Domain.Enums;
using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Domain.Entities.Identity;

public sealed class User : AggregateRoot, IAuditableEntity
{
    public Email Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }
    public string? CreatedBy { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public string? UpdatedBy { get; private set; }

    private readonly List<RefreshToken> _refreshTokens = [];
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    private User() { }

    public static User Create(Email email, string passwordHash, string firstName, string lastName, UserRole role)
    {
        return new User
        {
            Email = email,
            PasswordHash = passwordHash,
            FirstName = firstName,
            LastName = lastName,
            Role = role,
            CreatedAt = DateTime.UtcNow
        };
    }

    public string FullName => $"{FirstName} {LastName}";

    public RefreshToken IssueRefreshToken(string token, DateTime expiresAt, string? createdByIp)
    {
        var refreshToken = RefreshToken.Create(Id, token, expiresAt, createdByIp);
        _refreshTokens.Add(refreshToken);
        return refreshToken;
    }

    public void RevokeRefreshToken(string token, string? revokedByIp)
    {
        var refreshToken = _refreshTokens.SingleOrDefault(rt => rt.Token == token);
        refreshToken?.Revoke(revokedByIp);
    }

    public void RevokeAllRefreshTokens(string? revokedByIp)
    {
        foreach (var token in _refreshTokens.Where(t => t.IsActive))
            token.Revoke(revokedByIp);
    }

    public void Deactivate() => IsActive = false;
}

public sealed class RefreshToken : Entity
{
    public Guid UserId { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string? CreatedByIp { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? RevokedByIp { get; private set; }

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsRevoked => RevokedAt.HasValue;
    public bool IsActive => !IsRevoked && !IsExpired;

    private RefreshToken() { }

    public static RefreshToken Create(Guid userId, string token, DateTime expiresAt, string? createdByIp) =>
        new()
        {
            UserId = userId,
            Token = token,
            ExpiresAt = expiresAt,
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = createdByIp
        };

    public void Revoke(string? revokedByIp)
    {
        RevokedAt = DateTime.UtcNow;
        RevokedByIp = revokedByIp;
    }
}
