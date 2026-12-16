import type { Commitment } from '@oggio/api';
import type { Page } from '@playwright/test';

/** The weekly plan editor, the same on the last setup question and on the Plans tab. */
export class PlanEditor {
  constructor(readonly page: Page) {}

  /**
   * Dismiss the editor and press its opener at the first moment the page behind can be reached.
   * That is often before the browser reports, in a later task, that the dialog closed.
   */
  closeAndReopenAtOnce(opener: string) {
    return this.page.evaluate(async (name) => {
      const dialog = document.querySelector<HTMLDialogElement>('dialog[open]')!;
      dialog.requestClose();
      const { port1, port2 } = new MessageChannel();
      while (dialog.open) {
        await new Promise((next) => {
          port1.onmessage = next;
          port2.postMessage(null);
        });
      }
      const buttons = Array.from(document.querySelectorAll('button'));
      buttons.find((button) => button.textContent!.trim() === name)!.click();
    }, opener);
  }
  get activity() {
    return this.page.getByRole('textbox', { name: 'Activity', exact: true });
  }
  get where() {
    return this.page.getByRole('textbox', { name: 'Where', exact: true });
  }
  get from() {
    return this.page.getByLabel('From');
  }
  get until() {
    return this.page.getByLabel('Until');
  }
  get group() {
    return this.page.getByRole('radiogroup', { name: 'Who goes' });
  }
  get choices() {
    return this.group.getByRole('radio');
  }
  who(name: string) {
    return this.page.getByRole('radio', { name, exact: true });
  }
  get every() {
    return this.page.getByRole('combobox', { name: 'Every', exact: true });
  }
  get sheet() {
    return this.page.getByRole('dialog');
  }
  get form() {
    return this.page.locator('og-plan-form');
  }
  get panel() {
    return this.page.locator('dialog[role="dialog"] .dialog__panel');
  }
  get trash() {
    return this.remove.locator('og-icon[name="trash"] svg');
  }
  scrim() {
    return this.page.mouse.click(4, 4);
  }
  get days() {
    return this.every.getByRole('option');
  }
  get chevron() {
    return this.form.locator('og-icon[name="chevron-down"] svg');
  }
  get add() {
    return this.page.getByRole('button', { name: 'Add plan', exact: true });
  }
  get save() {
    return this.page.getByRole('button', { name: 'Save changes', exact: true });
  }
  get remove() {
    return this.page.getByRole('button', { name: 'Remove this plan', exact: true });
  }
  /** The confirmation shown before a plan is removed outside setup. */
  confirmation(name?: string) {
    return this.page.getByRole('alertdialog', name ? { name: `Remove ${name}?` } : {});
  }
  get keep() {
    return this.page.getByRole('button', { name: 'Keep it', exact: true });
  }
  get confirmRemove() {
    return this.page.getByRole('button', { name: 'Remove plan', exact: true });
  }
  /** The listed plan's button, which opens it in the editor. */
  plan(name: string) {
    return this.page.getByRole('button', { name: 'Change ' + name, exact: true });
  }
  get titles() {
    return this.page.locator('main li h2');
  }

  async fill(plan: Partial<Omit<Commitment, 'id'>>) {
    if (plan.name !== undefined) await this.activity.fill(plan.name);
    if (plan.who) await this.who(plan.who).check();
    if (plan.day) await this.every.selectOption(plan.day);
    if (plan.start) await this.from.fill(plan.start);
    if (plan.end) await this.until.fill(plan.end);
    if (plan.where) await this.where.fill(plan.where);
  }
  async addPlan(plan: Partial<Omit<Commitment, 'id'>>) {
    await this.fill(plan);
    await this.add.click();
  }
  change(name: string) {
    return this.plan(name).click();
  }
  /** Opens a plan and removes it; outside setup the removal is confirmed first. */
  async removePlan(name: string, confirm = true) {
    await this.change(name);
    await this.remove.click();
    if (confirm) await this.confirmRemove.click();
  }
}
