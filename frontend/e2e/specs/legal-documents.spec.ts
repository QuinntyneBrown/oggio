// Acceptance Test
// Traces to: L2-153, L2-165
// Description: Read the sign-up terms and privacy policy directly in either theme without starting a session.
import { expect, test } from '../fixtures/pages';
import { LegalDocument } from '../pages/legal-document';

for (const colorScheme of ['light', 'dark'] as const) {
  test.describe(colorScheme, () => {
    test.use({ colorScheme, viewport: { width: 320, height: 820 } });

    test('public terms and privacy pages work without an account or household', async ({
      page,
    }) => {
      const document = new LegalDocument(page);
      const requests: string[] = [];
      page.on('request', (request) => {
        const url = new URL(request.url());
        if (url.pathname.startsWith('/api/') || url.hostname.endsWith('google.com'))
          requests.push(url.pathname);
      });
      await document.open('/terms');
      await expect(document.title).toHaveText('Oggio terms of use');
      await page.keyboard.press('Tab');
      await expect(document.link('Skip to content')).toBeFocused();
      await page.keyboard.press('Enter');
      await expect(document.main).toBeFocused();
      await expect(document.sections).toHaveText([
        'Using Oggio',
        'Planning an outing',
        'Your account and household',
        'No guarantees',
        'Changes to these terms',
        'The law that applies',
        'Questions',
      ]);
      // What a family must not do is a plain list, and nothing in the terms is a numbered step.
      await expect(document.bullets).toHaveCount(5);
      await expect(document.steps).toHaveCount(0);
      await expect(document.main).toContainText(/Last updated \d{1,2} [A-Z][a-z]+ \d{4}\./);
      // A family can read who it is agreeing with on this site. The file may wrap mid-sentence.
      await expect(document.main).toContainText(/The\s+operator\s+of\s+oggio\.ca\s+is\s+[^.]+\./);
      await expect(document.main).not.toContainText('**');
      // A full stop sits against the link it follows.
      await expect(document.main).toContainText('follow the private reporting instructions.');
      for (const link of await document.documentLinks())
        expect(link).toMatch(/^(https:\/\/|\/(terms|privacy)|#)/);
      expect(await document.hasOverflow()).toBe(false);
      expect(await document.accessibilityIssues()).toEqual([]);
      await document.link('privacy policy').focus();
      await page.keyboard.press('Enter');
      await expect(page).toHaveURL('/privacy');
      await expect(document.title).toHaveText('Household data in Oggio');
      await expect(document.title).toHaveCount(1);
      await expect(document.heading('Optional family accounts')).toBeVisible();
      await expect(document.heading('Delete a household')).toBeVisible();
      await expect(document.heading('Planned for accounts')).toBeVisible();
      await expect(document.heading('Share an event')).toBeVisible();
      await expect(document.heading('Collection email updates')).toBeVisible();
      // What is stored, the pending export, sharing and collection emails.
      await expect(document.dataTables).toHaveCount(4);
      // Deleting a household is three steps in order.
      await expect(document.steps).toHaveCount(3);
      await expect(document.bullets).toHaveCount(0);
      await expect(document.main).toContainText('Google');
      await expect(document.main).toContainText('IP geolocation by DB-IP.com.');
      await expect(document.main).not.toContainText('**');
      for (const link of await document.documentLinks())
        expect(link).toMatch(/^(https:\/\/|\/(terms|privacy)|#)/);
      expect(await document.hasOverflow()).toBe(false);
      expect(await document.accessibilityIssues()).toEqual([]);
      expect(requests).toEqual([]);
    });
  });
}
