import { AdminPage } from './admin';

type Field =
  | 'Summary'
  | 'About'
  | 'Good to know'
  | 'Ages'
  | 'Price note'
  | 'Address'
  | 'Organiser'
  | 'By car'
  | 'By transit'
  | 'By bike'
  | 'On foot';

/** The optional details staff add to one event (L2-303). */
export class AdminDetailsPage extends AdminPage {
  readonly tabs = this.main.getByRole('navigation', { name: 'Event' });
  readonly detailsTab = this.tabs.getByRole('link', { name: 'Details' });
  readonly form = this.main.locator('form');
  readonly facts = this.main.locator('.page-heading p');
  readonly publicLink = this.main.getByRole('link', { name: /^View event page/ });
  readonly statusField = this.main.getByRole('combobox', { name: 'Status' });
  readonly gettingThere = this.main.getByRole('group', { name: 'Getting there' });
  readonly ways = this.gettingThere.getByRole('textbox');
  readonly statusOptions = this.statusField.getByRole('option');
  readonly saveButton = this.button('Save');
  readonly changed = this.main.locator('.changed');
  readonly summary = this.main.locator('.errors');
  readonly problem = this.main.locator('og-alert');
  readonly skeletons = this.main.locator('og-skeleton');
  readonly leaveDialog = this.page.getByRole('alertdialog', { name: 'Leave without saving?' });
  readonly problemLinks = this.summary.getByRole('link');
  readonly keepButton = this.leaveDialog.getByRole('button', { name: 'Keep editing' });
  readonly eventsLink = this.main.getByRole('link', { name: 'Events', exact: true });

  field(name: Field) {
    return this.main.getByRole('textbox', { name, exact: true });
  }
  /** The count beside a field: how many characters remain, or how many are over. */
  counter(name: Field) {
    return this.main
      .locator('og-form-field')
      .filter({ has: this.page.getByRole('textbox', { name, exact: true }) })
      .locator('.field__counter');
  }
  write(name: Field, words: string) {
    return this.field(name).fill(words);
  }
  choose(status: 'Running as listed' | 'Sold out' | 'Cancelled') {
    return this.statusField.selectOption(status);
  }
  showDetails() {
    return this.detailsTab.click();
  }
  returnToEvents() {
    return this.link('Return to Events').click();
  }
  save() {
    return this.saveButton.click();
  }
  showProblem(words: string) {
    return this.summary.getByRole('link', { name: words }).click();
  }
  reloadDetails() {
    return this.button('Reload').click();
  }
  retry() {
    return this.button('Try again').click();
  }
  leave() {
    return this.eventsLink.click();
  }
  keepEditing() {
    return this.keepButton.click();
  }
  leaveWithoutSaving() {
    return this.leaveDialog.getByRole('button', { name: 'Leave without saving' }).click();
  }

  override open(id = 'seashore') {
    return super.open(`/events/${id}/details`);
  }
}
