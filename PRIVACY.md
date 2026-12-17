# Household data in Oggio

Oggio uses a browser cookie to resume a household. **Anyone using the same
browser profile can read, change or delete that household.** An account is
optional. A family can sign in with Google to
open the same household on another browser. Oggio has no password of its own
and no account recovery. Use fictional details when trying the app or
reporting a bug.

## What Oggio stores

| Where | Data and purpose |
| --- | --- |
| Browser cookie | A random token identifies the household for up to a year. The [API](backend/src/Oggio.Api/BrowserSession.cs) uses a hash of the token to find the saved record. |
| Current tab | Draft answers in session storage let you reload an unfinished setup question. |
| This device | If you choose Light or Dark, local storage keeps that theme choice. It holds no household details. |
| Server database | Submitted names, ages, interests, optional faith preference, travel settings, approximate home location, time zone and weekly plans help select outings. We note when each weekly plan was added. The record also tracks where to resume setup. |
| Server database | When you edit Household, Oggio uses a record of today’s picks until the day changes. It holds listing identifiers, times, travel mode and minutes, the previous travel limit, date, time zone, result counts and travel time reserved for existing plans by plan ID. A later edit replaces the expired record. Deleting the household clears it. |
| Server database | When you add an outing, we keep its title, venue, times, link, listing ID and travel minutes with your household. Removing it leaves its plan ID and date so repeat requests work. Plans expire at local midnight. A cleanup job runs every four hours. Deleting your household clears these records. |
| Browser cookies, if you sign in | A random token keeps this browser signed in. A marker that holds no secret tells the page that it is worth asking who is signed in. While you are at Google, a ten-minute cookie ties the attempt to this browser. If you can sign up with the verified email, a fresh cookie protects that choice for up to ten minutes. |
| Server database, if you sign in | Your name, email, the address of your Google photo and Google's identifier for you, with the times you signed up and last signed in. They open the same household wherever you sign in. Oggio keeps no password and none of Google's tokens. |
| Server database, if you sign in | For each signed-in browser, we keep a hash of its token, a device name such as “Safari on iPhone”, the approximate city at sign-in if known, and the times it signed in and was last used. The session holds no IP address or raw browser identification string. It ends after 30 idle days or 90 days in all. |
| Server database, if you turn on email or notifications | Your switches, the email time, and the push address of each device that allowed notifications. Email and push are off until you turn them on. |
| Server database | **Save event** on Today keeps the listing ID and when you saved it. Your household can keep 50 events. Saving another replaces the oldest save. Opening a listing or making a plan never saves it. |
| Server database | **Record date** on Plans keeps a date you used a sitter and when you entered it. We keep up to 20 dates. Each expires after 60 days in your home time zone. A cleanup job runs every four hours. We collect no sitter details. |

Both choices are optional. Oggio uses them only to suggest events on Today.
They stay with your household with or without an account. We keep them out of
Admin, logs and browser storage. The planned **Download my data** file includes
both. Deleting your household or your
account erases both immediately.

When you type your home city or postal code, the API uses a
[local place catalog](backend/src/Oggio.Infrastructure/catalog.json) to look
it up. It saves coordinates and a time zone in place of the typed home
location. If you choose device location, the browser rounds the coordinates
to two decimal places before sending them. Text you enter as a weekly plan’s
location is stored with that plan.

## Who receives the information

The discovery job reads [event listings](docs/sources.md) from publishers
independently of household requests. The API matches listings to the
household. Opening a listing takes you to the publisher’s website, where
its own privacy practices apply.

In Ahead, the browser asks Oggio for a 7 or 30 day window of matching
events. On `/explore`, it asks Oggio for every upcoming event in the area
you choose. Explore doesn't require a household. Its answer is the same for
everyone, and Oggio doesn't add the area to your household. Your browser
can keep the answer for a minute.

Searches and filters run on your device over the events it already has.
What you type isn't sent to Oggio or anyone else. Pages you open may appear
in your browser history.

