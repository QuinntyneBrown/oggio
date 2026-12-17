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
  get actions() {
    return this.form.locator('.actions');
  }
  get trash() {
    return this.remove.locator('og-icon[name="trash"] svg');
  }
  scrim() {
    return this.page.mouse.click(4, 4);
  }
  pane(title: string) {
    return this.page.getByRole('region', { name: title, exact: true });
  }
  get saved() {
    return this.page.getByRole('heading', { name: 'Saved so far', exact: true });
  }
  row(name: string) {
    return this.page.getByRole('listitem').filter({ has: this.plan(name) });
  }
  get cancel() {
    return this.form.getByRole('button', { name: 'Cancel', exact: true });
  }
  removeInPane(title: string) {
    return this.form.getByRole('button', { name: 'Remove ' + title, exact: true });
  }
  get primaryButtons() {
    return this.page.locator('.onboard__col .btn--primary');
  }
  get calendar() {
    return this.page.locator('main og-icon[name="calendar"] svg');
  }
  get tilePlus() {
    return this.tile.locator('og-icon[name="plus"] svg');
  }
  get addIcon() {
    return this.add.locator('og-icon[name="plus"] svg');
  }
  get note() {
    return this.page.getByRole('status').filter({ hasText: /\d+ plans? saved/ });
  }
  get tile() {
    return this.page.getByRole('button', { name: 'Add a plan', exact: true });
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
  /** Simulate the first keystroke arriving before the frame following a row change. */
  async changeAndTypeAtOnce(name: string, text: string) {
    const field = await this.activity.elementHandle();
    await this.plan(name).evaluate(
      (opener, { field, text }) => {
        (opener as HTMLButtonElement).click();
        const input = field as HTMLInputElement;
        input.focus();
        input.value = text;
        input.dispatchEvent(new Event('input', { bubbles: true }));
      },
      { field, text },
    );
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
