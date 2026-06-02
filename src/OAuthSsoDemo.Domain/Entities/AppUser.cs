namespace OAuthSsoDemo.Domain.Entities;

// Represents a user account in our system, created from an external SSO login
// (e.g. Google) or the dev login. We never store a password here - the
// external provider is responsible for verifying the person.
public class AppUser
{
    public int Id { get; set; }

    // Which provider authenticated them, e.g. "Google" or "Dev".
    public string Provider { get; set; } = string.Empty;

    // The provider's stable unique id for this user (their "subject").
    public string ProviderKey { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    // Updated every time they sign in - proves we are reading/writing SQL.
    public int LoginCount { get; set; }
    public DateTime FirstLoginUtc { get; set; }
    public DateTime LastLoginUtc { get; set; }
}
