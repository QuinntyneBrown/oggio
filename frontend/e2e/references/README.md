# Shipped references

The picture tests compare the app with these pages, pixel for pixel. They show Today, its messages and Household as they ship now.

[docs/mocks](../../../docs/mocks) shows the next design, which can be ahead of the app. The Household pages use its grouped answers and matching row styles inside the shipped sidebar and bottom tabs. The Today references predate the swipeable picks, top navigation and planned carousels.

- **A design changes:** update `docs/mocks` and the design system. Leave these copies alone.
- **The app changes to match a design:** copy the finished page here from `docs/mocks` in the same pull request, with `components.css` and `tokens.css` if they changed. The test then holds the app to the new design.
- **A shipped style changes on its own:** make the same change in the copied CSS.
