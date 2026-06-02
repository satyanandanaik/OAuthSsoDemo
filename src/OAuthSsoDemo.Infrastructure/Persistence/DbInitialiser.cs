using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace OAuthSsoDemo.Infrastructure.Persistence;

public static class DbInitialiser
{
    // Ensures the SQL Server database + tables exist. Accounts are created on
    // demand at login, so there is nothing to seed here.
    public static async Task InitialiseAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
    }
}
