import { AdminPage } from './admin';
import { expect } from '@playwright/test';
export class AddEventPage extends AdminPage {
  readonly alertMessage = this.page.getByRole('alert');
  readonly duplicate = this.page.getByRole('link', { name: 'Open it' });
  readonly savedMessage = this.page.getByText(/Draft saved/);
  readonly publicPage = this.page.getByRole('link', { name: 'View on oggio.ca' });
  start() {
    return this.page.getByRole('link', { name: 'Add event' }).press('Enter');
  }
  act(name: string) {
    return this.page.getByRole('button', { name, exact: true }).click();
  }
  inputNamed(name: string) {
    return this.page.getByLabel(name, { exact: true });
  }
  enter(name: string, value: string) {
    return this.inputNamed(name).fill(value);
  }
  async complete(activity = 'Music') {
    await this.page.getByRole('combobox', { name: 'Activity' }).selectOption(activity);
    for (const [name, value] of Object.entries({
      Organiser: 'Museum',
      'One-line summary': 'Hear a band',
      Date: '2027-07-12',
      Starts: '10:00',
      Ends: '12:00',
      Venue: 'Park',
      'From age': '0',
      'To age': '12',
      'Booking or info link': 'https://example.org/music',
    }))
      await this.enter(name, value);

    await this.page.getByRole('combobox', { name: 'Area' }).selectOption('Toronto');
    await this.inputNamed('Free').check();
  }
  upload(path: string) {
    return this.page.locator('input[type=file]').setInputFiles(path);
  }
  uploadPair() {
    const file = { name: 'music.png', mimeType: 'image/png', buffer: Buffer.from('fixture') };
    return this.page.locator('input[type=file]').setInputFiles([file, file]);
  }
  lastCover() {
    return this.page.getByRole('radio', { name: 'Cover' }).nth(1).check();
  }
  async simulateFailures() {
    const photo = { id: 'uploaded', src: '/images/charlie-brown-christmas.jpg', alt: '' };
    let saved: Record<string, unknown> = {};
    let retries = 0;
    let upload = 0;
    await this.page.route('**/api/admin/manual-events**', async (route) => {
      const req = route.request();
      const { pathname, search } = new URL(req.url());
      if (pathname.endsWith('/lookup')) return route.fulfill({ status: 404 });
      if (pathname.endsWith('manual-events'))
        return route.fulfill({ json: { drafts: [], areas: ['Toronto'], activities: ['Music'] } });
      if (pathname.endsWith('/images'))
        return ++upload === 1
          ? route.fulfill({ status: 400, json: { detail: 'Choose a JPG or PNG.' } })
          : route.fulfill({ json: photo });
      if (pathname.includes('/generated/'))
        return route.fulfill({
          json: { ...photo, id: 'made', alt: 'Concert', origin: 'generated' },
        });
      if (req.method() === 'PUT') {
        if (search.includes('publish=true')) {
          if (!retries++) return route.fulfill({ status: 503 });
          expect(req.postDataJSON().coverId).toBe('made');
          expect(req.postDataJSON().photos).toHaveLength(2);
          return route.fulfill({ json: { address: '/e/music-example' } });
        }
        saved = { ...req.postDataJSON(), photos: [{ ...photo, alt: 'Band' }] };
      }
      return route.fulfill({ json: saved });
    });
  }
}
