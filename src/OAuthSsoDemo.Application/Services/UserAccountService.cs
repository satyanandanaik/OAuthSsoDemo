using OAuthSsoDemo.Application.Abstractions;
using OAuthSsoDemo.Application.DTOs;
using OAuthSsoDemo.Domain.Entities;

namespace OAuthSsoDemo.Application.Services;

public class UserAccountService : IUserAccountService
{
    private readonly IUserRepository _users;

    public UserAccountService(IUserRepository users) => _users = users;

    public async Task<AppUser> RecordLoginAsync(ExternalLoginInfo info, CancellationToken ct = default)
    {
        var user = await _users.FindAsync(info.Provider, info.ProviderKey, ct);
        var now = DateTime.UtcNow;

        if (user is null)
        {
            user = new AppUser
            {
                Provider = info.Provider,
                ProviderKey = info.ProviderKey,
                Email = info.Email,
                DisplayName = info.DisplayName,
                LoginCount = 1,
                FirstLoginUtc = now,
                LastLoginUtc = now
            };
            await _users.AddAsync(user, ct);
        }
        else
        {
            user.Email = info.Email;
            user.DisplayName = info.DisplayName;
            user.LoginCount += 1;
            user.LastLoginUtc = now;
        }

        await _users.SaveChangesAsync(ct);
        return user;
    }
}
