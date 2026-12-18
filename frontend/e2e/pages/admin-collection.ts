import { expect } from '@playwright/test';
import { AdminPage } from './admin';
import { AdminGenerate } from './admin-generate';

/** The editor of one collection, at `/collections/:id`. */
export class AdminCollectionPage extends AdminPage {
  readonly facts = this.main.locator('.page-heading p');
  readonly details = this.page.getByRole('region', { name: 'Details' });
  readonly name = this.details.getByRole('textbox', { name: 'Name' });
  readonly tagline = this.details.getByRole('textbox', { name: 'Tagline' });
  readonly intro = this.details.getByRole('textbox', { name: 'Introduction' });
  readonly slug = this.details.getByRole('textbox', { name: 'Link' });
  readonly history = this.page.getByRole('region', { name: 'History' }).getByRole('listitem');
  readonly bar = this.page.getByRole('region', { name: 'Unsaved changes' });
  readonly save = this.bar.getByRole('button', { name: 'Save draft' });
  readonly saving = this.bar.getByRole('button', { name: 'Saving…' });
  /** The bar whatever it says: unsaved, unpublished or a draft. */
  readonly foot = this.page.locator('section.save-bar');
  readonly publish = this.foot.getByRole('button', { name: /^Publish/ });
  readonly toFix = this.main.getByRole('alert').filter({ hasText: 'before publishing' });
  readonly gaps = this.toFix.getByRole('listitem');
  readonly question = this.page.getByRole('alertdialog', { name: /^Publish/ });
  readonly when = this.question.getByRole('radio');
  readonly date = this.question.getByLabel('Date', { exact: true });
  readonly time = this.question.getByLabel('Time', { exact: true });
  readonly scheduling = this.question.getByRole('button', { name: 'Scheduling…' });
  readonly viewPage = this.main.getByRole('link', { name: /^View page/ });
  readonly openPreview = this.main.getByRole('link', { name: /^Preview/ });
  readonly flag = this.main.locator('.page-heading .flag');
  readonly more = this.main.getByRole('button', { name: 'More actions' });
  readonly publishing = this.question.getByRole('button', { name: 'Publishing…' });
  readonly stale = this.main.getByRole('alert').filter({ hasText: 'changed this collection' });
  readonly leaving = this.page.getByRole('alertdialog', { name: 'Discard your changes?' });

  readonly hero = this.page.getByRole('region', { name: 'Hero image' });
  readonly chooseHero = this.hero.getByRole('button', { name: /hero image$/ });
  readonly picture = this.hero.getByRole('img');
  readonly alt = this.hero.getByRole('textbox', { name: 'Alt text' });
  readonly sheet = this.page.getByRole('dialog', { name: 'Hero image' });
  readonly generateHero = this.sheet.getByRole('button', { name: 'Generate one' });
  readonly generateSheet = this.page.getByRole('dialog', { name: 'Generate a hero image' });
  readonly generate = new AdminGenerate(this.generateSheet);
  readonly backToLibrary = this.generateSheet.getByRole('button', { name: 'Image library' });
  readonly images = this.sheet.getByRole('list', { name: 'Library' }).getByRole('button');
  readonly chosen = this.images.and(this.page.locator('[aria-pressed="true"]'));
  readonly use = this.sheet.getByRole('button', { name: 'Use this image' });
  readonly refusal = this.sheet.getByRole('alert');
  readonly uploading = this.sheet.getByRole('button', { name: 'Uploading…' });

  readonly tabs = this.main.getByRole('tab');
  readonly events = this.main.getByRole('list', { name: 'Events in this collection' });
  readonly rows = this.events.getByRole('listitem');
  readonly titles = this.rows.locator('strong');
  readonly how = this.main.getByRole('radiogroup', { name: 'How events are chosen' });
  readonly rule = this.main.getByRole('textbox', { name: 'Rule' });
  readonly ruleError = this.main.locator('[data-field="rule"] [role="alert"]');
  /** What the rule found, or why it found nothing. */
  readonly found = this.main.locator('og-collection-events-tab [role="status"].note');
  readonly pictures = this.main.getByRole('link', { name: /have no picture/ });
  readonly search = this.main.getByRole('searchbox', { name: 'Add an event' });
  readonly offers = this.main.getByRole('list', { name: 'Events to add' }).getByRole('button');

