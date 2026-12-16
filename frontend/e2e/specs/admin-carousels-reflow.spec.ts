// Acceptance Test
// Traces to: L2-080, L2-085, L2-086, L2-114, L2-143, L2-144, L2-145
// Description: All four links, draft details and the picker fit at phone width and 200% zoom.
import { expect, test } from '../fixtures/admin';
import { appearances, expectReflow, reflowSizes } from '../fixtures/reflow';

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test(`carousels at ${size.name} in ${appearance.name}`, async ({ shell, carousels }) => {
      await shell.view(size, appearance);
      await shell.open('/carousels');
      await expectReflow(shell, 'Four destinations', {
        links: shell.destinations,
        new: carousels.create,
      });
      await carousels.start();
      const title = 'A long afternoon outside with the family';
      await carousels.rename(title);
      await expectReflow(carousels, 'Editor', {
        title: carousels.name,
        add: carousels.add,
        save: carousels.button('Save draft'),
      });
      await carousels.checkAccessibility();
      await carousels.openPicker();
      await expectReflow(carousels, 'Add events', {
        search: carousels.search,
        event: carousels.event('Seashore safari'),
        cancel: carousels.button('Cancel'),
      });
      await carousels.checkAccessibility();
      await carousels.escape();
      await carousels.saveNew();
      await expect(shell.title).toHaveText(title);
      await shell.navigate('Carousels');
      await expectReflow(carousels, 'Carousels', { edit: carousels.row(title) });
      await expect(carousels.rows).toContainText(['Hand-picked']);
      await expect(carousels.rows).toContainText(['Needs 3 events']);
      await carousels.checkAccessibility();
    });
  }
}
