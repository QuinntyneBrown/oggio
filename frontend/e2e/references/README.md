# Shipped references

The picture tests compare the app with these pages, pixel for pixel. They show Today, its messages and Household as they ship now.

[docs/mocks](../../../docs/mocks) shows the next design, which can be ahead of the app. These copies were taken from it on 15 December 2026, before the Today design with swipeable picks and top navigation was added. The planned carousels were left out.

- **A design changes:** update `docs/mocks` and the design system. Leave these copies alone.
- **The app changes to match a design:** copy the finished page here from `docs/mocks` in the same pull request, with `components.css` and `tokens.css` if they changed. The test then holds the app to the new design.
- **A shipped style changes on its own:** make the same change in the copied CSS.