  /** The Email updates tab. */
  readonly signups = this.main.getByRole('switch', { name: 'Let families sign up for updates' });
  readonly mailFacts = this.main.locator('og-collection-emails dl > div');
  readonly cadences = this.main.getByRole('radiogroup', { name: 'Send' }).getByRole('radio');
  readonly nextEmail = this.page.getByRole('region', { name: 'Next email' });
  readonly mailed = this.nextEmail.getByRole('listitem');
  readonly headline = this.nextEmail.getByRole('textbox', { name: 'Headline' });
  readonly mailIntro = this.nextEmail.getByRole('textbox', { name: 'Intro' });
  readonly banner = this.main.locator('og-collection-emails .banner');
  readonly mailProblem = this.main.locator('og-collection-emails').getByRole('alert');
  send(every: string) {
    return this.cadence(every).check();
  }
  cadence(every: string) {
    return this.cadences.and(this.page.getByRole('radio', { name: new RegExp('^' + every) }));
  }
  setSignups(on: boolean) {
    return this.signups.setChecked(on);
  }
  readonly testEmail = this.nextEmail.getByRole('button', { name: 'Send me a test' });
  sendTest() {
    return this.testEmail.click();
  }
  retryEmails() {
    return this.mailProblem.getByRole('button', { name: 'Try again' }).click();
  }

  readonly sections = this.page.getByRole('region', { name: 'Page sections' });
  readonly blocks = this.sections.getByRole('list', { name: 'Sections' }).getByRole('listitem');
  readonly opened = this.sections.locator('button[aria-expanded="true"]');
  readonly sources = this.sections.getByLabel('Shows', { exact: true }).locator('option');
  readonly query = this.sections.getByRole('textbox', { name: 'Query' });
  readonly queryError = this.sections.locator('[data-field="query"] [role="alert"]');
  readonly addSection = this.sections.getByRole('button', { name: 'Add section' });
  readonly kinds = this.sections.getByRole('group', { name: 'Add section' }).getByRole('button');

  readonly preview = this.page.getByRole('region', { name: 'Page preview' });
  readonly previewBlocks = this.preview.getByRole('listitem');
  readonly previewEat = this.preview.locator('.eat');
  readonly previewHero = this.preview.locator('.hero img');

  readonly announced = this.main.locator('og-announcement [role="status"]');

