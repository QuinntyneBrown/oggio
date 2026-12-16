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
    return this.heading('Every week');
  }
  get sitterDate() {
    return this.page.getByLabel('Sitter date', { exact: true });
  }
  get recordDate() {
    return this.button('Record date');
  }
  get empty() {
    return this.heading('No regular plans');
  }
  get add() {
    return this.button('Add');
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
