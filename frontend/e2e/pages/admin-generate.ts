import type { Locator } from '@playwright/test';

/** The panel that asks Nano Banana for pictures, inside the dialog that holds it (L2-363). */
export class AdminGenerate {
  constructor(readonly dialog: Locator) {}
  get prompt() {
    return this.dialog.getByRole('textbox', { name: 'Describe the image' });
  }
  get start() {
    return this.dialog.getByRole('button', { name: 'Generate', exact: true });
  }
  get options() {
    return this.dialog.getByRole('list', { name: 'Options' }).getByRole('button');
  }
  get pulses() {
    return this.dialog.locator('.pulse');
  }
  get status() {
    return this.dialog.locator('.status').getByRole('status');
  }
  get progress() {
    return this.dialog.locator('.status');
  }
  get instruction() {
    return this.dialog.getByRole('textbox', { name: 'Change something' });
  }
  get apply() {
    return this.dialog.getByRole('button', { name: 'Apply' });
  }
  get again() {
    return this.dialog.getByRole('button', { name: 'New options' });
  }
  get alert() {
    return this.dialog.getByRole('alert');
  }
  get note() {
    return this.dialog.locator('.note');
  }
  get field() {
    return this.dialog.locator('og-form-field').first();
  }

  option(number: number) {
    return this.dialog.getByRole('button', { name: 'Option ' + number, exact: true });
  }
  picture(number: number) {
    return this.option(number).locator('img');
  }
  use(label: string) {
    return this.dialog.getByRole('button', { name: label, exact: true });
  }
  useIt(label: string) {
    return this.use(label).click();
  }
  newOptions() {
    return this.again.click();
  }
  write(prompt: string) {
    return this.prompt.fill(prompt);
  }
  generate() {
    return this.start.click();
  }
  pick(number: number) {
    return this.option(number).click();
  }
  async change(instruction: string) {
    await this.instruction.fill(instruction);
    // Apply is enabled once the panel has the typed words, so the click never races them.
    await this.apply.click();
  }
}
