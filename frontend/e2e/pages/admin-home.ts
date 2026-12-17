import { AdminPage } from './admin';
import { PublishDialog } from './admin-publish';

export class AdminHomePage extends AdminPage {
  readonly publish = new PublishDialog(this.confirmation);
  readonly familyLink = this.link('Open oggio.ca');
  readonly preview = this.main.getByRole('region', { name: 'Preview' });
  readonly previewTitle = this.preview.getByRole('heading', { level: 3 });
  readonly panel = this.preview.locator('.preview');
  readonly card = this.preview.locator('.card');
  readonly crop = this.preview.locator('.hero');
  readonly dateNumber = this.preview.locator('.date strong');
  readonly opener = this.button('Open picker');
  readonly finder = this.main.getByRole('searchbox', { name: 'Find an event' });
  readonly photo = this.crop.getByRole('img');
  readonly date = this.preview.locator('.date');
  readonly live = this.heading('Live now');
  readonly staged = this.heading('Preview · not live yet');
  readonly events = this.main.getByRole('radiogroup', { name: 'Home page event' });
  readonly choices = this.events.getByRole('listitem');
  readonly liveChoice = this.choices.filter({ has: this.text('Live') });
  readonly clearSearch = this.button('Clear search');
  readonly more = this.button('Show more events');
  readonly replacing = this.main.locator('.publish-bar');
  readonly discardButton = this.replacing.getByRole('button', { name: 'Discard' });
  readonly publishButton = this.replacing.getByRole('button', { name: 'Put it live' });

  /** The same facts, in the same order, as `WelcomePage.details`. */
  async details() {
    const facts = await this.preview.locator('.info .inline').allInnerTexts();
    return {
      title: await this.previewTitle.innerText(),
      date: (await this.date.innerText()).replace(/\s+/g, ' '),
      facts: facts.map((fact) => fact.trim()),
      alt: await this.photo.getAttribute('alt'),
    };
  }

  override open() {
    return super.open('/home-page');
  }
  choice(title: string) {
    return this.choices.filter({ has: this.text(title) }).getByRole('radio');
  }
  picture(title: string) {
    return this.choices.filter({ has: this.text(title) }).locator('.thumbnail');
  }
  fixLink(title: string) {
    return this.link('Fix in Events for ' + title);
  }
  fix(title: string) {
    return this.fixLink(title).click();
  }
  select(title: string) {
    return this.choice(title).check();
  }
  cropOption(size: 'Desktop' | 'Phone') {
    return this.radio(size);
  }
  switchPreview(size: 'Desktop' | 'Phone') {
    return size === 'Phone'
      ? this.radio('Desktop').press('ArrowRight')
      : this.radio('Phone').press('ArrowLeft');
  }
  search(query: string) {
    return this.finder.fill(query);
  }
  clear() {
    return this.clearSearch.click();
  }
  loadMore() {
    return this.more.click();
  }
  discard() {
    return this.discardButton.click();
  }
  retry() {
    return this.button('Try again').click();
  }
  async review(title: string) {
    await this.select(title);
    await this.publishButton.click();
  }
  async reviewByKeyboard(title: string) {
    await this.select(title);
    await this.publishButton.press('Enter');
  }
  discardByKeyboard() {
    return this.button('Discard').press('Enter');
  }
  dismissNotice() {
    return this.button('Dismiss').click();
  }
}
