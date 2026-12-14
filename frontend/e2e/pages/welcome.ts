import { Screen } from './screen';
import { PrivacyDialog } from './privacy';

/** The first screen: Welcome before a household exists, Welcome back while setup is unfinished. */
export class WelcomePage extends Screen {
  readonly privacy = new PrivacyDialog(this.page);

  open() {
    return this.page.goto('/');
  }
  get brand() {
    return this.page.getByRole('img', { name: 'Oggio', exact: true });
  }
  get headline() {
    return this.heading('One good thing to do today, picked for your family.');
  }
  /** The illustration panel beside Welcome on wide screens. */
  get aside() {
    return this.page.getByRole('complementary');
  }
  get getStarted() {
    return this.button('Get started');
  }
  get carryOn() {
    return this.button('Carry on');
  }
  get startOver() {
    return this.button('Start over');
  }
  /** Shown once after the household is deleted. */
  get deleted() {
    return this.text("Everything's deleted. Your household is gone from Oggio.");
  }
  welcomeBack(name?: string) {
    return this.heading(name ? `Welcome back, ${name}.` : 'Welcome back.');
  }
  /** The saved question that Carry on returns to. */
  stoppedAt(question: string) {
    return this.text(`“${question}”`);
  }
  start() {
    return this.getStarted.click();
  }
  resume() {
    return this.carryOn.click();
  }
}
