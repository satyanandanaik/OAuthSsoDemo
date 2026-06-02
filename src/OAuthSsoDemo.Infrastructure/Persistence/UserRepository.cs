using Microsoft.EntityFrameworkCore;
using OAuthSsoDemo.Application.Abstractions;
using OAuthSsoDemo.Domain.Entities;

namespace OAuthSsoDemo.Infrastructure.Persistence;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public UserRepository(AppDbContext db) => _db = db;

    public Task<AppUser?> FindAsync(string provider, string providerKey, CancellationToken ct = default) =>
        _db.Users.FirstOrDefaultAsync(u => u.Provider == provider && u.ProviderKey == providerKey, ct);

    public Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task AddAsync(AppUser user, CancellationToken ct = default) =>
        await _db.Users.AddAsync(user, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
