using Mediator;
using Oggio.Application.Households;
using System.Security.Cryptography;
namespace Oggio.Api;

public static class HouseholdEndpoints
{
    public static void MapHouseholds(this WebApplication app)
    {
        app.MapPost("/api/household", async (HttpContext context, IMediator bus, CancellationToken token) =>
        {
            var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var session = await bus.Send(new OpenHousehold(BrowserSession.Current(context), BrowserSession.Hash(raw)), token);
            if (session.Created) context.Response.Cookies.Append(BrowserSession.Cookie, raw, BrowserSession.Options);
            return TypedResults.Ok(session.State);
        });
        app.MapGet("/api/household", async (HttpContext context, IMediator bus, CancellationToken token) =>
            TypedResults.Ok(await bus.Send(new GetHousehold(context.Require()), token)));
        app.MapPut("/api/steps/{key}", async (string key, string[] values, HttpContext context, IMediator bus, CancellationToken token,
            bool returnToHousehold = false) =>
            TypedResults.Ok(await bus.Send(new SaveStep(context.Require(), key, values, returnToHousehold), token)));
        app.MapDelete("/api/household", async (HttpContext context, IMediator bus, CancellationToken token) =>
        {
            await bus.Send(new DeleteHousehold(context.Require()), token);
            context.Response.Cookies.Delete(BrowserSession.Cookie, new CookieOptions { Secure = true, Path = "/" });
            return TypedResults.NoContent();
        });
    }
}
