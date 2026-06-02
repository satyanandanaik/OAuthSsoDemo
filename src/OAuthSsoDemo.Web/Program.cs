using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using OAuthSsoDemo.Application.Abstractions;
using OAuthSsoDemo.Application.DTOs;
using OAuthSsoDemo.Application.Services;
using OAuthSsoDemo.Infrastructure;
using OAuthSsoDemo.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// --- Clean Architecture composition root --------------------------------
builder.Services.AddScoped<IUserAccountService, UserAccountService>();
builder.Services.AddInfrastructure(builder.Configuration);

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
var googleConfigured = !string.IsNullOrWhiteSpace(googleClientId)
                       && !string.IsNullOrWhiteSpace(googleClientSecret);

// Cookie = the SSO session. Google = the external OAuth provider.
var authBuilder = builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    })
    .AddCookie();

if (googleConfigured)
{
    authBuilder.AddGoogle(options =>
    {
        options.ClientId = googleClientId!;
        options.ClientSecret = googleClientSecret!;
        // Add this exact URL to Google Cloud "Authorized redirect URIs":
        //   http://localhost:5179/signin-google
        options.CallbackPath = "/signin-google";
    });
}

builder.Services.AddAuthorization();

var app = builder.Build();

// Create the SQL Server database / tables if they do not exist yet.
await DbInitialiser.InitialiseAsync(app.Services);

app.UseAuthentication();
app.UseAuthorization();

// --- HOME ---------------------------------------------------------------
app.MapGet("/", (HttpContext ctx) =>
{
    if (ctx.User.Identity?.IsAuthenticated == true)
    {
        return Html("OAuth + SSO Demo", $"""
            <p>You are signed in as <b>{Enc(ctx.User.Identity!.Name)}</b>.</p>
            <p><a href="/profile">View your profile</a> &nbsp;|&nbsp; <a href="/logout">Log out</a></p>
            """);
    }

    var googleLink = googleConfigured
        ? "<a href=\"/login/google\">Sign in with Google (real OAuth)</a>"
        : "<span style=\"color:#999\">Sign in with Google (add credentials in appsettings.json to enable)</span>";

    return Html("OAuth + SSO Demo", $"""
        <p>You are <b>not</b> signed in.</p>
        <ul>
          <li>{googleLink}</li>
          <li><a href="/login/dev">Dev login (fake SSO, no setup needed)</a></li>
        </ul>
        """);
});

// --- GOOGLE OAUTH: step 1, redirect to Google ---------------------------
app.MapGet("/login/google", () =>
    Results.Challenge(
        new AuthenticationProperties { RedirectUri = "/login/complete" },
        new[] { GoogleDefaults.AuthenticationScheme }));

// --- GOOGLE OAUTH: step 2, Google sent us back; persist the user --------
app.MapGet("/login/complete", async (HttpContext ctx, IUserAccountService accounts) =>
{
    if (ctx.User.Identity?.IsAuthenticated != true)
        return Results.Redirect("/");

    var info = new ExternalLoginInfo(
        Provider: "Google",
        ProviderKey: ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown",
        Email: ctx.User.FindFirstValue(ClaimTypes.Email) ?? "",
        DisplayName: ctx.User.Identity!.Name ?? "");

    var user = await accounts.RecordLoginAsync(info);
    await ReSignInAsync(ctx, user.Id, user.DisplayName, user.Email, user.Provider);
    return Results.Redirect("/profile");
});

// --- DEV LOGIN: persist a fake user, no OAuth needed --------------------
app.MapGet("/login/dev", async (HttpContext ctx, IUserAccountService accounts) =>
{
    var info = new ExternalLoginInfo("Dev", "dev-001", "dev@example.com", "Dev User");
    var user = await accounts.RecordLoginAsync(info);
    await ReSignInAsync(ctx, user.Id, user.DisplayName, user.Email, user.Provider);
    return Results.Redirect("/profile");
});

// --- PROFILE: protected; reads the account back from SQL ----------------
app.MapGet("/profile", async (HttpContext ctx, IUserRepository users) =>
{
    if (ctx.User.Identity?.IsAuthenticated != true)
        return Results.Redirect("/");

    var id = int.Parse(ctx.User.FindFirstValue("appUserId")!);
    var user = await users.GetByIdAsync(id);
    if (user is null) return Results.Redirect("/logout");

    var body = $"""
        <p>This page is protected by the SSO cookie. The data below is read live from SQL Server.</p>
        <table border="1" cellpadding="6" cellspacing="0">
          <tr><th align="left">Field</th><th align="left">Value</th></tr>
          <tr><td>Id</td><td>{user.Id}</td></tr>
          <tr><td>Provider</td><td>{Enc(user.Provider)}</td></tr>
          <tr><td>Display name</td><td>{Enc(user.DisplayName)}</td></tr>
          <tr><td>Email</td><td>{Enc(user.Email)}</td></tr>
          <tr><td><b>Login count</b></td><td><b>{user.LoginCount}</b> (re-login to watch it grow)</td></tr>
          <tr><td>First login (UTC)</td><td>{user.FirstLoginUtc:u}</td></tr>
          <tr><td>Last login (UTC)</td><td>{user.LastLoginUtc:u}</td></tr>
        </table>
        <p style="margin-top:16px"><a href="/">Home</a> &nbsp;|&nbsp; <a href="/logout">Log out</a></p>
        """;

    return Html("Your profile", body);
});

// --- LOGOUT -------------------------------------------------------------
app.MapGet("/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
});

app.Run();

// --- helpers ------------------------------------------------------------

// (Re)issues the SSO cookie carrying our own DB user id so later requests
// can load the account without touching the provider again.
static async Task ReSignInAsync(HttpContext ctx, int appUserId, string name, string email, string provider)
{
    var claims = new List<Claim>
    {
        new("appUserId", appUserId.ToString()),
        new(ClaimTypes.Name, name),
        new(ClaimTypes.Email, email),
        new("provider", provider)
    };
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
}

static IResult Html(string title, string body)
{
    const string css = "body{font-family:system-ui,Arial,sans-serif;max-width:680px;margin:40px auto;padding:0 16px;line-height:1.5}";
    var page = "<!doctype html><html><head><meta charset=\"utf-8\"><title>" + Enc(title) +
               "</title><style>" + css + "</style></head><body><h1>" + Enc(title) +
               "</h1>" + body + "</body></html>";
    return Results.Content(page, "text/html");
}

static string Enc(string? value) => HtmlEncoder.Default.Encode(value ?? "");
