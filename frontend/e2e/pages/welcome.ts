import { Screen } from './screen';
import { PrivacyDialog } from './privacy';

/** The first screen: Welcome before a household exists, Welcome back while setup is unfinished. */
export class WelcomePage extends Screen {
  readonly privacy = new PrivacyDialog(this.page);

  open(path = '/') {
    return this.page.goto(path);
  }
  get brand() {
    return this.page.getByRole('img', { name: 'Oggio', exact: true });
  }
  get headline() {
    return this.page.getByRole('heading', { level: 1, name: "Oggio — today's pick", exact: true });
  }
  get featured() {
    return this.main.getByRole('article');
  }
  get photo() {
    return this.featured.locator('img');
  }
  photoWidth() {
    return this.photo.evaluate((image: HTMLImageElement) => image.naturalWidth);
  }
  async details() {
    const facts = await this.featured.getByRole('listitem').allInnerTexts();
    return {
      title: await this.featured.getByRole('heading').innerText(),
      date: (await this.featured.getByRole('time').innerText()).replace(/\s+/g, ' '),
      facts: facts.map((fact) => fact.trim()),
      alt: await this.photo.getAttribute('alt'),
    };
  }
  get header() {
    return this.main.locator('header');
  }
  get footer() {
    return this.main.locator('.landing__foot');
  }
  /** Prefer the action beside the pick or in the sticky footer when the header repeats it. */
  get findEvents() {
    return this.button('Find events').last();
  }
  get carryOn() {
    return this.button('Carry on').last();
  }
  get startOver() {
    return this.button('Start over').last();
  }
  /** Shown once after the household is deleted. */
  get deleted() {
    return this.status.filter({
      hasText: "Everything's deleted. Your household is gone from Oggio.",
    });
  }
  welcomeBack(name?: string) {
    return this.heading(name ? `Welcome back, ${name}.` : 'Welcome back.');
  }
  /** The saved question that Carry on returns to. */
  stoppedAt(question: string) {
    return this.text(`You stopped at "${question}"`);
  }
  start() {
    return this.findEvents.click();
  }
  resume() {
    return this.carryOn.click();
  }
}
