# Design parity

How the Magic Patterns design, the [HTML mocks](mocks/README.md) and the app compare, screen by screen. Each change adds a row to the log. When they differ, the order of authority is in the [mocks README](mocks/README.md): requirements first, then the design.

## How a screen is compared

1. Open the design at 390, 768, 1024 and 1440 pixels. The [Responsive layouts](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=a5CsAXZxfzsdL9DxWJGmQv) canvas shows most screens at those sizes.
2. Open the mock and the built app at the same sizes, in both themes.
3. Compare what is on the page, then columns, spacing, type and controls.
4. Fix the mock and the app together, and add a browser test for the layout.

The design's grid is 4 columns on a phone, 8 from 768 pixels and 12 from 992, with 16, 24 and 32 pixel gutters. From 992 pixels the main region takes 8 columns and the side region 4.

## Kept different on purpose

| Design | Oggio | Why |
|---|---|---|
| A sidebar from 768 pixels | Tabs across the top | The later *Today* design replaced it (L2-236 to L2-243) |
| Film: "Near" filled in with the home area | Empty, and optional | Private location is never prefilled (L2-279) |
| Film: a list of cinemas nearby | Left out | Oggio has no cinema data and makes no claim about one |
| Film: streaming services | Left out | Streaming is outside L1-031 |
| British places, dates and certificates | Canadian ones | Oggio serves families in Canada |
| Personalisation: "Needs", quieter times, film certificates, "Where you watch" and streaming services | Left out | No event carries these facts, so the controls would change nothing (see the decisions in [L2](specs/L2.md)) |
| Collection page: the count on the hero in violet | Cream, like the rest of the text | Violet on ink is hard to read, and L2-343 asks for a contrast of 4.5:1 |
| Collection page: rows with no scroll buttons or listing link | Both are there | L2-343 criterion 5 and L2-300 |
| Admin Events: titles and venues cut with "…" | They wrap | L2-115 criterion 1 asks for them at every width |
| Admin Events: filters that scroll sideways on a phone | They wrap onto a second line | Every filter and its count stays in view |
| Admin Events: "9 upcoming" | "9 events" | The list also holds the original concert and the event on the home page |
| Admin Events: only "Draft" shows on phones and tablets | "Published" too | L2-115 criterion 1 |
| Admin Events: the score column at 130 pixels from 992 pixels | From 1200; 104 before that | The design's widths leave the event no room (the design now does the same) |
| Admin Events: search 288 pixels wide, with a pale border | 304, with a darker one | The whole hint fits, and a field needs a contrast of 3:1 |
| Admin Events: row menus and their actions 40 pixels high | 44 pixels | L2-089 criterion 1 |
| Admin Sources: "Import file" | "Import events" | L2-265 criterion 1 names it |
| Admin Sources: "2 failing, 1 degraded", and sources "running now" | "2 failing, 3 to check", and a link to the run | Oggio also has stale, empty and never-read sources, and a run covers all of them |
| Admin Sources: chart colours for Eventbrite, iCal, web, Google Calendar and TMDB | Web page, iCal feed, open data and RSS feed | Oggio reads 24 formats, none of them Eventbrite. Films refresh on their own |
| Admin Sources: numbers only on hover | A table under the chart as well | Touch, keyboard and screen-reader users need them, and two of the colours are pale on white |
| Admin Sources: who added a source, and since when it fails | Left out | The API does not hold either yet |
| Admin Sources: every problem listed | Five, then "See all" | Oggio has about 60 sources |
| Admin Sources: no time of the last and next run, Refresh or Run history | All are under the summary | Staff use them to follow a run |
| Admin Sources: controls and "Retry" 36 pixels high | 44 pixels | L2-089 criterion 1 |
| Collections in Oggio Admin: six tabs on a phone | Five, with Sources and Admins under More | Six do not fit at 320 px (L2-325 criterion 2) |
| Collections in Oggio Admin: buttons, filters, search and Keep in view 32 to 40 px high | 44 px | L2-343 criterion 7 |
| Collection editor: the featured event in a list of every event | A search by title | Oggio holds hundreds of events, too many for one list |
| Collection editor: any number of email signups | One at most | L2-329 criterion 3 |
| Collection editor: a featured event and a signup always drawn in the preview | Left out once the event has ended, or while emails are off | The page leaves them out (L2-329 criterion 9) |
| Collection editor: fields with no counters and no history | Both are there | L2-326 criterion 2 and L2-341 criterion 4 |
| Choices 32 to 40 pixels tall | At least 44 pixels to press. The Love, Like and Never track is drawn at the design's size inside that | L2-316 |
| Household: group titles in the text typeface | The brand typeface | Every heading in Oggio uses it (L2-078) |
| Household: "Delete household", and one text about the account | "Delete everything", and another text for a family with no account | Accounts are optional (L2-066, L2-219) |
| My Account: no way to Personalisation | A row under Sign-in | L2-305 criterion 2 |
| My Account: the email time beside its switch on phones | Under the text | L2-195 criterion 1, so the text keeps its room at 360 pixels |
| My Account: a switch that is off is pale lilac, and the time is 36 pixels tall | A darker switch, and 44 pixels | Contrast and target size (L2-195 criterion 8) |
| Plans: "with 30 minutes either side for travel" | "with time either side for travel", changed in the design too | Oggio keeps the real trip clear, or 15 minutes when it does not know the place (L2-049) |
| Plans: the week's hours as 8am to 8pm | 08:00 to 20:00 | The list beside it uses the same clock (L2-232) |
| Plans: "Remove this plan" in grey | Red | L2-234 criterion 2 |
| Plans: a question has no way out but its two buttons | It keeps the "Close" button every dialog has | One habit for every dialog (L2-087) |
| Plans: a message has no icon and no way to close it | Both are there | L2-088: not by colour alone, and nobody has to wait for it |
| Ahead: no way to see every outing | A "Browse outings" button after the days | L2-041 criterion 4 |
| Ahead: a day has its title, one line and the confidence | The Oggio score, "Not interested" and "View outings" too | L2-125, L2-311 and L2-041 criterion 3 |
| Ahead: the chosen day has its title and confidence | Its place, time, travel, price, reason, listing and second pick too | L2-042 criterion 3 |
| Ahead: one bar or dot marks each of the 30 days | Three dots, two or one | The marks have to differ without colour (L2-042 criterion 2) |
| Ahead: "Confident" and "Early guess" | "Verified" and "Early look" | L2-043: the words say what Oggio checked |
| Today: one button under each pick | "See the listing", "Save event" and "Not interested" follow it | L2-237, L2-247 and L2-311 |
| Today: "Add to today’s plans" in 16 pixel text | 15 pixels | Every button in Oggio uses it (L2-078 criterion 3) |
| Today: a row's scroll buttons are 32 pixel circles, 6 apart | The same circles, 12 apart | Each needs a 44 pixel target (L2-136) |
| Today: a card shows its picture, time, title and venue | The score, the listing, "Share" and "Not interested" too | L2-137, L2-285, L2-300 and L2-311 |
| Today: "That’s today. Tomorrow’s picks land at 6 AM." | "That’s today." and "See the week ahead" | L2-135 criterion 3 |
| Today: no way to the films to come | "See what’s coming to theatres" after the picks | L2-317 |
| Today: the headline is 48 pixels on tablets and 44 on desktop | 44 pixels from 768 | One step instead of two |
| Event page: the member's bar says "Today" beside the logo | The app's tabs, with a "Back" link above the page | L2-296 criterion 3 |
| Event page: travel times for every way of getting there | Only the household's own way has a time | Oggio holds notes, not times, for the others |
| Setup: the Appearance switch, 40 pixels tall | 52 pixels, so that each choice is 44 | L2-231 criterion 7 |
| Setup: pale borders on fields and choices | Darker ones | L2-089 asks for 3:1 around a control |
| Setup: fifteen interests | Sixteen, with Films | Films came later (L2-277) |
| Unavailable: the kite picture in orange, sage and cream | The same scene in Oggio's illustration colours | The design's picture predates the current palette, and a drawing follows the dark theme |
| Unavailable: the app's tabs, with Today selected | Only the logo above the message | The tabs need the household that could not load |
| Unavailable: "Your answers are safe in this browser." | Left out | Answers are kept by Oggio, not in the browser (L2-077) |
| Unavailable: no way on except "Try again" | "Browse public events" sits under it | Explore works without a household |

