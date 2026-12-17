import { Screen } from './screen';

/** The Share page. */
export class SharePage extends Screen {
  async open(kind = 'event', id = 'ab12'.repeat(16)) {
    await this.page.goto(`/share/${kind}/${id}`);
  }
  person(name: string) {
    return this.page.getByRole('checkbox', { name: 'Share with ' + name, exact: true });
  }
  /** The list row of one person, with its email line and its button. */
  row(name: string) {
    return this.page.getByRole('listitem').filter({ has: this.person(name) });
  }
  get name() {
    return this.page.getByLabel('Name', { exact: true });
  }
  get email() {
    return this.page.getByLabel('Email', { exact: true });
  }
  get note() {
    return this.page.getByRole('textbox', { name: 'Add a note (optional)' });
  }
  get send() {
    return this.page.getByRole('button', { name: /^(Share with|Pick someone|Sending)/ });
  }
  get preview() {
    return this.page.getByRole('complementary', { name: 'What they’ll get' });
  }
  async add(name: string, email: string, save = true) {
    await this.button('Add someone').click();
    await this.name.fill(name);
    await this.email.fill(email);
    if (!save) await this.page.getByLabel('Save for next time').uncheck();
    await this.button('Add').click();
  }
}
