import { AdminPage } from './admin';

/** One event's live score, breakdown and history. */
export class AdminScorePage extends AdminPage {
  readonly card = this.main.getByRole('region', { name: 'Live score' });
  readonly tabs = this.main.getByRole('navigation', { name: 'Event' });
  readonly imagesTab = this.tabs.getByRole('link', { name: 'Images' });
  readonly scoreTab = this.tabs.getByRole('link', { name: 'Score' });
  readonly eventsTab = this.page
    .getByRole('navigation', { name: 'Admin' })
    .getByRole('link', { name: 'Events' });
  readonly factors = this.main.getByRole('list').first().getByRole('listitem');
  readonly history = this.main.getByRole('list').last().getByRole('listitem');
  readonly rescore = this.button('Re-score now');
  readonly retryToast = this.button('Retry');
  readonly retry = this.button('Try again');
  readonly back = this.link('Return to Events');
  readonly skeletons = this.main.locator('og-skeleton');

  showScore() {
    return this.scoreTab.click();
  }
  showImages() {
    return this.imagesTab.click();
  }
  requestRescore() {
    return this.rescore.click();
  }
  retryRescore() {
    return this.retryToast.click();
  }
  reloadScore() {
    return this.retry.click();
  }
  returnToEvents() {
    return this.back.click();
  }

  override open(id = 'seashore') {
    return super.open(`/events/${id}/score`);
  }
}
