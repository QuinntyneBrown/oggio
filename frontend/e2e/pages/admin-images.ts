import type { Locator } from '@playwright/test';
import { AdminPage } from './admin';
import { AdminGenerate } from './admin-generate';
import { AdminUpload } from './admin-upload';

/** Event image manager, including deep links from the catalogue and Home page. */
export class AdminImagesPage extends AdminPage {
  readonly eventsTab = this.page
    .getByRole('navigation', { name: 'Admin' })
    .getByRole('link', { name: 'Events' });
  readonly back = this.main.getByRole('link', { name: 'Events', exact: true });
  readonly retry = this.button('Try again');
  readonly banner = this.text('On the home page');
  readonly draft = this.text('Draft');
  readonly empty = this.heading('No images yet');
  readonly emptyDropZone = this.main.locator('.empty');
  readonly emptyUpload = this.emptyDropZone.getByRole('button', { name: 'Upload images' });
  readonly photos = this.main.locator('button[aria-pressed]');
  readonly addMore = this.button('Add more');
  readonly sheet = this.page.getByRole('dialog', { name: 'Image details' });
  readonly panel = this.page.getByRole('complementary', { name: 'Image details' });
  readonly detailsHeading = this.heading('Image details');
  readonly wideCrop = this.page
    .getByRole('figure')
    .filter({ hasText: /Home page, desktop|Wide screens/ })
    .locator('img');
  readonly phoneCrop = this.page.getByRole('figure').filter({ hasText: 'Phone' }).locator('img');
  readonly alt = this.page.getByRole('textbox', { name: 'Alt text' });
  readonly save = this.button('Save alt text');
  readonly setCover = this.button('Make cover');
  readonly closePanel = this.button('Close details');
  readonly uploadButton = this.button('Upload images').first();
  readonly upload = new AdminUpload(this.page);
  readonly generateButton = this.main.getByRole('button', { name: 'Generate', exact: true }).first();
  readonly generateOne = this.emptyDropZone.getByRole('button', { name: 'Generate one' });
  readonly generateTile = this.main.locator('.add.split').getByRole('button', { name: 'Generate' });
  readonly uploadTile = this.main.locator('.add.split').getByRole('button', { name: 'Upload' });
  readonly generateInstead = this.upload.dialog.getByRole('button', {
    name: 'No photo? Generate one',
  });
  readonly generate = new AdminGenerate(
    this.page.getByRole('dialog', { name: 'Generate an image' }),
  );
  readonly madeWith = this.page.locator('.made-with');
  readonly origin = this.page.getByRole('term').last();
  readonly notice = this.status.filter({ has: this.button('Dismiss') });
  readonly warning = this.text('1 image needs alt text.');
  readonly altNotice = this.main.locator('.needs-alt');
  readonly gallery = this.main.getByRole('region', { name: /^\d+ images?$/ });
  readonly noAltBadge = this.photos.getByText('No alt', { exact: true });
  readonly coverStar = this.photos.filter({ hasText: 'Cover' }).locator('svg').first();
  readonly hint = this.main.locator('.placeholder');

  textColour(part: Locator) {
    return part.evaluate((element) => getComputedStyle(element).color);
  }
  readonly confirmDelete = this.confirmation.getByRole('button', { name: 'Delete image' });
  readonly keep = this.confirmation.getByRole('button', { name: 'Keep it' });
  readonly undo = this.button('Undo');

  startGenerating() {
    return this.generateButton.click();
  }
  generateFromEmpty() {
    return this.generateOne.click();
  }
  generateFromTile() {
    return this.generateTile.click();
  }
  generateFromUpload() {
    return this.generateInstead.click();
  }
  startUpload() {
    return this.uploadButton.click();
  }
  startEmptyUpload() {
    return this.emptyUpload.click();
  }
  addImages() {
    return this.addMore.click();
  }
  dropText() {
    return this.emptyDropZone.drop({ data: { 'text/plain': 'lanterns' } });
  }
  dropIntoEmptyGallery(files: NonNullable<Parameters<Locator['drop']>[0]['files']>) {
    return this.emptyDropZone.drop({ files });
  }
  requestDeletion() {
    return this.button('Delete image').click();
  }
  openDeletionByKeyboard() {
    return this.button('Delete image').press('Enter');
  }
  openUploadByKeyboard() {
    return this.uploadButton.press('Enter');
  }
  async deleteByKeyboard() {
    await this.button('Delete image').press('Enter');
    await this.confirmDelete.press('Enter');
  }
  undoByKeyboard() {
    return this.undo.press('Enter');
  }
  focusUndo() {
    return this.undo.focus();
  }
  saveAltByKeyboard() {
    return this.save.press('Enter');
  }
  makeCoverByKeyboard() {
    return this.setCover.press('Enter');
  }
  dismissByKeyboard() {
    return this.button('Dismiss').press('Enter');
  }
  keepImage() {
    return this.keep.click();
  }
  deleteImage() {
    return this.confirmDelete.click();
  }
  undoDeletion() {
    return this.undo.click();
  }
  trackUndoWindow() {
    return this.page.clock.install();
  }
  async advanceSeconds(seconds: number) {
    // The shared toast pauses its timer while the pointer is over it.
    await this.title.hover();
    return this.page.clock.fastForward(seconds * 1000);
  }

  visit(eventId: string) {
    return this.open('/events/' + encodeURIComponent(eventId) + '/images');
  }

  photo(name: string) {
    return this.main.getByRole('button', { name });
  }

  choose(name: string) {
    return this.photo(name).click();
  }
  chooseWithKeyboard(name: string) {
    return this.photo(name).press('Enter');
  }
  picture(name: string) {
    return this.photo(name).locator('img');
  }
  hover(name: string) {
    return this.photo(name).hover();
  }
  closeDetails() {
    return this.closePanel.click();
  }
  /** Scroll the field to the middle of its dialog, as a person would on a short screen. */
  showAlt() {
    return this.alt.evaluate((field) => field.scrollIntoView({ block: 'center' }));
  }
  editAlt(alt: string) {
    return this.alt.fill(alt);
  }
  saveAlt() {
    return this.save.click();
  }
  makeCover() {
    return this.setCover.click();
  }
  dismissNotice() {
    return this.button('Dismiss').click();
  }

  goBack() {
    return this.back.click();
  }

  returnFromMissingEvent() {
    return this.link('Back to events').click();
  }

  retryLoading() {
    return this.retry.click();
  }
}
