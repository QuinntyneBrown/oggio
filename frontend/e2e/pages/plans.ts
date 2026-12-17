import type { Commitment } from '@oggio/api';
import type { Page } from '@playwright/test';
import { AppScreen } from './app-screen';
import { PlanEditor } from './plan-editor';

/** The Plans tab: weekly plans, their editor and the message after each change. */
export class PlansPage extends AppScreen {
  readonly path = '/plans';
  readonly editor: PlanEditor;

  constructor(page: Page) {
    super(page);
    this.editor = new PlanEditor(page);
  }

  get headline() {
    return this.heading('Plans');
  }
  get sitterDate() {
    return this.page.getByLabel('Sitter date', { exact: true });
  }
  get recordDate() {
    return this.button('Record date');
  }
  /** The weekly list, with its lines above and below. */
  get list() {
    return this.page.locator('og-plans og-list ul');
  }
  get when() {
    return this.page.locator('.plan-row__when');
  }
  /** The rows that hold the list's place while it loads. */
  get blanks() {
    return this.page.locator('og-plans .blank li');
  }
  get evenings() {
    return this.page.getByRole('region', { name: 'Evenings for two' });
  }
  get empty() {
    return this.heading('No regular plans');
  }
  get emptyCard() {
    return this.page.locator('og-plans .empty-card');
  }
  // The header button reads "Add" below SM and "Add a plan" from there up.
  get add() {
    return this.page.locator('og-plans header').getByRole('button', { name: /^Add( a plan)?$/ });
  }
  get subline() {
    return this.text('What you do every week. Picks always leave room for these, travel included.');
  }
  get today() {
    return this.page.getByRole('list', { name: 'Today' });
  }
  get todayRows() {
    return this.today.getByRole('listitem');
  }
  get everyWeek() {
    return this.heading('Every week');
  }
  removeToday(title: string) {
    return this.button(`Remove ${title} from today’s plans`);
  }
  get weekHeading() {
    return this.heading('Your week at a glance');
  }
  get week() {
    return this.page.locator('.week-glance');
  }
  get weekBlocks() {
    return this.page.locator('.week-glance__block');
  }
  get weekDays() {
    return this.page.locator('.week-glance__day');
  }
  get toast() {
    return this.page.locator('.toast__text');
  }
  get limit() {
    return this.text('You can keep up to 30 weekly plans.');
  }
  get seeWeek() {
    return this.link('See week');
  }
  get undo() {
    return this.button('Undo');
  }
  get dismiss() {
    return this.button('Dismiss');
  }
  async addPlan(plan: Partial<Omit<Commitment, 'id'>>) {
    await this.add.click();
    await this.editor.addPlan(plan);
  }
}
