# Shipped references

The tests compare the app with these pages. They show Welcome, Explore, sign-up, sign-in, Today, its messages, Household and setup's answers as they ship now.

[Today](../../../docs/mocks/pages/today/picks-only.html) uses the compact pick strips and top navigation. Its states show a day with no qualifying rows. The vibe chips, Top 10 and poster rows of the mock are not built yet, so [today-references.spec.ts](../specs/today-references.spec.ts) writes these pages from the app as it ships, with the app's own styles in `assets/today-app.css`. Run it with `UPDATE_TODAY_REFERENCES=1` after a reviewed change to Today, and look at every page it writes. Loading and error keep their hand-made pages. [Carousel checks](../specs/today-carousels.spec.ts) cover the rows themselves. Household uses the grouped answers and matching row styles under the shared header and footer, with those rows preserved in [household.css](design-system/assets/household.css).

Setup's first six questions are here in every state. [looks.ts](../fixtures/looks.ts) lists what a family sees in two pages and says what differs, so [setup-answers.spec.ts](../specs/setup-answers.spec.ts) needs no pictures: it compares places, sizes, colours, type and drawings at six widths. [entry-pages.spec.ts](../specs/entry-pages.spec.ts) does the same for Welcome, Explore, sign-up and sign-in.

`emails` holds the emails exactly as the server builds them. [EmailLookTests](../../../backend/tests/Oggio.Tests/EmailLookTests.cs) fail when the server builds anything else, and [emails.spec.ts](../specs/emails.spec.ts) compares each file with its mock here. After changing an email on purpose, run the first with `UPDATE_EMAILS=1`. It writes the files again.

- **A design changes:** update `docs/mocks` and the design system. Leave these copies alone.
- **The app changes to match a design:** copy the finished page here from `docs/mocks` in the same pull request, with `components.css` and `tokens.css` if they changed. The test then holds the app to the new design.
- **A shipped style changes on its own:** make the same change in the copied CSS.
