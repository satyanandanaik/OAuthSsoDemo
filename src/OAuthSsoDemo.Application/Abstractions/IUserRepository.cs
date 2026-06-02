using OAuthSsoDemo.Domain.Entities;

namespace OAuthSsoDemo.Application.Abstractions;

public interface IUserRepository
{
    Task<AppUser?> FindAsync(string provider, string providerKey, CancellationToken ct = default);
    Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(AppUser user, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
