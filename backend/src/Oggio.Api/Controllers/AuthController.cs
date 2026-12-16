using MediatR;
using Microsoft.AspNetCore.Mvc;
using Oggio.Api.Accounts;
using Oggio.Application;
using Oggio.Application.Households;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api.Controllers;

/// <summary>
/// Optional family accounts with Google (L1-028). A household never needs one: every failure here
/// leaves the browser's household as it was.
/// </summary>
[ApiController]
public sealed class AuthController(AccountStore accounts, GoogleSignIn google, IWebHostEnvironment environment,
    SignInStarts starts, SignInReturns returns, SignOuts signOuts, CreationLimiter households, IMediator bus,
    ILogger<AuthController> logger) : ControllerBase
{
    private const string TooMany = "Too many tries. Wait a minute, then try again.";

    public sealed record Start(string? Mode, string? ReturnTo, bool Another = false);

    /// <summary>What the sign-in page needs before Google is involved. It names no account.</summary>
    [HttpGet("api/auth/state")]
    public async Task<IActionResult> State(CancellationToken token)
    {
        var held = google.Configured && AccountCookies.Read(HttpContext, AccountCookies.Attempt) is { } browser
            ? await accounts.Held(browser, token) : null;
        return Ok(new { configured = google.Configured, pendingEmail = held?.Email });
    }

    /// <summary>L2-161: starts one attempt and answers with Google's address for it.</summary>
    [HttpPost("api/auth/google/start")]
    public async Task<IActionResult> Begin(Start start, CancellationToken token)
    {
        if (start.Mode is not ("sign-up" or "sign-in")) return Problem(statusCode: 400, detail: "Check your answer.");
        if (!google.Configured) return Problem(statusCode: 503, detail: "Google sign-in isn’t available yet.");
        if (starts.TrySpend(CreationLimiter.Address(HttpContext)) is { } wait) return SignInLimited(wait);
        // L2-157: choosing another Google account drops the identity that was being held.
        if (AccountCookies.Read(HttpContext, AccountCookies.Attempt) is { } earlier) await accounts.Drop(earlier, token);
        var (browser, state, nonce, verifier) = (AccountCookies.New(), GoogleSignIn.Random(), GoogleSignIn.Random(), GoogleSignIn.Random());
        await accounts.Begin(BrowserSession.Hash(state), BrowserSession.Hash(browser), nonce, verifier,
            start.Mode == "sign-up", ReturnAddress.Sanitize(start.ReturnTo), token);
        Response.Cookies.Append(AccountCookies.Attempt, browser, AccountCookies.AttemptOptions);
        return Ok(new { url = google.Address(AccountServices.Callback(Request, environment), state, nonce, verifier, start.Another) });
    }

    /// <summary>
    /// L2-158: distinguish a failed Google check, too many attempts and a problem at Oggio.
    /// </summary>
    [HttpGet("/auth/google/callback")]
    public async Task<IActionResult> Return([FromQuery] string? state, [FromQuery] string? code, [FromQuery] string? error,
        CancellationToken token)
    {
        Response.Headers.CacheControl = "no-store";
        if (returns.TrySpend(CreationLimiter.Address(HttpContext)) is { } wait) return SignInLimited(wait);
        try { return await Finish(state, code, error, token); }
        catch (RateLimitedException ex) { return SignInLimited(ex.RetryAfter); }
        catch (Exception) when (!token.IsCancellationRequested)
        {
            // A failed sign-in must not replace an existing household or log the callback details.
            Response.Headers.Remove("Set-Cookie");
            logger.SignInStopped("server");
            return WantsPage() ? Redirect("/sign-in?state=failing")
                : Problem(statusCode: 500, detail: "Couldn’t sign you in right now. Please try again in a moment.");
        }
    }

    private async Task<IActionResult> Finish(string? state, string? code, string? error, CancellationToken token)
    {
        // L2-164: without the cookie of the attempt, Google is never called.
        if (!google.Configured || AccountCookies.Read(HttpContext, AccountCookies.Attempt) is not { } browser ||
            state is not { Length: > 0 and <= 128 } ||
            await accounts.Take(BrowserSession.Hash(state), browser, token) is not { } attempt)
            return Stopped("attempt", "/sign-in");
        var page = attempt.SignUp ? "/sign-up" : "/sign-in";
        // L2-156: closing the window or choosing Cancel at Google comes back as access_denied.
        if (error == "access_denied") return Redirect(page + "?state=cancelled");
        if (error != null || code is not { Length: > 0 and <= 2048 }) return Stopped("answer", page);
        var person = await google.Redeem(code, attempt.Verifier, AccountServices.Callback(Request, environment), attempt.Nonce, token);
        if (person == null) return Stopped("exchange", page);
        var match = await accounts.Match(person, attempt.SignUp,
            (account, created, ct) => Open(account, created, attempt.ReturnTo, ct), token);
        if (match.Conflict) return Stopped("identity", page);
        if (match.Opened is not { } opened)
        {
            // L2-157: no account is made by signing in. The identity waits for the visitor's choice.
            await accounts.Hold(browser, person, attempt.ReturnTo, token);
            return Redirect("/sign-in?state=no-account");
        }
        SetCookies(opened);
        return Redirect(opened.Next);
    }

    /// <summary>L2-157: "Sign up with {email}" makes the account from the identity Google already gave.</summary>
    [HttpPost("api/auth/pending/accept")]
    public async Task<IActionResult> Accept(CancellationToken token)
    {
        if (!google.Configured || AccountCookies.Read(HttpContext, AccountCookies.Attempt) is not { } browser ||
            await accounts.Held(browser, token) is not { } held)
        {
            logger.SignInStopped("held");
            return Problem(statusCode: 410, detail: "Google sign-in didn’t finish. Please try again.");
        }
        var person = new GoogleIdentity(held.Subject, held.Email, held.Name, held.PictureUrl);
        var match = await accounts.Match(person, true,
            (account, created, ct) => Open(account, created, held.ReturnTo, ct), token, pending: browser);
        if (match.Opened is not { } opened)
        {
            logger.SignInStopped("identity");
            return Problem(statusCode: 410, detail: "Google sign-in didn’t finish. Please try again.");
        }
        SetCookies(opened);
        return Ok(new { opened.Next });
    }

    private void SetCookies(OpenedAccount opened)
    {
        Response.Cookies.Append(AccountCookies.Attempt, "", AccountCookies.Expired);
        if (opened.HouseholdCookie != null)
            Response.Cookies.Append(BrowserSession.Cookie, opened.HouseholdCookie, BrowserSession.Options);
        AccountCookies.Append(Response, opened.Session);
    }

    /// <summary>
    /// L2-157: leaving the choice unmade discards the identity Google gave. It is a POST, so another
    /// site cannot do it, and doing it twice is harmless. The cookie stays: the page sends this as
    /// it leaves, and a new attempt may already have replaced the cookie.
    /// </summary>
    [HttpPost("api/auth/pending/discard")]
    public async Task<IActionResult> Discard(CancellationToken token)
    {
        if (google.Configured && AccountCookies.Read(HttpContext, AccountCookies.Attempt) is { } browser)
            await accounts.Drop(browser, token);
        return NoContent();
    }

    /// <summary>
    /// L2-172: ends this browser's session on the server and clears its cookie. It is a POST, so
    /// another site cannot sign a family out, and signing out twice is harmless.
    /// </summary>
    [HttpPost("api/auth/sign-out")]
    public async Task<IActionResult> SignOut(CancellationToken token)
    {
        if (signOuts.TrySpend(CreationLimiter.Address(HttpContext)) is { } wait) return Limited(wait);
        var session = google.Configured ? AccountCookies.Read(HttpContext, AccountCookies.Session) : null;
        var ended = session != null && await accounts.End(session, "signed-out", token);
        // L2-172: the time, a salted hash of the session and the result. Nothing names the person.
        logger.SignedOut(session, ended ? "ended" : "none");
        Response.Cookies.Append(AccountCookies.Session, "", AccountCookies.Expired);
        Response.Cookies.Append(AccountCookies.SignedIn, "", AccountCookies.SignedInExpired);
        return NoContent();
    }

    /// <summary>
    /// Signs the browser in and says where it goes next. L2-160: a household on this browser joins
    /// a new account, an account's household opens on a browser that has none, and
    /// otherwise the account's household wins and the browser's own is left alone.
    /// </summary>
    private async Task<OpenedAccount> Open(AccountRow account, bool created, string? returnTo, CancellationToken token)
    {
        var mine = await AccountSession.Household(HttpContext);
        if (mine != null && mine != account.HouseholdId && !await accounts.HouseholdExists(mine, token)) mine = null;
        // A signed-out browser can still open a different account's household. Only an
        // anonymous household can join a new account, even when several sign-ups race.
        var target = account.HouseholdId;
        if (created && mine != null && !await accounts.HasOwner(mine, token)) target = mine;
        string? cookie = null;
        string household;
        Journey journey;
        if (await Find(target, token) is { } found)
        {
            (household, journey) = found;
            if (mine == null) cookie = await accounts.Lend(household, token);
        }
        else
        {
            // L2-160: an account with no household starts one at the first setup question.
            var candidate = AccountCookies.New();
            household = BrowserSession.Hash(candidate);
            journey = (await bus.Send(new OpenHousehold(null, household,
                () => households.TrySpend(CreationLimiter.Address(HttpContext))), token)).State;
            if (mine == null) cookie = candidate;
        }
        if (account.HouseholdId != household) await accounts.Attach(account, household, token);
        var raw = await accounts.Issue(account.Id, DeviceName.From(Request.Headers.UserAgent),
            AccountCookies.Read(HttpContext, AccountCookies.Session), token);
        // L2-154: an unfinished household resumes at its question, unless the visitor asked for a page that needs no setup.
        var next = journey.Next is { } question && (returnTo == null || ReturnAddress.NeedsSetup(returnTo))
            ? "/setup/" + question : returnTo ?? "/today";
        return new OpenedAccount(next, raw, cookie);
    }

    private async Task<(string Id, Journey State)?> Find(string? household, CancellationToken token)
    {
        if (household == null) return null;
        try { return (household, await bus.Send(new GetHousehold(household), token)); }
        catch (UnauthorizedAccessException) { return null; }
    }

    /// <summary>
    /// L2-158: the visitor reads one message whatever stopped the sign-in. The log names the check:
    /// no attempt of this browser, Google's own answer, or the exchange and its checks.
    /// </summary>
    private RedirectResult Stopped(string check, string page)
    {
        logger.SignInStopped(check);
        return Redirect(page + "?state=error");
    }

    private bool WantsPage() => Request.GetTypedHeaders().Accept?.Any(type =>
        type.Quality != 0 && type.MediaType.Equals("text/html", StringComparison.OrdinalIgnoreCase)) == true;

    private ObjectResult SignInLimited(TimeSpan wait)
    {
        logger.SignInStopped("limit");
        // A 302 would lose the 429. A browser can still show the alert on the sign-in page.
        if (HttpMethods.IsGet(Request.Method) && WantsPage())
            Response.Headers["Refresh"] = "0; url=/sign-in?state=limited";
        return Limited(wait);
    }

    private ObjectResult Limited(TimeSpan wait)
    {
        Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return Problem(statusCode: StatusCodes.Status429TooManyRequests, detail: TooMany);
    }
}
