import type { Locator } from '@playwright/test';
import { AdminPage } from './admin';
import { AdminGenerate } from './admin-generate';

/** Oggio Admin › Restaurants (L2-387). */
export class AdminRestaurantsPage extends AdminPage {
  readonly facts = this.page.locator('.page-heading p');
  readonly rows = this.page.getByRole('listitem');
  readonly search = this.page.getByRole('searchbox', { name: 'Find a restaurant' });
  readonly noneYet = this.page.getByRole('heading', { name: 'No restaurants yet' });
  readonly ask = this.page.getByRole('alertdialog');

  readonly areaChoice = this.page.getByRole('combobox', { name: 'Area' });
  readonly cuisineChoice = this.page.getByRole('combobox', { name: 'Cuisine' });
  readonly missingPhoto = this.page.getByRole('checkbox', { name: 'Missing a photo' });
  tickMissingPhoto() {
    return this.missingPhoto.check();
  }
  readonly noPermission = this.page.getByRole('heading', { name: /don’t have permission to see/ });
  readonly toFinish = this.page.getByText(/to finish before it can be published/);
  readonly viewLive = this.page.getByRole('link', { name: 'View on oggio.ca' });
  readonly alreadyListed = this.page.getByText(/is already listed/);
  readonly preview = this.page.getByRole('region', { name: 'Preview' });
  readonly openIt = this.page.getByRole('link', { name: 'Open it' });
  readonly photoInput = this.page.getByLabel('Add a photo');
  addPhoto(name: string) {
    return this.photoInput.setInputFiles({
      name,
      mimeType: 'image/jpeg',
      buffer: Buffer.from('x'),
    });
  }
  describePhoto(n: number, words: string) {
    return this.field('Describe photo ' + n).fill(words);
  }
  readonly generatePhoto = this.page.getByRole('button', { name: 'Generate a photo' });
  readonly generate = new AdminGenerate(this.page.locator('form'));
  openGenerator() {
    return this.generatePhoto.click();
  }
  async generateFrom(prompt: string) {
    if (await this.generatePhoto.isVisible()) await this.generatePhoto.click();
    await this.generate.prompt.fill(prompt);
    await this.generate.start.click();
    await this.generate.options.first().click();
    await this.choose('Add to photos');
  }
  readonly photoNotes = this.page.locator('fieldset.photos li');
  address() {
    return this.page.url();
  }
  coverOf(name: string) {
    return this.row(name).locator('img.cover');
  }
  row(name: string) {
    return this.rows.filter({ hasText: name });
  }
  show(label: string) {
    return this.page.getByRole('button', { name: new RegExp('^' + label) }).click();
  }
  find(words: string) {
    return this.search.fill(words);
  }
  act(row: string, action: string): Promise<void> {
    return this.row(row).getByRole('button', { name: action }).click();
  }
  answer(name: string) {
    return this.page.getByRole('button', { name }).click();
  }
  asking(name: string): Locator {
    return this.page.getByRole('alertdialog', { name });
  }
  readonly add = this.page.getByRole('link', { name: 'Add restaurant' });
  field(label: string) {
    return this.page.getByRole('textbox', { name: label });
  }
  enter(label: string, words: string) {
    return this.field(label).fill(words);
  }
  tick(label: string) {
    return this.page.getByRole('checkbox', { name: label }).check();
  }
  choose(name: string) {
    return this.page.getByRole('button', { name }).click();
  }
  openRow(name: string) {
    return this.row(name).getByRole('link', { name }).click();
  }
  openAdd() {
    return this.add.click();
  }
  hours(day: string, line: number, side: 'opens' | 'closes') {
    return this.page.getByLabel(`${day} line ${line} ${side}`);
  }
  setHours(day: string, line: number, opens: string, closes: string) {
    return Promise.all([
      this.hours(day, line, 'opens').fill(opens),
      this.hours(day, line, 'closes').fill(closes),
    ]);
  }
  readonly feedNotice = this.page
    .getByRole('status')
    .filter({ hasText: /Feeds show|are off in feeds/ });
  chooseFeed(count: string) {
    return this.page.getByRole('combobox', { name: 'How many' }).selectOption(count);
  }
}
