using System.Security.Claims;
using HaulSync.Components;
using HaulSync.Data;
using HaulSync.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddHttpContextAccessor();

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
var authBuilder = builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = GoogleDefaults.AuthenticationScheme;
}).AddCookie(options =>
{
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authBuilder.AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.CallbackPath = "/signin-google";
        options.CorrelationCookie.SameSite = SameSiteMode.Lax;
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Scope.Add("email");
        options.Scope.Add("profile");
    });
}
builder.Services.AddAuthorization();

// ADO.NET data layer + business services (one set per browser tab / Blazor circuit)
builder.Services.AddSingleton<Db>();
builder.Services.AddSingleton<LiveBus>();
builder.Services.AddScoped<Store>();
builder.Services.AddScoped<MatchingService>();
builder.Services.AddScoped<AgreementService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddSingleton<OtpService>();
builder.Services.AddScoped<SessionState>();

var app = builder.Build();

// fill the empty tables with the same demo data the HTML version had
using (var scope = app.Services.CreateScope())
    DbSeeder.EnsureSeeded(scope.ServiceProvider.GetRequiredService<Db>());

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Error");
var fwdOpts = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto };
fwdOpts.KnownIPNetworks.Clear();
fwdOpts.KnownProxies.Clear();
app.UseForwardedHeaders(fwdOpts);
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapGet("/auth/google", async (IAuthenticationSchemeProvider schemes) =>
{
    if (await schemes.GetSchemeAsync(GoogleDefaults.AuthenticationScheme) is null)
        return Results.Redirect("/?err=google-not-configured");

    return Results.Challenge(
        new AuthenticationProperties { RedirectUri = "/auth/google-callback" },
        [GoogleDefaults.AuthenticationScheme]);
});

app.MapGet("/auth/google-callback", (HttpContext ctx, Store store) =>
{
    var email = ctx.User.FindFirstValue(ClaimTypes.Email);
    if (string.IsNullOrWhiteSpace(email))
        return Results.Redirect("/?err=google-no-email");

    var existing = store.UserByEmail(email);
    return Results.Redirect(existing != null ? "/" : "/?googleSignup=1");
});

app.MapGet("/auth/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
});

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
