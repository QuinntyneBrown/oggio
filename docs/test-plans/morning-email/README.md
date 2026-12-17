# Morning email delivery

Traces to: L2-183, L2-184, L2-189 (L1-028, L1-008).

The [switch](../../mocks/pages/account/default.html) and its [off state](../../mocks/pages/account/email-off.html) still use the same copy. Scheduling and SMTP changes leave the [switch](../../design-system/components/switch.html), [time select](../../design-system/components/select.html) and [toast](../../design-system/components/toast.html) unchanged.

Consent must exist before the selected local instant. Enabling at 07:00 is too late for the 07:00 run. Repeating a successful save must preserve the original consent time. An account with the flag set and no consent timestamp must receive nothing. All three [boundary checks](../../../backend/tests/Oggio.Tests/MorningEmailTests.cs) failed before the fix. Two sent without prior consent and a repeated save suppressed a due email.

The [SMTP inbox](../../../backend/tests/Oggio.Tests/MailDeliveryTests.cs) accepted DATA and disconnected before acknowledging it. The old transport delivered three copies. It now delivers one. A 421 greeting or 451 rejection still retries, a 550 stops, and a send succeeds at exactly 30 minutes but cannot be retried one second later. If an acknowledgement never arrives, the server cannot know whether the relay accepted the message. It records failure and prevents a second delivery for that date.

## Local SMTP and mail client

On 16 December 2026 the [monthly check](../../../backend/tests/Oggio.Tests/MailDeliveryTests.cs) found zero messages instead of 31 with the stand-in sender. With `SmtpMailSender` it delivered exactly one per date through loopback SMTP. A controlled clock ran every minute at second 41 for the delivery window on each of the 31 days of March 2027 in America/Toronto. The chosen time was 07:30. All 31 sends started 41 seconds after the chosen time, including the spring change. None started early. Each decoded message carried its own listing in the subject, plain text and HTML.

For independent verification, a fresh Mailpit 1.35.1 inbox bound to loopback accepted only fictional `@example.test` recipients. The same scheduler ran against that inbox for each date, once 19 seconds before the due time, once 41 seconds after and again at the next minute. Checking the inbox count and subject confirmed 31 deliveries and no extras. Wall time from each due sweep's start through reading the accepted message list had p95 8.5 ms and maximum 55.7 ms. These are local handoff timings for one family. A month of deployed scheduling and the peak capacity of a verified provider remain unmeasured, with the other [sender safeguards](https://github.com/QuinntyneBrown/oggio/issues/326).

## The look in an inbox

[Light](morning-light.jpg) · [Dark](morning-dark.jpg)

On 17 December 2026 the email took the look of its [design](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=mjjzF7RD64dfy1BykN5g4E). `SmtpMailSender` handed it to a fresh Mailpit 1.35.1 inbox on loopback, and Chromium showed it there in both themes. The wordmark's pictures came from this repository, because they were not released yet. The card was 600 px wide. On a 320 px screen the same HTML gave a 296 px card with no horizontal overflow. Text was 16 px or larger, apart from the labels at 14 px and the small print at 12 px. The buttons were 48 and 52 px high. The lowest text contrast was 6.08 in light mode and 8.25 in dark mode. The inbox showed the time and place beside the subject, and nothing of the card.

[Browser checks](../../../frontend/e2e/specs/emails.spec.ts) hold the email that the server builds to its [mock](../../mocks/notifications/morning-email/default.html) at 320, 390, 600 and 1280 px in both themes, and open it again without its style sheet and pictures. Nobody has read it in Gmail, Outlook or Apple Mail yet.

## Criterion coverage

| Criteria | Evidence |
|---|---|
| L2-183.1–2, L2-184.1–2 | [Preference rows](../../../frontend/e2e/specs/email-preferences.spec.ts) and [layout](../../../frontend/e2e/specs/morning-pick-layout.spec.ts) check hints, native choices, immediate feedback, failure and accessible targets. |
| L2-183.3–7 | [Morning job](../../../backend/tests/Oggio.Tests/MorningEmailTests.cs) and [preferences](../../../backend/tests/Oggio.Tests/EmailPreferencesTests.cs) cover next morning, opt-out before retry, independent consent, Google address and a changed address. |
| L2-184.3–4, 6 and L2-189.9 | [Time and place](../../../backend/tests/Oggio.Tests/MorningEmailTimingTests.cs) checks all five times, relocation and missing zone. [Clock cases](../../../backend/tests/Oggio.Tests/MorningEmailTests.cs) verify invalid and repeated local times. |
| L2-184.5 | The March run above verifies the scheduler and local relay. Deployment evidence is pending. |
| L2-189.1–5 | [Message comparison](../../../backend/tests/Oggio.Tests/MorningEmailTests.cs) and [single pick and confidence](../../../backend/tests/Oggio.Tests/MorningEmailTimingTests.cs) verify Today at send time, reasons, quiet days, privacy, links and confidence. |
| L2-189.6, 8 | [SMTP and retries](../../../backend/tests/Oggio.Tests/MailDeliveryTests.cs) verify multipart content, headers, one-click cancellation, temporary and permanent refusal, the cutoff and a lost reply. |
| L2-189.7, 10 | [The look](../../../frontend/e2e/specs/emails.spec.ts) verifies the column, sizes, buttons, contrast and both themes beside the mocks, then without a style sheet and pictures. |

Run from the repository root.

```sh
dotnet test backend/tests/Oggio.Tests -c Release --filter 'FullyQualifiedName~MorningEmail|FullyQualifiedName~SundayEmail|FullyQualifiedName~MailDelivery|FullyQualifiedName~EmailPreferences|FullyQualifiedName~DeliverySafeguard|FullyQualifiedName~EmailLook'
cd frontend
npm run build
npm run e2e -- email-preferences morning-pick-layout unsubscribe emails
```