  /** Milliseconds from typing a name until the preview has drawn it, timed inside the page. */
  async timeToPreview(name: string) {
    const preview = await this.preview.elementHandle();
    return this.name.evaluate(
      (input: HTMLInputElement, [box, words]) =>
        new Promise<number>((done) => {
          const start = performance.now();
          new MutationObserver((_, observer) => {
            if (!box!.textContent?.includes(words as string)) return;
            observer.disconnect();
            // The frame after the change, so layout and paint count too.
            requestAnimationFrame(() => setTimeout(() => done(performance.now() - start)));
          }).observe(box!, { subtree: true, childList: true, characterData: true });
          input.value = words as string;
          input.dispatchEvent(new Event('input', { bubbles: true }));
        }),
      [preview, name] as const,
    );
  }
  /** The pictures of one block of the preview. */
  thumbs(name: string) {
    return this.previewBlocks.filter({ hasText: name }).locator('img');
  }
  /** Where the preview sits against the form: beside it, or under it. */
  async previewPlace() {
    const [form, preview] = await Promise.all([
      this.main.locator('.form').boundingBox(),
      this.preview.boundingBox(),
    ]);
    return preview!.x >= form!.x + form!.width ? 'beside' : 'under';
  }
  async previewInView() {
    await this.page.evaluate(() => scrollTo(0, 600));
    return this.preview.evaluate((box) => Math.round(box.getBoundingClientRect().top));
  }
  readonly panel = this.main.getByRole('tabpanel');
  tapKey(key: string) {
    return this.page.keyboard.press(key);
  }
  /** The Places to eat tab (L2-383). */
  readonly restaurantSelect = this.page.getByRole('combobox', { name: 'Add a restaurant' });
  readonly restaurantRows = this.page.getByRole('listitem').filter({ hasText: /Move .* up/ });
  addRestaurant(name: string) {
    return this.restaurantSelect
      .selectOption({ label: name })
      .then(() => this.page.getByRole('button', { name: 'Add restaurant' }).click());
  }
  moveRestaurantDown(name: string) {
    return this.page.getByRole('button', { name: 'Move ' + name + ' down' }).click();
  }
  removeRestaurant(name: string) {
    return this.page.getByRole('button', { name: 'Remove ' + name }).click();
  }
  showTab(name: RegExp) {
    return this.tabs.filter({ hasText: name }).click();
  }
  find(words: string) {
    return this.search.fill(words);
  }
  add(title: string) {
    return this.offer(title).click();
  }
  offer(title: string) {
    return this.offers.filter({ hasText: title });
  }
  control(name: string) {
    return this.events.getByRole('button', { name, exact: true });
  }
  chooseBy(way: 'By a rule' | 'Hand-picked') {
    return this.how.getByRole('radio', { name: way }).check();
  }
  writeRule(text: string) {
    return this.rule.fill(text);
  }
  openPictures() {
    return this.pictures.press('Enter');
  }
  /** The link leads to Events, with "Needs images" chosen. */
  async showsNeedsImages() {
    await expect(this.page).toHaveURL(/\/events\?show=needs-images$/);
    await expect(this.main.getByRole('tab', { name: /Needs images/ })).toHaveAttribute(
      'aria-selected',
      'true',
    );
  }
  /** Presses Enter on a button, as a keyboard user does. */
  enter(name: string) {
    return this.control(name).press('Enter');
  }
  pressControl(name: string) {
    return this.control(name).click();
  }
  /** The button that opens a section. It reads the kind, then the summary. */
  block(name: string | RegExp) {
    return this.blocks.locator('button[aria-expanded]').filter({ hasText: name });
  }
  toggle(name: string | RegExp) {
    return this.block(name).press('Enter');
  }
  field(label: string) {
    return this.sections.getByLabel(label, { exact: true });
  }
  fillField(label: string, words: string) {
    return this.field(label).fill(words);
  }
  show(option: string) {
    return this.field('Shows').selectOption({ label: option });
  }
  sectionControl(name: string) {
    return this.sections.getByRole('button', { name, exact: true });
  }
  pressSection(name: string) {
    return this.sectionControl(name).press('Enter');
  }
  async addKind(kind: string) {
    await this.startAdding();
    await this.pickKind(kind);
  }
  pickKind(kind: string) {
    return this.kinds.filter({ hasText: kind }).press('Enter');
  }
  startAdding() {
    return this.addSection.press('Enter');
  }
  choose(title: string) {
    return this.sections
      .getByRole('list', { name: 'Events to choose' })
      .getByRole('button', { name: title })
      .click();
  }
  startGeneratingHero() {
    return this.generateHero.click();
  }
  returnToLibrary() {
    return this.backToLibrary.click();
  }
  replaceHero() {
    return this.chooseHero.click();
  }
  pick(alt: string) {
    return this.images.filter({ has: this.page.getByRole('img', { name: alt }) }).click();
  }
  useImage() {
    return this.use.click();
  }
  cancelSheet() {
    return this.sheet.getByRole('button', { name: 'Cancel' }).click();
  }
  upload(name: string, mimeType: string, size = 1000) {
    return this.sheet
      .locator('input[type="file"]')
      .setInputFiles({ name, mimeType, buffer: Buffer.alloc(size) });
  }
  keep(edge: string) {
    return this.focusOn(edge).click();
  }
  focusOn(edge: string) {
    return this.hero
      .getByRole('group', { name: 'Keep in view' })
      .getByRole('button', { name: edge });
  }
  openAt(id = '00000000-0000-4000-8000-000000000001') {
    return this.open('/collections/' + id);
  }
  write(
    field: 'name' | 'tagline' | 'intro' | 'slug' | 'alt' | 'headline' | 'mailIntro',
    words: string,
  ) {
    return this[field].fill(words);
  }
  submit() {
    return this.save.click();
  }
  askToPublish() {
    return this.publish.click();
  }
  confirmPublish(choice = 'Publish now') {
    return this.question.getByRole('button', { name: choice }).click();
  }
  /** Stops the browser's clock at a moment. */
  stopClock(at: string) {
    return this.page.clock.setFixedTime(at);
  }
  chooseNow() {
    return this.question.getByRole('radio', { name: 'Now' }).check();
  }
  chooseLater() {
    return this.question.getByRole('radio', { name: /^At a date and time/ }).check();
  }
  async setTime(date: string, time: string) {
    await this.date.fill(date);
    await this.time.fill(time);
  }
  /** Opens More actions, and says whether all of it is on the screen. */
  async menuFits() {
    await this.more.press('Enter');
    const box = (await this.main.getByRole('menu', { name: 'More actions' }).boundingBox())!;
    return box.x >= 0 && box.x + box.width <= this.page.viewportSize()!.width;
  }
  readonly moreItems = this.main.getByRole('menuitem');
  readonly retiring = this.page.getByRole('alertdialog', { name: /^(Unpublish|Delete) / });
  readonly unpublishing = this.retiring.getByRole('button', { name: 'Unpublishing…' });
  openMore() {
    return this.more.press('Enter');
  }
  pressLastMore() {
    return this.moreItems.last().press('Enter');
  }
  /** Opens More actions and chooses one. */
  async chooseMore(action: string) {
    await this.more.press('Enter');
    await this.moreItems.filter({ hasText: action }).press('Enter');
  }
  cancelSchedule() {
    return this.chooseMore('Cancel schedule');
  }
  answerRetiring(choice: string) {
    return this.retiring.getByRole('button', { name: choice, exact: true }).click();
  }
  /** Follows one line of the list of things to fix. */
  fix(words: string) {
    return this.toFix.getByRole('button', { name: words }).press('Enter');
  }
  discard() {
    return this.bar.getByRole('button', { name: 'Discard' }).click();
  }
  act(action: string) {
    return this.button(action).click();
  }
  goBackToList() {
    return this.link('Collections').first().click();
  }
  answer(choice: string) {
    return this.leaving.getByRole('button', { name: choice }).click();
  }
  /** Types at the caret, as a person does, so a letter the field refuses never reaches it. */
  async typeInSlug(words: string, at: number) {
    await this.slug.evaluate((box: HTMLInputElement, place) => {
      box.focus();
      box.setSelectionRange(place, place);
    }, at);
    await this.page.keyboard.type(words);
  }
  caret() {
    return this.slug.evaluate((box: HTMLInputElement) => box.selectionStart);
  }
  /** How many rows the bar's buttons take. */
  barRows() {
    return this.foot
      .getByRole('button')
      .evaluateAll(
        (buttons) => new Set(buttons.map((button) => button.getBoundingClientRect().top)).size,
      );
  }
  /** Whether the bar covers the field that has focus. */
  async covered() {
    const [bar, field] = await Promise.all([
      this.foot.boundingBox(),
      this.page.locator(':focus').boundingBox(),
    ]);
    return field!.y + field!.height > bar!.y;
  }
  /** A radio is as large as the row around it. */
  smallInQuestion() {
    return this.question
      .locator('button, label:has(input[type="radio"]), input:not([type="radio"])')
      .evaluateAll((controls) =>
        controls
          // A press anywhere on a radio button's label chooses it.
          .filter((item) => item.checkVisibility())
          .filter((item) => (item.closest('label') ?? item).getBoundingClientRect().height < 43.9)
          .map((item) => item.textContent?.trim() || item.getAttribute('aria-label')),
      );
  }
  smallTargets() {
    return this.main.locator('a, button, input, select, textarea').evaluateAll((controls) =>
      controls
        // A press anywhere on a radio button's label chooses it.
        .filter((item) => item.checkVisibility())
        .filter((item) => (item.closest('label') ?? item).getBoundingClientRect().height < 43.9)
        .map((item) => item.textContent?.trim() || item.getAttribute('aria-label')),
    );
  }
}
