using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Oggio.Application;
using Oggio.Application.Carousels;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Carousels;
using Oggio.Infrastructure.Scores;

namespace Oggio.Api;

internal static class AdminServices
{
    public const string Cookie = "__Host-oggio-admin";
    public const string Denied = "__Host-oggio-denied";
    public static bool Configured(IConfiguration config) =>
        DirectoryEntry.ValidEmail(config["Admin:Owner"]) &&
        !string.IsNullOrWhiteSpace(config["Admin:Google:ClientId"]) &&
        !string.IsNullOrWhiteSpace(config["Admin:Google:ClientSecret"]);

    public static void AddOggioAdmin(this IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<AdminDirectory>();
        services.AddScoped<FilmFeed>();
        services.AddKeyedSingleton("tmdb", (_, _) => new HttpClient(new SocketsHttpHandler
        {
            AllowAutoRedirect = false, UseCookies = false, PooledConnectionLifetime = TimeSpan.FromMinutes(10)
        }) { MaxResponseContentBufferSize = 1024 * 1024, Timeout = TimeSpan.FromSeconds(15) });
        services.AddSingleton(provider => new Oggio.Infrastructure.Discovery.TmdbReader(
            provider.GetRequiredKeyedService<HttpClient>("tmdb")));
        services.AddScoped<AdminCatalogue>();
        services.AddScoped<Oggio.Application.Events.IEventPhotos, CataloguePhotos>();
        services.AddScoped<Oggio.Application.Collections.EventSources>();
        services.AddScoped<Oggio.Application.Collections.CollectionSources>();
        services.AddScoped<CarouselVisibility>();
        services.AddScoped<AdminCarousels>();
        services.AddScoped<CarouselSources>();
        services.AddScoped<Email.CollectionMail>();
        services.AddScoped<Oggio.Application.Collections.ICollectionMail>(provider => provider.GetRequiredService<Email.CollectionMail>());
        services.AddScoped<Email.CollectionSignups>();
        services.AddScoped<Email.CollectionTokens>();
        services.AddScoped<Email.CollectionUpdates>();
        services.AddSingleton<Email.CollectionUpdateJob>();
        services.AddScoped<AdminCollections>();
        services.AddScoped<AdminRestaurants>();
        services.AddScoped<AdminTags>();
        services.AddScoped<PublicRestaurants>();
        services.AddSingleton<CollectionSchedule>();
        services.AddSingleton<Invitations>();
        services.AddScoped<ScoreStore>();
        services.AddScoped<AdminScores>();
        services.AddSingleton<RescoreLimits>();
        // A separate client keeps the model credential off publisher requests.
        services.AddKeyedSingleton("scoring", (_, _) =>
        {
            var http = DataServices.SourceClient();
            http.MaxResponseContentBufferSize = 64 * 1024;
            return http;
        });
        services.AddScoped(provider => ScoreModel.Configured(config["Scoring:Endpoint"], config["Scoring:Model"],
            config["Scoring:Key"], () => provider.GetRequiredKeyedService<HttpClient>("scoring"))!);
        // Carousel suggestions stay off until Carousels:Suggestions is set. They share the scoring service.
        services.AddScoped(provider => ChatCarouselModel.Configured(config.GetValue<bool>("Carousels:Suggestions"),
            config["Scoring:Endpoint"], config["Scoring:Model"], config["Scoring:Key"],
            () => provider.GetRequiredKeyedService<HttpClient>("scoring")));
        services.AddScoped<IModelBudget>(provider => new ModelBudget(provider.GetRequiredService<ScoreStore>(),
            provider.GetRequiredService<TimeProvider>(),
            config.GetValue<int?>("Scoring:MonthlyCalls") is { } monthly ? new ScoreBudget(monthly) : null));
        services.AddScoped<CarouselAdvisor>();
        services.AddScoped<SuggestionStore>();
        services.AddScoped<SuggestCarousels>();
        services.AddScoped<TopUpCarousels>();
        services.AddScoped<AdminSuggestions>();
        services.AddSingleton<SuggestionLimits>();
        // Its own client: the Gemini key goes to no other host (L2-366 criterion 2). Pictures are large.
        services.AddKeyedSingleton("images", (_, _) => new HttpClient(new SocketsHttpHandler
        {
            AllowAutoRedirect = false, UseCookies = false, PooledConnectionLifetime = TimeSpan.FromMinutes(10)
        }) { MaxResponseContentBufferSize = 32 * 1024 * 1024, Timeout = TimeSpan.FromSeconds(100) });
        services.AddScoped<GeneratedImages>();
        var authentication = services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = Cookie;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = false;
                options.Events.OnValidatePrincipal = async context =>
                {
                    // Every authenticated request checks membership again. A
                    // removed account loses access even with an unexpired ticket.
                    var directory = context.HttpContext.RequestServices.GetRequiredService<AdminDirectory>();
                    var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (!Configured(config) || await directory.Current(id) is null)
                        context.RejectPrincipal();
                };
            });
        if (!Configured(config)) return;

        // Both the Google round trip and the admin session can cross replicas.
        services.AddDataProtection().SetApplicationName("Oggio.Admin").PersistKeysToDbContext<FamilyDb>();
        authentication.AddGoogle(options =>
        {
            options.ClientId = config["Admin:Google:ClientId"]!;
            options.ClientSecret = config["Admin:Google:ClientSecret"]!;
            options.CallbackPath = "/api/admin/google/callback";
            options.UsePkce = true;
            options.ClaimActions.MapJsonKey("verified", "email_verified");
            options.Events.OnTicketReceived = async context =>
            {
                var http = context.HttpContext;
                var user = context.Principal!;
                var email = user.FindFirstValue(ClaimTypes.Email);
                var subject = user.FindFirstValue(ClaimTypes.NameIdentifier);
                var directory = http.RequestServices.GetRequiredService<AdminDirectory>();
                var verified = bool.TryParse(user.FindFirstValue("verified"), out var flag) && flag;
                var member = verified ? await directory.Admit(email, subject, user.Identity?.Name) : null;
                if (member is null)
                {
                    context.HandleResponse();
                    await http.SignOutAsync();
                    if (DirectoryEntry.ValidEmail(email))
                    {
                        var protector = http.RequestServices.GetRequiredService<IDataProtectionProvider>()
                            .CreateProtector(Denied).ToTimeLimitedDataProtector();
                        http.Response.Cookies.Append(Denied, protector.Protect(email!, TimeSpan.FromMinutes(2)),
                            new CookieOptions { Path = "/", Secure = true, HttpOnly = true,
                                SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromMinutes(2) });
                    }
                    http.Response.Redirect("/sign-in?state=denied");
                    return;
                }
                // Store only our random membership identifier in the ticket.
                if (http.Request.Cookies.ContainsKey(Denied))
                    http.Response.Cookies.Delete(Denied, new CookieOptions { Secure = true });
                context.Principal = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, member.Id)], CookieAuthenticationDefaults.AuthenticationScheme));
                context.ReturnUri = "/events";
            };
            options.Events.OnRemoteFailure = context =>
            {
                context.HandleResponse();
                context.Response.Redirect("/sign-in?state=error");
                return Task.CompletedTask;
            };
        });
    }
}

// The custom header forces non-same-origin browsers to preflight, including
// multipart uploads from sibling origins. No admin endpoint enables CORS.
[AttributeUsage(AttributeTargets.Class)]
internal sealed class AdminWritesAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;
        if (!HttpMethods.IsGet(request.Method) && request.Headers["X-Oggio-Admin"] != "1")
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
    }
}
