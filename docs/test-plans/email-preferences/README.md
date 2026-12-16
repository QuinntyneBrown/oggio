# Saving preferences and stopping an email

[Journey](../../journeys.md#email-and-notifications) · [Design](../../detailed-designs/account/schedule-the-morning-email/README.md) · [Phone](phone.png) · [Desktop](desktop.png)

Use fictional accounts and a loopback inbox. The SMTP tests supply both the sender and the recipient on the test machine. No production relay, personal mailbox or external domain configuration is needed to check the messages handed to SMTP.

| Criteria | What to verify |
| --- | --- |
| L2-187.1–3 | [Preference controls](../../../frontend/e2e/specs/email-preferences.spec.ts) hold the reply, switch the other row and release the first. The busy control alone is disabled. Two polite messages appear in completion order and close on OK or after 4.5 seconds. |
| L2-187.4–5 | The same suite simulates a failed request, 429, 5xx and a ten-second timeout. Check rollback and the persistent alert. A 401 opens sign-in with the account return path. |
| L2-187.6–8 | Check the message icon, edge offsets, reduced motion and return during a pending write. [Layout checks](../../../frontend/e2e/specs/morning-pick-layout.spec.ts) cover the three rows. [API checks](../../../backend/tests/Oggio.Tests/EmailPreferencesTests.cs) read independent changes back from the signed-in account. |
| L2-192.1–3 | [SMTP delivery](../../../backend/tests/Oggio.Tests/MailDeliveryTests.cs) parses both multipart messages, compares footer and one-click headers, then posts each captured link without a session. API checks repeat the POST and verify the other choice is unchanged. |
| L2-192.4–7 | [Confirmation page](../../../frontend/e2e/specs/unsubscribe.spec.ts) checks both kinds, focus, retry, expired copy and account links. API checks prove a scanner GET keeps consent, responses prohibit caching and referrers, and a link works one second before 90 days but fails at expiry. |
| L2-192.8–9 | A temporary send failure queues a retry. Unsubscribing suppresses it while the Sunday message still arrives. A link issued before turning the switch off and on works again. |

Run from the repository root, with a local .NET SDK and the frontend dependencies installed.

```sh
dotnet test backend/tests/Oggio.Tests -c Release --filter 'FullyQualifiedName~EmailPreferencesTests|FullyQualifiedName~MailDeliveryTests'
cd frontend
npm run build
npx playwright test e2e/specs/email-preferences.spec.ts e2e/specs/unsubscribe.spec.ts e2e/specs/morning-pick-layout.spec.ts
```

On 16 December 2026 the delivery endpoint incorrectly advertised email with a missing, malformed or three-byte key. All three checks now pass. A controlled change accepting the exact expiry instant produced 200 where the boundary check required 404. Restoring the strict expiry comparison passed. The verification covers the local delivery contract. Provider retention and sender alignment require separate deployment evidence in [#326](https://github.com/QuinntyneBrown/oggio/issues/326).
