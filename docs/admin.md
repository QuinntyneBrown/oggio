# Managing Oggio

[Oggio Admin](https://admin.oggio.ca) uses the same design system as the family site.
An owner invites each person by their Google account email. The
[deployment guide](deployment.md#admin-site) covers DNS, HTTPS, database grants,
the first owner, Google OAuth and the optional email relay.

## Access

Sign in with the Google account on your invitation. The first sign-in associates
the verified email with a Google account identifier. A different identifier at
that address cannot reuse the invitation. If access is denied, choose another
account or ask an owner to check the address.

Editors and owners can manage photos, draft carousels, choose the event on the
family landing page and see who has access. Only owners can invite another
person, resend or cancel an invitation, or remove someone. Owners must leave at least one active
owner and cannot remove themselves. An invitation stays pending until the
person signs in. Without an email relay, share the sign-in link directly.

The admin session lasts up to eight hours. Sign out on shared devices. Removing
access invalidates the old membership on the next authenticated request,
including when the same email receives a new invitation.

## Finding your way around

Open **Events**, **Carousels**, **Home page** or **Admins** from the bottom tabs
on phones or the sidebar from 768 px. When you’re signed in, a saved link
opens that screen directly. **Events** stays selected while you work on images and
**Carousels** stays selected while you edit a draft.

Choose **Light**, **Dark** or **Auto** in the sidebar or open your account on
a phone. Auto follows the device. Admin remembers this choice separately from
the family site. The account panel also shows your email and **Sign out**.
Press Escape to close it and return to the account button.

## Adding an event

Choose **Events → Add event**. Enter the details by hand or paste a link already
in the catalogue to fill in matching fields. Check the venue’s local time and
choose the nearest area. For weekly events, set the last date within a year.
A matching title offers a link to the existing event. Each combination of
title, venue and start time can be published only once.

Upload one or more landscape JPGs or PNGs, or choose **Generate** when image
generation is configured. Review the options and choose **Add to event**.
You can mix both kinds of photo. Select a cover and describe every photo.
Families see an **Illustration** label on generated pictures.

**Save draft** keeps unfinished work private to staff. Return through **Add
event → Resume a draft** or bookmark the saved draft. **Publish** creates
a public page for each occurrence. **View on oggio.ca** opens the first one.
Use **Add another** to start with a blank form.

## Finding events to review

On **Events**, search by title, venue or organiser. **Search activities** narrows
the list of choices. Pick any number of activities to see events tagged with
at least one. Remove a chip or choose **All activities** to clear that group.

Use **Filters** to narrow dates, time, ages, price and score. **Query** shows
the conditions so you can edit them, for example
`activity IN ("Swimming", "Skating") AND price <= 20 ORDER BY score DESC`.
Select **Apply** to run it. **Ask** suggests a query for you to review.
Travel and eligibility depend on a household and are unavailable here.

The four tabs count matches. **Save search** keeps the search and order in
this browser. Bookmark or share the URL with another admin to include the tab.

### Going through events one at a time

Choose **Swipe** in the heading to see the same events as one large card each.
Pick the tags to add in the bar above the card, or type a new one. Swipe the
card right, press `>` or choose **Tag** to add those tags and move on. Swipe
left, press `<` or choose **Skip** to leave the event as it is. `U` undoes the
last swipe and takes off the tags it added. **List** brings the rows back.

The glow behind the card takes the colour of the first tag you picked, and a
tagged event leaves in a burst of its tags’ colours. Where the browser cannot
draw these the card looks plainer and works the same. With reduced motion
switched on in your system, nothing tilts, flies or bursts.

### Fixing an image without opening the event

When the server has a [Gemini API key](deployment.md#generated-images), each
row and the Swipe card offer **Generate image**, or **Regenerate image** when
the event has a cover. One press makes one picture from the event’s title and
venue. It is a preview until you choose **Save image**, which makes it the
cover and keeps the earlier images in the gallery. **Discard** drops it. A
preview is also dropped when you swipe its card away, change the view or leave
the page.

## Finding events for a carousel or Welcome

Choose **Add events** in a hand-picked carousel or **Open picker** on Home page.
The picker searches upcoming published events. Dates and times are local to
Toronto, prices are in CAD and travel starts in central Toronto.

- **Filters** combines criteria. Try **Free** and **Today**, then add a start
  time or a drive limit. Click a criterion to remove it. On a phone expand
  **Filter events** to see the controls.
- **Dates** takes a first and a last day. Leave one empty for an open range.
- **Within an hour’s drive of** takes a postal code such as `M5V 2T6`. Drive
  times and distances then start there, and the list keeps events up to 60
  minutes away. Remove **Drives from** to measure from central Toronto again.
  The check for the fictional household still starts in central Toronto.
- **Sort** includes **Highest price** and **Most memorable**. Memorable puts
  rare, ticketed occasions such as a festival concert ahead of everyday
  drop-ins. An unknown price sorts last.
- **Query** accepts comparisons, text contains (`~`), lists with `IN`,
  parentheses, `NOT`, `AND`, `OR`, `FROM "postal code"` and one `ORDER BY`. Try the example below.
  Use `price = null` for an unknown price or `score = null` for an unrated
  event. No minimum score is required. Suggestions under the field follow
  what you type. Use the arrow keys and Enter to take one. Enter on its own
  applies the query.
- **Ask** uses Chrome on this device. Enter a request in English and choose
  **Suggest query**. Chrome may download a model on first use. You can cancel
  while it downloads. Check that the proposal includes each filter you asked
  for, edit it if needed, then choose **Apply**. You can always switch
  back to Filters or Query.
- **Saved searches** keeps an applied query and its sort for your admin
  account in this browser. You can rename, reuse or delete it. Clearing
  browser storage removes those searches.

```text
date = today AND startTime > "16:00" AND price = 0
AND activity IN ("Swimming", "Skating") AND driveMinutes <= 30
AND eligible = true ORDER BY startTime ASC
```

**Eligible** uses the fictional household for carousels. On Home page the
same query checks whether the event has a cover with alt text. In a carousel,
select in the order you want, then choose **Use these events**. Searching
again keeps your choices. **Clear** removes only pending additions.

## Drafting a carousel

Open **Carousels** and choose **New carousel**. Choose the kind before the
first save. It stays fixed for that draft.

| Kind | How to fill it |
| --- | --- |
| **Hand-picked** | Choose **Add events** and search upcoming published events by title, venue or organiser. Select up to 30. The list shows 30 events at a time. Choose **Show more events** or narrow the search. The preview follows your selection order. Use **Move up**, **Move down** or **Remove** to change it. |
| **Automatic** | Pick a rule such as **Free**. The preview counts matching events over the next seven days. Travel estimates start in central Toronto. |
| **From collections** | Choose up to five published or scheduled collections. Only published sources contribute. Mix events or show each source in turn. The title opens the first published collection in your order. **All** opens the combined list. |
| **Personal** | Choose a signal and follow the hints for the title and note. **Something you saved** needs `{saved}` in the title. **A night out** needs `{when}` in the note. The preview uses a fictional family, saved event and sitter booking. |

Enter a title of up to 40 characters, choose **Standard** or **Wide** and
check **As families see it**. You can add a note of up to 80 characters and
start and end dates. Choose **Save draft**. To continue later, open **Drafts**,
select the carousel and choose **Save changes** after editing.

If you leave with unsaved changes, choose **Keep editing** or **Discard changes**.
If another admin saved first, copy any edits you want to keep before choosing
**Reload**. That loads their version.

Only admins see drafts. Choose **Publish**, then **Put it live**. Up to 20
can be live. **Pause** takes it off at once and offers **Undo**. The list
lets you reorder or delete carousels. A deleted carousel can be restored
with **Undo** for one minute.

**Live** means the carousel has been published. By default Today lists every live carousel, including empty ones, in your order. Families can browse all published matches across dates even when they have no picks. The first ten cards lead to the full list through **All**. Display dates and **Show up to** take effect only when [visibility rules](deployment.md#carousel-visibility) are on.

With rules on, Today requires at least
three events that fit the household and fall within the display dates.
The editor keeps every choice visible and explains exclusions for a
fictional Toronto household. Use **Refresh check** as departure deadlines
pass. **Add qualifying events** starts a filtered search. Check the dates
and save the revised selection. Each family gets its own check on Today.

## Updating the family landing page

1. Open **Events**. Search titles, venues or organisers. The list includes the
   bundled concert and upcoming events from Oggio’s approved sources.
   A listing awaiting verification appears as a draft. Times use
   Toronto local time.
2. Open **Manage images**. Choose a landscape JPG or PNG at least 1600 pixels
   wide, up to 8 MiB and 24 megapixels. Upload only photos you have permission
   to publish. The server decodes and re-encodes each photo, dropping the
   original filename and embedded metadata.
   With no photo to hand, choose **Generate** instead. Describe the picture, or
   keep the description drafted from the event, and choose **Generate** for two
   options. Pick one. To adjust it, type a short instruction such as “warmer
   light” and choose **Apply**. **New options** starts again. **Add to event**
   puts it in the gallery marked “Generated”, and families see it labelled
   “Illustration” on the event’s page. Check its alt text. You can generate 3
   times a minute and 40 times a day. The Hero image sheet of a collection
   offers **Generate one** in the same way. These actions show only when the
   server has a [Gemini API key](deployment.md#generated-images).
3. Describe each photo in up to 140 characters. Saving the first description
   gives an event its first cover. Choose **Make cover** to switch it. Check
   the wide and phone crops.
4. Open **Home page** and find an event in the list, or choose **Open picker**. Select a published event with a
   described cover. Choose **Preview event**, check both devices and confirm
   **Put it live**. Discard leaves
   the current selection in place. The action is also available from the
   event’s menu.
5. Check [oggio.ca](https://oggio.ca) in a fresh browser session. The selected
   event stays in place after its date passes or its listing changes. Replacing its
   cover or editing the cover description updates the public pick immediately.
   Choose another event before removing its last eligible cover.

## Storage and boundaries

- The API stores membership, Google identifiers, invitation and last sign-in
  times, carousel drafts and their history, editorial choices and photo metadata
  in versioned admin documents.
  Concurrent edits return a conflict. Refresh before retrying.
- The browser receives a host-only, secure, HTTP-only admin cookie. Google
  tokens stay out of the stored ticket. A denied email is available to the
  sign-in screen through a protected cookie for up to two minutes. Keep the
  shared data protection key table and its backups private.
- The database stores uploaded bytes separately. Deletion immediately removes
  access through the image endpoints. The person who deleted a photo can undo
  it for one minute. The next editorial write after that window purges the
  deleted bytes. The original bundled concert photo remains a static asset.
- Both sites can read `GET /api/home-pick`. A 204 response uses the bundled
  Charlie Brown Christmas listing. A replacement exposes only the title,
  date, time, venue, cost, image URL and alt text. The public photo endpoint
  serves just the current cover. The admin inventory has no household data.
- The admin API is restricted to the admin host in production. Its writes
  require a signed-in account and the `X-Oggio-Admin` header set to `1`.
  See the [integration tests](../backend/tests/Oggio.Tests/AdminApiTests.cs)
  for the sign-in round trip and access rules.

Run the focused checks from the repository root with

```powershell
dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~Admin|FullyQualifiedName~CarouselPreviewTests|FullyQualifiedName~MigrationTests"
```

The tests use temporary SQLite databases and simulate Google's external HTTP
responses. They do not contact Google, send email or change the live site.

See the [Playwright coverage and run commands](test-plans/admin.md#automated-browser-coverage) for the admin screens and local API journeys.