## Still to match

| Screen | Gap | Needs |
|---|---|---|
| Film | The wide picture above the title | A backdrop image in the film catalogue |
| Film | The star rating beside the genres | The TMDB score in the film catalogue |
| Collection | "Get updates" and the signup box | Email updates for collections (L2-335 to L2-340) |
| Collection | Any published collection to show | The Admin editor, which publishes them (L2-326 to L2-331) |
| Every screen in dark | Cards a step lighter than the panels around them. Oggio has them darker | The dark colours, as a change of their own |
| Setup | The answers' own controls: the faith tiles, the age stepper, the child cards, the location row and the travel figure | The next change to setup |
| Setup | A blank question while the household opens. The app shows the logo alone | The number of questions, which comes with the household |
| Collection editor | Events by a rule, carousels of a query, the Email updates tab and Publish | The next slices of [#555](https://github.com/QuinntyneBrown/oggio/issues/555) (L2-328 to L2-331) |

## Log

| # | Date | Screens | What changed |
|---|---|---|---|
| 1 | 17 December 2026 | Film, Coming to theatres, film rows on Today | Film was one narrow column. It now has the design's bar (Today, Not interested, Share), a large poster beside the title, the certificate in a box, and "Where to watch" as a panel: beside the film from 992 pixels and below it on smaller screens. "Find showtimes" uses the accent colour. Coming to theatres has no screen in the design, so it uses the design's film row in one, two or three columns. It had lost the app's tabs and has them back. |
| 2 | 17 December 2026 | Personalisation | It had lost the app's tabs and has them back, with Household selected. Love, the chosen cards and the travel slider were navy and are now the design's violet, loved activities have its tint, and Never is grey. "What you’ll see" sits beside the form from 992 pixels (it was 1200), with square pictures, one link for each suggestion and the count "left out" behind an arrow. The title, text sizes, gaps and margins follow the design. "Saved" shows from the start. The mock had drifted in the same ways and changed with the page. |
| 3 | 17 December 2026 | Every family mock and the design system | 333 family mocks and most design system pages named Fredoka and DM Sans but never loaded them, so they showed a system font on most computers. Only the admin pages loaded the files. All of them now do, and the mocks match the design and the app in type. The app already shipped both fonts and is unchanged. |
| 4 | 17 December 2026 | Ahead, Household, Plans, My Account | On phones Ahead's title was squashed under the logo and the days were plain rows. The title has its space back and each day is a card. From 768 pixels the title and the 7 or 30 day switch share a row, the days sit two to a row, and the "How sure are we?" panel follows them. The panel moves beside the week from 992 pixels, and the days sit three to a row from 1200. "Browse outings" is a small button, not a slab across the page. The titles of all four pages grow to 52 pixels from 1200. On Household and Plans the line under the title is 18 pixels from 768. |
| 5 | 17 December 2026 | Today, Sign up, Sign in | Today's headline is the design's size: 34 pixels, then 44 from 768. The actions under a pick line up, also when they wrap. "All 12" beside each row was the browser's default blue and is now violet. The "See all" card at the end of a row has its arrow. There is less empty space above "Everything else on today". On Sign up and Sign in the logo is no longer underlined, and the line about the terms reads as one sentence. |
| 6 | 17 December 2026 | Collection | The page did not exist in the app. It now has the design’s slim header, the picture from edge to edge with the name on a band across it, the introduction with Share beside it, "Our pick" in seven and five columns, rows of 240 and 260 pixel cards, text sections and the footer, with type, spacing and columns measured from the design at four widths. It also shows loading, failed, not available and nothing coming up. The mock had drifted: a solid card over the picture (cream in dark), a boxed pick, small titles, larger cards and a plain "Get updates". It now follows the design too. |
| 7 | 17 December 2026 | Event page | "Maya shared this with you" was a bare line under everything else and is now a banner above the photo. The title, summary, facts and actions have the design's spacing, and "Not interested" comes after the actions. The lines between sections are gone, section titles are 24 pixels, and the score box shows the score at its usual size. Links that had no colour of their own, such as "Back", were the browser's default blue on any page and now take the colour of the text around them. |
| 8 | 17 December 2026 | Share, Unavailable | Unavailable was a split screen with a smiling sun. It is now the design's single centred column, with the kite caught in a tree redrawn in Oggio's colours. On Share the title is 40 pixels from 768, the event's time and place are readable, and "Add email" sits beside each name on phones too. Ticked boxes are violet everywhere. The email preview matches the design, and the page after sending has "Back". |
| 9 | 17 December 2026 | Collection | The server now fills the page: a published collection opens with its real events and pictures, an old address moves to the new one, and a shared link shows the collection’s own picture, name and tagline. On phones the hero was soft, because the browser chose a file for the screen’s width and the page then cropped it. It now asks for a larger one. |
| 10 | 17 December 2026 | Collections in Oggio Admin | The page did not exist in the app. It now has the design’s violet "New collection", filled filter pills, search at the right, and cards with a rounded, inset picture, the status beside the name and the actions at the right, or under the text below 992 px. "New collection" shows the address as the name is typed. The mock had drifted: a navy button as wide as a phone, underlined tabs, and pictures to the edge of the card and across the top on a phone. It now follows the design too. |
| 11 | 17 December 2026 | Ahead | The next 30 days were small squares with a tinted box beside them. From 768 pixels they have the design's wider cells under Mon to Sun, and from 1200 each names its event. The chosen day is a white card beside them. "How sure?" is now a panel beside the days in both views, so its button shows on smaller screens only. In the next 7 days, each card has one line about its event, the design's type sizes, the confidence and plan at its foot, and "Not interested" as ⋯ in the corner. Loading shows seven blank cards where there was a line of text, and a failed load looks as it does on the other pages. Coming back from a day's outings returns to the button that opened them. The mocks had the same gaps and changed with the app. The design had no loading, empty or failed state for this page and now has all three. |
| 12 | 17 December 2026 | Collection editor | "Edit" opened a page with no form. It now has the design’s Details group: name, tagline, introduction and a link that starts with oggio.ca/c/, with the history beside it from 992 px and a bar across the foot of the page while changes are unsaved. The mock had drifted and changed first. "Replace" is violet text, Keep in view is three pills with the chosen one filled, a section’s kind sits over its title so its buttons stay on one line of a phone, the preview has no tinted box around it, and more space separates the groups in place of lines. |
| 13 | 17 December 2026 | Household, My Account, Plans title | Household gains the design's "What you see" row, which sums up Personalisation in one line. Rows start and end with their lines instead of being indented, with larger text from 768 pixels. Page titles are 42 pixels on tablets. On My Account, "This device" is a green badge, the email time is a pill, and sections, icons and columns follow the design. Household matches its mock pixel for pixel, checked by a test. |
| 14 | 17 December 2026 | Plans, its sheet and every yes or no question | The days beside each plan are the design's 48 pixel tiles, "Add a plan" lines up with the foot of the text beside it, and sections are 40 pixels apart. On tablets the week now follows the list, with "Evenings for two" after it, and no longer says the list is "on the left" when it is above. The sheet is 512 pixels wide from 768, with a line from edge to edge above its buttons. Its day and times are 16 pixels instead of 12 or 14, so a phone no longer zooms in on them. Loading shows blank rows in the shape of the list, and a failure says the plans are safe. A yes or no question is a small card in the middle of the screen at every size, in Oggio and Oggio Admin. The design gained the states it was missing: a plan for today, loading, a failure and "Evenings for two". |
| 15 | 17 December 2026 | Collection editor: Hero image | The editor had no picture. It now has the design’s Hero image group: the picture at 21:9 with rounded corners, a violet "Replace" at the right, Keep in view as three pills that move the crop as they are pressed, and the alt text. "Replace" opens the design’s sheet: a dashed "Upload an image" on one line over two columns of pictures, the chosen one with a violet ring and a round tick. The mock had drifted and changed first: its upload box overflowed, its library had bullets, and its tick was an oval. |
| 16 | 17 December 2026 | Setup: all seven questions | On phones a header with the logo and Privacy sat above a second row with Back and the progress bar, so the question started 100 pixels lower than in the design. Back, the progress bar, the count and Privacy now share one row at the top, without the logo. From 992 pixels the logo and the Appearance switch share a row in the side panel, Privacy is above the question, the current step is violet, and the note and the count sit at the foot of the panel. In dark the progress bar is the light violet, where it was hard to see against its track. From 768 pixels a short question sits in the middle of the screen, and every question uses the same width and the same gaps. Headings are 28, 32, 40 and 44 pixels. The mocks had a third layout of their own and now match the app. The design had no Privacy, and no loading, saving, failed or refused state for setup, and now has them. Two faults went with the old header: every page showed Privacy while it opened, and the page behind an unsubscribe link showed the logo twice. |
| 17 | 17 December 2026 | Collection editor: Events | The editor was one page. It now has the design’s tabs, with the chosen one in navy over a violet line, and "Events" counts what the collection holds. Under it are the design’s search, whose results sit against the field as one list, and the events as rounded cards with their picture, day, venue and activity, and Move up, Move down and Remove at the right. The back link is grey, as in the design. The mock had drifted and changed first: its events were ruled rows, its results had "Add" buttons, and its search was a pill. |
| 18 | 17 December 2026 | Collection editor: Page sections | The Page tab stopped at the hero. It now has the design’s Page sections: one rounded card each, with the kind’s icon, its name over a summary, a chevron, and Move up, Move down and Remove at the right. The first starts open in a violet ring, with its fields under a line. "Add section" has a dashed edge and turns into the four kinds as tiles, two across on a phone and four from 640 px. The mock changed first: its tiles were wide rows with hints, every section started closed, and it had no text, featured or signup section open. |
| 19 | 17 December 2026 | Today | While the rows under the picks loaded, their blank cards had no height, so the page jumped when the real ones arrived. They now have the size and place of the real cards. The "See all" card was twice its width and ran past the end of its row; it is the design's 120 or 140 pixels. "All 36" and the scroll buttons are level with a row's title, not the note under it. The picks have the design's text sizes, and the page starts 32 pixels under the header instead of up to 48. When the rows fail, a full message says the picks are fine. The mocks gained "See what’s coming to theatres", and the design gained five states: loading, failed, a quiet day, rows loading and rows failed. |
| 20 | 17 December 2026 | Collection editor: Page preview | Only the history stood beside the form. The design’s page in miniature now comes first and stays in view as the form scrolls: the address in small type, the hero under the page’s ink band, the featured event on a card, each carousel with its count and up to five pictures, the text in two lines and the signup box. It follows every edit. On phones and tablets it comes after the form. The mock changed first: it had a solid band, four stretched pictures, and labels the design doesn’t have. |
| 21 | 17 December 2026 | Oggio Admin: Events, the sidebar, menus and failures | Pictures on phones and tablets were 60 by 56 pixels; they are the design's 80 by 56 and 96 by 64. What is missing is red, not amber, and "Overridden" and held scores have their icons. The status is a dot and a word instead of a pill. The four filters fit on one line beside the sidebar, which is tinted like the design. Blank rows are the size of real ones, and nothing moves when the list arrives. Every Admin title is 30 pixels, or 40 from tablets up; between 768 and 1000 pixels it was smaller. Menus have bold actions, rounder corners and an arrow on what opens. Every Admin list that fails now says what to do. The design gained a failed and an empty state, and "Details" in its menu. |
| 22 | 17 December 2026 | Oggio Admin: the top of Sources | The page opened on its environment’s name, a row of unequal cards and a small striped chart. It now has the design’s title and line, with the actions as ghost, outlined and violet buttons. Under them a dot and a few words say whether anything fails. The chart is the design’s: 14 days, three measures, 7 or 14 days, and a colour for each kind of source in both themes. "Needs attention" stands beside it on the lilac tint, four columns to the chart’s eight, with Retry or Review for each source. Loading, empty and failed pages keep the title. The design changed too: long names ran under Retry, the chart left a gap below it, and it had no loading, empty, failed or all-healthy state. The table and search below follow next. |