**Ask on-device AI** gives the local model your typed query, the date
range and limited data such as topic counts, times, prices and travel
minutes. The model cannot request URLs or read the household. Anything
you type yourself is part of the query. No remote model receives it.
See [how the tools work](docs/discovery.md#on-device-search).

On supported browsers, **Rephrase on this device** uses an
[already installed model](frontend/projects/today/src/lib/local-reasons.ts)
to rewrite the explanation for a pick. The explanation can include names
and interests. Oggio keeps the original wording if the model is unavailable.

Signing in sends your browser to Google. Oggio uses your Google account
identifier, name, verified email and, when available, a link to your Google
profile photo. Oggio checks the sign-in response and discards the Google
tokens. It sends Google no household data, loads no Google script and never
posts to Google or reads contacts. Your browser loads the photo directly
from Google without sending the address of the page you’re on. Oggio stores
no copy of the image.

A local checkout uses SQLite by default. The [Azure deployment](docs/deployment.md)
uses Azure SQL and can send server telemetry to Application Insights. Ask
the operator of a hosted instance about access to logs, backups and retention.

## Delete a household

1. In the original browser profile, open **Household → Your data → Delete
   everything**. During setup, open **Privacy** instead.
2. Confirm **Delete everything**. This removes the household, plans, saved events and sitter dates,
   clears its cookie, removes drafts from the current tab and forgets the theme
   choice.
3. Close any other Oggio tabs that might still display information or hold
   separate drafts.

Deleting the cookie alone leaves the household on the server and loses your
access to it. If you suspect an unintended disclosure, follow the
[private reporting instructions](SECURITY.md).

If you signed in, **Delete everything** erases the household and keeps the
account, which stays signed in with no household.

## Optional family accounts

Signing in is never required. A family that does not sign in has no account,
and Oggio makes no call to Google for it.

When you sign up with Google, an anonymous household on this browser joins
your new account and keeps every answer. If it already belongs to another
account, you start a new household. Signing in on a second browser opens
your account's household there. A separate household on that browser stays
on the device, even if you delete your signed-in household.

When you sign in, Oggio estimates the city once using your IP address and a
local copy of the DB-IP City Lite database. IP geolocation by
[DB-IP.com](https://db-ip.com/). The lookup sends no address to an outside
service, saves no IP address and leaves the city blank if it is unknown.
This estimate can be wrong. It stays the same for that session and never
changes the home location you entered for outings.

If your Google account is new to Oggio and the email is unused, signing in
offers you a choice. You have up to ten minutes to sign up with that verified
profile. We hold it on the server. Leaving the page asks the server to discard
it. Even if that request never arrives, the offer expires and the server
clears the profile automatically. No account is created unless you choose
to sign up.

To sign out, open **My Account → Sign out**. The session ends at once. A
separate household you had on this browser reopens after sign-out. Otherwise
this browser keeps access to your household and its picks. Your name and
photo come from Google. Change them there, and Oggio shows the new ones the
next time you sign in.

To remove your account, choose **Delete account** in My Account, described
below.

My Account lists the browsers where you are signed in, with the city at
sign-in when known and when each was last used. You can sign
out all the other ones at once. Your browser's name and
system are kept, never the full text it sends about itself.

### Emails and notifications

These appear in My Account only where the operator has set up delivery.
Both emails and notifications are off until you turn them on, and the time
you turned each on is kept as your consent.

The morning email arrives at the time you choose, if there is a pick. It holds
the picks as Today words them, including a child's first name where the reason
uses it. It never holds a last name, age or birthday. If you want no names in
email, leave it off.

The Sunday look-ahead arrives at 18:00 with the best bet for each day of the
coming week and its place. It holds no names.

For notifications, your browser asks for permission first. You get one when
today's pick is ready and one more if it changes: its title and start time,
with no name. Your browser's push service carries it encrypted and cannot read
it.

Every email has an unsubscribe link that works without signing in. Turning a
switch off stops that message. Turning notifications off, or signing out,
deletes that browser's subscription. Emails carry no tracking. No email or
notification content is sent to a language model or written to logs.

### Planned for accounts

Planned: the download appears in My Account only where the operator has set
it up.

| Where | Data and purpose |
| --- | --- |
| Server database, export | While you wait for a file you asked for: the request, an encrypted copy of the file and a hash of its link. Deleted when the link is used, after 7 days, or with the account. |

The mail provider will receive your Google email and the text of each email.
It receives none of your household answers beyond the words of the message.

### Download your data (planned)

In **My Account → Your data**, choose **Download my data**. Oggio emails a link
to your Google address within an hour. The link opens a page that downloads
one JSON file only when you are signed in to Oggio as that account, works once
and expires after 7 days. The file holds your name and email, your household's
answers, plans, saved events, sitter dates, the picks Oggio stored, email and notification
settings and your signed-in devices. It holds no cookie, token, hash, push
address or address of any device, and nothing about another family.

### Share an event

When you are signed in, you can email an event to your family and to other
people.

| Where | Data and purpose |
| --- | --- |
| Server database, saved people | The email address you add for someone in your household, and the name and email of anyone else you save. You can save up to 50 other people. Adding an address is always your choice. |
| Server database, shares | While an email waits to go: the person's name and address, your note and which event it is. The name, address and note are erased as soon as it is sent or has failed. The rest is deleted after 30 days. |
| Server database, people who stopped | A keyed hash of the address of anyone who asks for no more of these emails. It can't be read back as an address. |

You may save an address for a child in your household. Do so only if you are
their parent or guardian and want them to get these emails.

Each person gets their own email with your first name, your note and the
event. Nobody sees who else you shared with. The mail provider receives
the address and the text of the email. Contacts and notes are never written
to logs or sent to a language model.

Change or remove an address on the Share page. When someone leaves your
household, their address is deleted with them. **Household → Delete
everything** deletes your family's addresses and keeps the other people you
saved. Deleting your account deletes them all, with anything still waiting to
be sent. **Download my data** includes everyone you saved.

### Collection email updates

Anyone can sign up to hear when a collection gets new events. It needs no
account and no household. This applies only where the operator has set up
delivery: elsewhere no page offers a signup.

| Where | Data and purpose |
| --- | --- |
| Server database, collection signups | Your email address, the collection, when you signed up and on which page, when the last confirmation email went, when you confirmed and when your last update went. |
| Server database, collection emails | That a confirmation or an update was due to your address, on which day and whether it went. It holds none of the words. |

Nothing but a confirmation email is sent until you confirm. An address that
is not confirmed is deleted after 7 days. A confirmed one is kept, with the
time and page of your confirmation as your consent, until you stop the emails
or the Oggio team deletes the collection. No name, account, household, IP
address or browser detail is kept with it. It is not part of an account's
download, and deleting an account does not remove it.

The mail provider receives your address and the text of each email, only to
deliver it. Emails carry no tracking. Your address is never written to logs
or sent to a language model.

Every update has two links that work without signing in. **Unsubscribe from**
the collection deletes your address for it at once. **Stop all Oggio emails**
deletes it for every collection and keeps only a keyed hash of the address, so
that Oggio does not write to you again. Encrypted backups keep a copy of a
deleted address for up to 35 days and are used only to restore the service.

### Delete your account

In **My Account → Your data**, choose **Delete account** and confirm. This
erases the account, its sessions and devices, notification settings, any
pending export, the people you saved for sharing, and the household with its
answers and plans, at once and
permanently. There is no undo and no grace period. You are signed out
everywhere. Your Google account is not touched. Encrypted backups keep a copy
for up to 35 days and are used only to restore the service. An account deleted
after a backup was taken would return with it, so ask the operator to delete it
again if the service was restored. **Household → Delete everything**
is different: it erases only the household and keeps the account.
