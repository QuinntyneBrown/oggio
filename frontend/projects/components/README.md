# Oggio components

The [design system](../../../docs/design-system/README.md) defines the components, states and responsive layouts. Import the standalone components from `@oggio/components`. The Oggio app already loads `src/tokens.scss`, which includes the shared tokens, local fonts and product styles. Keep the design system available when building the app. The design tokens are resolved at build time. Each component owns its SCSS file. Shared foundations and projected content rules live in `_system.scss`.

## Preview and check

Run these commands from `frontend`.

- `npm run catalog` serves the development catalog. Open the welcome, setup, app and error links to preview full screens.
- `npm run test:catalog` builds the catalog and checks keyboard interaction, accessibility and viewport overflow in Chromium.
- The library has no unit tests and is not built test-first. The catalog checks cover it. Do not add `*.spec.ts` files here.
- `npm run ng -- build components` compiles the library. `npm run build` builds the production app without the catalog.

## Using the controls

```html
<og-form-field label="Name" help="First name" [error]="nameError()">
  <og-text-field [(value)]="name" autocomplete="given-name" />
</og-form-field>
<og-button [loading]="saving()" (activated)="save()">Save</og-button>
```

- Place one control inside a form field. Use the control's `label` for a standalone control. Signal Forms can bind through `[formField]`. Checkboxes and switches expose `checked`, and other input controls expose `value`.
- Give a text field `icon="search"` for a leading search icon, and `describedBy` to point at a hint outside its form field. A disclosure button takes `expanded` and `controls`, the id of the region it shows. Use `og-chip mode="remove"` with a `label` for each applied filter. Keep these chips visible while searching the choices. Use `og-chip` for on/off filter toggles. It keeps no state: set `selected` from what `toggled` says. Use `external` on `og-link` for links that open a new tab. Give `og-link` a `variant` of `primary` or `secondary` for a link that sits among buttons and must look like one, such as an Add action that opens a page. Add `blockBelow="sm"` when it should fill its row on a phone.
- Use `og-tag-input` for the tags staff put on an event, a restaurant or a film. Give it `tags` and the `suggestions` in use, and set `tags` from what `changed` says. Use `og-tag-list` to show a row's tags and `og-tag-filter` to narrow a list by them. Tags are for Oggio Admin only: never use these on a page a family sees.
- Use `og-radio-group` with `cards` for a question with a few big answers. Give each option an `icon`, and a `hint` for a second line. The cards are plain rows on a phone and taller from SM, in as many `columns` as you ask for. Add `solid` when the chosen card fills with ink. Use `og-chip-group` with `tiles` for one choice among many short names of equal weight, such as Faith.
- Use `og-location-field` to ask where a family lives. It draws the field, “or” and “Use my location”, puts the answer where the button was and moves focus to it. Your page asks the device when `locate` fires and passes back `locating`, then `found` or a `note`. Stop asking when `placeChange` fires, because typing is an answer too.
- Use `<og-button variant="accent">Find events</og-button>` for the main action on the welcome screen. Buttons default to `primary` elsewhere.
- Provide a `label` for icon-only buttons. Connect a tooltip's `tipId` to the button's `describedBy` or a native trigger's `aria-describedby`.
- Tabs and setup steps use zero-based indices. Bind `[(selected)]` on tabs and project the current panel. Use `links` on a segmented control for navigation.
- Put `ogPanel` on a `<search>`, `<aside>`, `<nav>` or `<section>` for a subtle rounded panel that keeps the landmark. Set `padding` to `sm`, `md` or `lg`, and `from="lg"` when it is a panel only from LG. The page keeps the element's `display` and margins.
- Date picker values are local calendar dates in `YYYY-MM-DD` format. Supply consecutive `days` for a Monday-first calendar. Without days the component renders a date input.
- Bind `[(open)]` for dialogs, alerts and toasts. Project dialog actions with `actions`. Errors and actionable toasts stay visible until dismissed.
- Use the app or onboarding shell as the page layout. Each provides its own main landmark. The original Header and StepLayout remain available for existing feature pages.
