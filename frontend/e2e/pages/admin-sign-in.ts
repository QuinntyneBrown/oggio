import { AdminPage } from './admin';

export class AdminSignInPage extends AdminPage {
  readonly google = this.button('Continue with Google');
  readonly waiting = this.button('Waiting for Google…');
  readonly switchAccount = this.button('Use another Google account');
  readonly preview = this.page.getByRole('complementary', { name: 'Current home page event' });
  readonly event = this.preview.getByRole('heading');
  readonly cover = this.preview.getByRole('img');
  readonly unconfigured = this.page.getByText(/hasn’t been set up/);

  visit(state?: 'denied' | 'error') {
    return this.open(state ? '/sign-in?state=' + state : '/sign-in');
  }
  continueWithGoogle() {
    return this.google.click();
  }
  continueByKeyboard() {
    return this.google.press('Enter');
  }
  useAnotherAccount() {
    return this.switchAccount.click();
  }
  retry() {
    return this.button('Try again').click();
  }
}
