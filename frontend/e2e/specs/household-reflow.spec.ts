// Acceptance Test
// Traces to: L2-064, L2-065, L2-066, L2-080, L2-085, L2-086
// Description: Household answers, editing, privacy and deletion stay usable and accessible at 320 px and 200% zoom in each theme.
import { editGroups, editHousehold, household as saved } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import { appearances, expectReflow, reflowSizes, setView } from '../fixtures/reflow';

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(({ page }) => setView(page, size, appearance));
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      for (const solo of [false, true]) {
        test(`saved answers and an edit for ${solo ? 'one person' : 'a family'}`, async ({
          household,
          page,
        }) => {
          await editHousehold(page, saved(solo));
          await expect(household.headline).toBeVisible();
          expect(await household.colourScheme()).toBe(theme);
          await expectReflow(household, 'Household', {
            'each saved answer': household.rows,
            'Delete everything': household.privacy.deleteEverything,
          });
          expect(await household.accessibilityIssues()).toEqual([]);

          await household.rows.first().click();
          const edit = household.edit;
          await edit.yourName.fill('  ');
          await edit.yourName.blur();
          await expect(edit.alert).toBeVisible();
          await expect(edit.save).toBeDisabled();
          await expectReflow(edit, 'Edit with an error', {
            Back: edit.up,
            'Answer field': edit.yourName,
            'Other answers': edit.others.getByRole('link'),
          });
          expect(await edit.accessibilityIssues()).toEqual([]);
        });
      }

      test('grouped edits keep the save action and focused controls in view', async ({
        household,
        page,
      }) => {
        const writes = await editGroups(page);
        const edit = household.edit;
        await household.row('Children Leo, 8 · Ada, 5').click();
        await expect(edit.save).toBeInViewport({ ratio: 1 });
        await expectReflow(edit, 'Children', {
          Name: edit.name,
          Age: edit.age,
          Interests: edit.button('Science'),
          Remove: edit.button('Remove Ada'),
          Rename: edit.link('Edit Ada’s name'),
          Add: edit.button('Add another child'),
          Cancel: edit.cancel,
          Save: edit.save,
        });
        expect(await edit.accessibilityIssues()).toEqual([]);
        await edit.link('Getting about One car · up to 25 min').click();
        await expectReflow(edit, 'Getting about', { Limit: edit.distance, Save: edit.save });
        expect(await edit.accessibilityIssues()).toEqual([]);
        await edit.link('Where you live Ottawa').click();
        await expectReflow(edit, 'Where you live', {
          City: edit.city,
          Device: edit.button('Use my location'),
          Save: edit.save,
        });
        expect(await edit.accessibilityIssues()).toEqual([]);
        await edit.link('Faith Catholic').click();
        await expect(edit.radio('Catholic')).toBeChecked();
        await expectReflow(edit, 'Faith', { Save: edit.save });
        expect(await edit.accessibilityIssues()).toEqual([]);
        expect(writes).toEqual([]);
      });

      test('delete confirmation, a failed deletion and a pending deletion', async ({
        household,
        page,
      }) => {
        const privacy = household.privacy;
        let release = () => {};
        const gate = new Promise<void>((resolve) => (release = resolve));
        let attempt = 0;
        await page.route('**/api/household', async (route) => {
          if (route.request().method() === 'GET') return route.fulfill({ json: saved() });
          if (attempt++ === 0) return route.fulfill({ status: 503 });
          await gate;
          return route.fulfill({ status: 204 });
        });
        await household.open();
        await privacy.deleteEverything.click();
        await expect(privacy.confirmDialog).toBeVisible();
        const actions = { 'Delete everything': privacy.confirm, Cancel: privacy.cancel };
        await expectReflow(household, 'Delete confirmation', actions);
        expect(await household.accessibilityIssues()).toEqual([]);

        await privacy.confirm.click();
        await expect(privacy.error).toContainText('Couldn’t delete');
        await expectReflow(household, 'Failed deletion', actions);
        expect(await household.accessibilityIssues()).toEqual([]);

        await privacy.confirm.click();
        await expect(privacy.deleting).toBeVisible();
        await expectReflow(household, 'Pending deletion', {});
        expect(await household.accessibilityIssues()).toEqual([]);
        release();
      });
    });
  }
}
