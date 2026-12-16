# Shipped references

The picture tests compare the app with these pages, pixel for pixel. They show Today, its messages and Household as they ship now.

[Today](../../../docs/mocks/pages/today/picks-only.html) uses the swipeable cards and top navigation. Its default reference is the picks-only mock. The other Today states show a day with no qualifying rows. [Carousel checks](../specs/today-carousels.spec.ts) cover the rows themselves. Household uses the grouped answers and matching row styles under the shared header and footer, with those rows preserved in [household.css](design-system/assets/household.css).

- **A design changes:** update `docs/mocks` and the design system. Leave these copies alone.
- **The app changes to match a design:** copy the finished page here from `docs/mocks` in the same pull request, with `components.css` and `tokens.css` if they changed. The test then holds the app to the new design.
- **A shipped style changes on its own:** make the same change in the copied CSS.
