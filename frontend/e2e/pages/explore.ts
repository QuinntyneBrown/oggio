import { OutingSearch } from './outing-search';
import { Screen } from './screen';

/** Explore: one area list, Find events and everything it found. It needs no household. */
export class ExplorePage extends Screen {
  readonly path = '/explore';
  readonly search = new OutingSearch(this.page, 'event');

  open() {
    return this.page.goto(this.path);
  }
  get area() {
    return this.page.getByRole('combobox', { name: 'Area', exact: true });
  }
  get find() {
    return this.page.getByRole('button', { name: 'Find events' });
  }
  /** The same button while it works. */
  get finding() {
    return this.page.getByRole('button', { name: 'Finding events…' });
  }
  get retry() {
    return this.button('Try again');
  }
  get results() {
    return this.search.results;
  }
  /** Choose an area by name and find its events. */
  async findIn(area: string) {
    await this.area.selectOption({ label: area });
    await this.find.click();
  }
}
