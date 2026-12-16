# Morning email delivery

Traces to: L2-183, L2-184, L2-189 (L1-028, L1-008).

The [switch](../../mocks/pages/account/default.html), [off state](../../mocks/pages/account/email-off.html) and [one-column email](../../mocks/notifications/morning-email/default.html) still use the same copy. Scheduling and SMTP changes leave the [switch](../../design-system/components/switch.html), [time select](../../design-system/components/select.html) and [toast](../../design-system/components/toast.html) unchanged.

Consent must exist before the selected local instant. Enabling at 07:00 is too late for the 07:00 run. Repeating a successful save must preserve the original consent time. An account with the flag set and no consent timestamp must receive nothing. All three [boundary checks](../../../backend/tests/Oggio.Tests/MorningEmailTests.cs) failed before the fix. Two sent without prior consent and a repeated save suppressed a due email.
