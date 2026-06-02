using OAuthSsoDemo.Application.DTOs;
using OAuthSsoDemo.Domain.Entities;

namespace OAuthSsoDemo.Application.Services;

public interface IUserAccountService
{
    // Creates the account on first login, or updates it (login count + time)
    // on every subsequent login. Returns the stored account.
    Task<AppUser> RecordLoginAsync(ExternalLoginInfo info, CancellationToken ct = default);
}
