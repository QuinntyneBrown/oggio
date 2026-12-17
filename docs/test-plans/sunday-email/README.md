# Sunday look-ahead

Traces to: L2-186 and L2-190. [Delivered message in light mode](sunday-light.jpg) · [Dark mode](sunday-dark.jpg)

## Delivery and content

On 16 December 2026, the [SMTP checks](../../../backend/tests/Oggio.Tests/MailDeliveryTests.cs) reproduced two lost retries. The relay refused delivery temporarily at 18:00. Repeating the already enabled weekly choice at 18:01 replaced the consent time. Both the one-day and two-day cases then received zero messages. Keeping the earlier timestamp on an identical save allowed the 18:02 retry to arrive, with no duplicate at 18:03. The morning choice stayed off. A new consent at exactly 18:00 or later waits until the next eligible Sunday.

An independent run delivered both kinds through the Release sender to a fresh Mailpit 1.35.1 inbox restricted to fictional recipients on loopback. Opening the two signed unsubscribe links without a session and repeating each one-click POST confirmed that only the intended preference stopped. The Sunday message contained two outings and five days at home. [Provider safeguards](https://github.com/QuinntyneBrown/oggio/issues/326) are still open.

On 17 December 2026 the message took the look of its [design](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=wAerntYs4DgNpdYGJtRrjJ) and went to the same kind of inbox. The card was 600 px wide, and 296 px on a 320 px screen, without horizontal overflow. Text was 16 px or larger, apart from dates and labels at 14 px and the small print at 12 px. The button was 52 px tall. The lowest contrast was 6.08 in light mode and 8.25 in dark mode. [Browser checks](../../../frontend/e2e/specs/emails.spec.ts) hold it to its [mock](../../mocks/notifications/sunday-email/default.html), and check that a screen reader hears each day as the name of its row.

| Criteria | Checks |
|---|---|
| L2-186.1, 3–4 | [Switch](../../../frontend/e2e/specs/email-preferences.spec.ts), [preferences](../../../backend/tests/Oggio.Tests/EmailPreferencesTests.cs) and [one-click cancellation](../../../backend/tests/Oggio.Tests/MailDeliveryTests.cs) verify the fixed hint, separate consent, independent opt-out and repeated unsubscribe. |
| L2-186.2, 5 | [Sunday schedule](../../../backend/tests/Oggio.Tests/SundayEmailTests.cs) verifies 17:59, 18:00, late opt-in, the following week, both clock changes and a quiet week. |
| L2-190.1–3 | [Captured SMTP bodies](../../../backend/tests/Oggio.Tests/MailDeliveryTests.cs) compare each of seven dates in Monday-to-Sunday order against the live family forecast. Both parts contain the same top title, venue and day confidence or “A day at home”. They omit family names, reasons and times. Tests assert the one-day and multiple-day subjects and the Ahead link. |
| L2-190.4–6 | The schedule test suppresses a quiet week. The SMTP tests confirm the footer, signed headers, no tracking, retry and one message after another sweep. The shared job persists the account, kind and local Sunday date across sweeps. |

The [mock](../../mocks/notifications/sunday-email/default.html) and [email preview](../../design-system/components/email-preview.html) use the anonymous heading from the message.

```sh
dotnet test backend/tests/Oggio.Tests -c Release --filter 'FullyQualifiedName~SundayEmail|FullyQualifiedName~MailDelivery|FullyQualifiedName~EmailPreferences'
cd frontend
npm run test:catalog
npm run build
npm run e2e -- email-preferences morning-pick-layout unsubscribe emails
```
