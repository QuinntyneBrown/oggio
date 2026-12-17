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
    return this.page.getByRole('heading', { level: 1, name: 'Oggio — today’s pick', exact: true });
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
  /** The centred column that holds the heading, photo and details. */
  get container() {
    return this.main.locator('.landing__inner');
  }
  /** The rounded frame that crops the photo, and the photo as drawn inside it. */
  crop() {
    return this.featured.locator('.landing__media').evaluate((frame) => {
      const image = frame.querySelector('img')!;
      const [outer, inner] = [frame.getBoundingClientRect(), image.getBoundingClientRect()];
      return {
        ratio: outer.width / outer.height,
        fills: Math.abs(outer.width - inner.width) < 1 && Math.abs(outer.height - inner.height) < 1,
        fit: getComputedStyle(image).objectFit,
        loaded: image.complete && image.naturalWidth > 0,
      };
    });
  }
  /** The two actions of an unfinished setup, wherever this width shows them. */
  action(name: 'Carry on' | 'Start over') {
    return this.button(name).filter({ visible: true });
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
      hasText: 'Everything’s deleted. Your household is gone from Oggio.',
    });
  }
  /** Shown once after signing out of an account. */
  get signedOut() {
    return this.status.filter({
      hasText: 'You’re signed out. Your household is saved for next time.',
    });
  }
  welcomeBack(name?: string) {
    return this.heading(name ? `Welcome back, ${name}.` : 'Welcome back.');
  }
  /** The saved question that Carry on returns to. */
  stoppedAt(question: string) {
    return this.text(`You stopped at “${question}”`);
  }
  start() {
    return this.findEvents.click();
  }
  resume() {
    return this.carryOn.click();
  }
}
