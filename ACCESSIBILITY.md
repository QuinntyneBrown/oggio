# Accessibility in Oggio

Oggio aims to meet WCAG 2.2 Level AA. The [design system](docs/design-system/README.md)
and [accessibility requirements](docs/specs/L2.md#l2-086-automated-accessibility-checks)
describe the intended behaviour. Verification is still in progress across
screens, particularly for dialog focus, announcements and zoom.

## Report a barrier

[Open an accessibility issue](https://github.com/QuinntyneBrown/oggio/issues/new?template=bug_report.md&labels=accessibility)
with the screen, the task you were trying to complete and what got in the
way. If helpful, include your browser, device, zoom level, input method and
assistive technology. A written description is enough. Use fictional data
and omit personal details.

The [journey films](docs/videos/README.md) have no captions. Each episode
includes a script with the spoken text, such as
[See today’s picks](docs/videos/01-see-todays-picks/script.md).

## Reviewing a change

- Use the keyboard to complete the task. Follow the focus indicator through
  navigation, dialogs, errors and retries. Check where focus returns when
  you close a dialog.
- With a screen reader, check the accessible names of controls and whether
  validation errors, loading messages and results are announced.
- Try both themes, reduced motion, a 320-pixel viewport and 200% zoom.
  Confirm that text stays readable and controls remain reachable.
- Run the relevant browser tests. The [expanded Today review](CONTRIBUTING.md#reviewing-today)
  includes axe checks in both themes. Use the [Household walkthrough](docs/test-plans/change-an-answer.md)
  to check keyboard access when editing answers.
