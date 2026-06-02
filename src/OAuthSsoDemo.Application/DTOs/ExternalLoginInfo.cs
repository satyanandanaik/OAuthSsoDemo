namespace OAuthSsoDemo.Application.DTOs;

// Provider-neutral snapshot of who just signed in. The Web layer maps Google
// (or dev) claims into this shape so the Application layer stays generic.
public record ExternalLoginInfo(string Provider, string ProviderKey, string Email, string DisplayName);
