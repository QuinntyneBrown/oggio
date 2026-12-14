# Household data in Oggio

Oggio uses a browser cookie to resume a household. **Anyone using the same
browser profile can read, change or delete that household.** There is no
password, sign-in or account recovery. Use fictional details when trying
the app or reporting a bug.

## What Oggio stores

| Where | Data and purpose |
| --- | --- |
| Browser cookie | A random token identifies the household for up to a year. The [API](backend/src/Oggio.Api/BrowserSession.cs) uses a hash of the token to find the saved record. |
| Current tab | Draft answers in session storage let you reload an unfinished setup question. |
| This device | If you choose Light or Dark, local storage keeps that theme choice. It holds no household details. |
| Server database | Submitted names, ages, interests, optional faith preference, travel settings, approximate home location, time zone and weekly plans help select outings. The record also tracks where to resume setup. |

When you type your home city or postal code, the API uses a
[local place catalog](backend/src/Oggio.Infrastructure/catalog.json) to look
it up. It saves coordinates and a time zone in place of the typed home
location. If you choose device location, the browser rounds the coordinates
to two decimal places before sending them. Text you enter as a weekly plan’s
location is stored with that plan.

## Who receives the information

The discovery job reads [public calendars](docs/sources.md) independently
of household requests. The API matches listings to the household. Opening
a listing takes you to the publisher’s website, where its own privacy
practices apply.

In Ahead, the browser asks Oggio for a 7 or 30 day window of matching
events. It searches those results locally. The public page at `/explore`
doesn't require a household. The Toronto city file and separate files for
Ajax, Brampton, Cambridge, Hamilton, Middlesex County, Oakville and
Waterloo libraries contain public facts.
The browser can cache these files and requests them without cookies.

**Check calendars** can connect your browser directly to the sites named
beside the button. **Check next Togather page** requests one more page from
Togather using its page token. Those sites see your IP address, the site's origin and
the requested calendar, which can identify the selected area, category
or dates. The requests omit cookies and the referring page. Oggio sends
no household answers, coordinates, search text or files to them. Opening
a link, including a link to save a Has Things calendar, is a separate
visit to that site.

Saved files are parsed in the browser. Oggio doesn't upload them, execute
embedded scripts, or follow links while importing. Searches and imported
events live in memory. Close the tab to release them. Downloads and any
pages you open may appear in your browser history.

**Ask on-device AI** gives the local model your typed query, the date
range and limited data such as topic counts, times, prices and travel
minutes. The model cannot request URLs or read the household. Anything
you type yourself is part of the query. No remote model receives it.
See [how the tools work](docs/discovery.md#on-device-search).

On supported browsers, **Rephrase on this device** uses an
[already installed model](frontend/projects/today/src/lib/local-reasons.ts)
to rewrite the explanation for a pick. The explanation can include names
and interests. Oggio keeps the original wording if the model is unavailable.

A local checkout uses SQLite by default. The [Azure deployment](docs/deployment.md)
uses Azure SQL and can send server telemetry to Application Insights. Ask
the operator of a hosted instance about access to logs, backups and retention.

## Delete a household

1. In the original browser profile, open **Household → Your data → Delete
   everything**. During setup, open **Privacy** instead.
2. Confirm **Delete everything**. This removes the saved household and plans,
   clears its cookie, removes drafts from the current tab and forgets the theme
   choice.
3. Close any other Oggio tabs that might still display information or hold
   separate drafts.

Deleting the cookie alone leaves the household on the server and loses your
access to it. If you suspect an unintended disclosure, follow the
[private reporting instructions](SECURITY.md).
