# OAuthSsoDemo — OAuth 2.0 + SSO + Clean Architecture + SQL Server

An ASP.NET Core web app showing **OAuth** ("Sign in with Google") and **SSO**
(a shared login cookie), where each login is **persisted to MS SQL Server**
through **EF Core**, all organised with **Clean Architecture**.

## Clean Architecture layout

```
src/
  OAuthSsoDemo.Domain          # AppUser entity. No framework dependencies.
  OAuthSsoDemo.Application      # IUserRepository, IUserAccountService, DTOs.
  OAuthSsoDemo.Infrastructure   # EF Core DbContext + repository (SQL Server).
  OAuthSsoDemo.Web             # Cookie + Google auth, endpoints, DI root.
```

## Concepts

- **OAuth 2.0** — we don't take your password; Google verifies you and redirects
  back to `/signin-google` with proof of who you are.
- **SSO** — once verified we create a **cookie**; every page trusts that single
  session. (Swap `AddGoogle` for Microsoft/Okta/etc. to add more providers.)
- **Persistence** — on every login we upsert an `AppUser` row and increment a
  `LoginCount`, so you can literally watch SQL Server update.

## Database

- Provider: **SQL Server** (`(localdb)\MSSQLLocalDB`) via EF Core.
- Connection string: `appsettings.json` → `ConnectionStrings:Default`.
- The `OAuthSsoDemo` database/tables are created automatically on startup.
- Accounts are created on demand at first login (no seeding needed).

## Run

```bash
cd OAuthSsoDemo
dotnet run --project src/OAuthSsoDemo.Web
```

Open `http://localhost:5179`. Two options:

1. **Dev login** — works immediately, no setup. Creates/updates a SQL `AppUser`.
2. **Sign in with Google** — enabled once you add credentials (below).

## Pages

| Route             | Purpose                                                  |
|-------------------|----------------------------------------------------------|
| `/`               | Login status + options                                   |
| `/login/google`   | Start Google OAuth                                       |
| `/login/complete` | Google returns here; account is saved to SQL             |
| `/login/dev`      | Fake SSO login (no OAuth); account saved to SQL          |
| `/profile`        | Protected; shows the account **read live from SQL**      |
| `/logout`         | Clears the SSO cookie                                     |

## Enable real Google login (optional)

1. <https://console.cloud.google.com/apis/credentials> → create an
   **OAuth client ID** (Web application).
2. Authorized redirect URI (exactly): `http://localhost:5179/signin-google`
3. Put the values in `appsettings.json`:

```json
"Authentication": {
  "Google": { "ClientId": "YOUR_ID", "ClientSecret": "YOUR_SECRET" }
}
```

4. `dotnet run` again — the Google link becomes active.

## Verified behaviour

- First dev login → `AppUser` row created with `LoginCount = 1`.
- Log out and log in again → same row, `LoginCount = 2` (read back from SQL).
- `/profile` is inaccessible without the SSO cookie (redirects home).
