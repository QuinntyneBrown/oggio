import {
  afterRenderEffect,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  input,
  linkedSignal,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { SharingClient } from '@oggio/api';
import { Destination, eventLink, EventScore, Icon, ListingSource, NotInterestedButton, ShareLink } from '@oggio/components';
import { dateLabel } from '../search/date-label';
import type { SearchEvent } from '../search/event-index';

/** A first guess at a card row's height in pixels, used until the row has been measured. */
const estimate = 330;
/** The narrowest column, in rem. Matches the old `minmax(min(100%, 21rem), 1fr)` grid. */
const column = 21;
/**
 * Ceiling on window rows, so an extremely tall screen can't render everything.
 * With 3 pinned rows at 3 columns, at most (17 + 3) × 3 = 60 cards (L2-112 7).
 */
const maxRows = 17;

function clock(instant: string) {
  const hour = Number(instant.slice(11, 13));
  return (hour % 12 || 12) + ':' + instant.slice(14, 16) + (hour >= 12 ? ' pm' : ' am');
}

/** "Free", "$12", "$1,249.50", or a prompt to check. An unknown price is never shown as free. */
function cost(price: number | null) {
  if (!price) return price === 0 ? 'Free' : 'Check price';
  const cents = Number.isInteger(price) ? 0 : 2;
  return (
    '$' +
    price.toLocaleString('en-CA', { minimumFractionDigits: cents, maximumFractionDigits: cents })
  );
}

/**
 * The results of a search (L2-112). Every match is one list, virtually
 * scrolled against the page: only rows near the screen (and the row holding
 * keyboard focus) hold cards, and spacers reserve the height of the rest, so
 * the scrollbar covers the whole list.
 */
@Component({
  imports: [Destination, EventScore, Icon, ListingSource, NotInterestedButton, ShareLink],
  selector: 'og-search-results',
  styleUrl: './search-results.scss',
  templateUrl: './search-results.html',
  host: { '(window:resize)': 'schedule()', '(document:scroll)': 'schedule()' },
})
export class SearchResults {
  readonly label = input.required<string>();
  readonly events = input.required<SearchEvent[]>();
  protected readonly unscored = { number: null };
  readonly ids = input.required<number[]>();
  /** The local date where the events are. Other years are named on the cards. */
  readonly today = input.required<string>();
  readonly travel = input<string>();

  protected readonly sharing = inject(SharingClient);
  private readonly document = inject(DOCUMENT);
  private readonly list = viewChild.required<ElementRef<HTMLOListElement>>('list');
  /** Number of grid columns, from the list's width. */
  protected readonly columns = signal(1);
  private readonly gap = signal(16);
  /** The list's top relative to the viewport, and the viewport height. */
  private readonly viewport = signal({
    top: 0,
    height: this.document.defaultView?.innerHeight ?? 800,
  });
  /**
   * Measured row heights, and the height assumed for every other row. The first rows on screen
   * settle that height. Adjusting it later would move thousands of unseen rows, and the page with
   * them. New results or another column count start again from the estimate.
   */
  private readonly heights = linkedSignal<unknown, { usual: number; rows: number[] }>({
    source: () => [this.ids(), this.columns()],
    computation: () => ({ usual: 0, rows: [] }),
  });
  /** The event whose card holds keyboard focus; its row is never removed (L2-112 5). */
  private readonly focused = signal<number | null>(null);
  private frame = 0;

  private readonly rows = computed(() => Math.ceil(this.ids().length / this.columns()));
  /** offsets[i] is the top of row i within the list; offsets[rows] is the total plus one gap. */
  private readonly offsets = computed(() => {
    const { usual, rows } = this.heights();
    const offsets = [0];
    for (let row = 0; row < this.rows(); row++)
      offsets.push(offsets[row] + (rows[row] || usual || estimate) + this.gap());
    return offsets;
  });
  /** The rows near the screen: one screen height above and below the visible part (L2-112 2). */
  private readonly range = computed(() => {
    const offsets = this.offsets();
    const rows = this.rows();
    const { top, height } = this.viewport();
    const from = -top - height;
    const to = -top + 2 * height;
    let start = 0;
    while (start < rows - 1 && offsets[start + 1] <= from) start++;
    let end = start;
    while (end < rows && offsets[end] < to && end - start < maxRows) end++;
    return { start, end: Math.max(end, Math.min(rows, start + 1)) };
  });
  /** Rows that hold cards: the range, plus the focused card's row and its neighbours wherever they are. */
  private readonly rendered = computed(() => {
    const { start, end } = this.range();
    const rows = new Set<number>();
    for (let row = start; row < end; row++) rows.add(row);
    const pinned = this.focused();
    const index = pinned === null ? -1 : this.ids().indexOf(pinned);
    if (index >= 0) {
      // Its neighbours too, so Tab and Shift+Tab reach the next card in order.
      const row = Math.floor(index / this.columns());
      for (const near of [row - 1, row, row + 1])
        if (near >= 0 && near < this.rows()) rows.add(near);
    }
    return [...rows].sort((a, b) => a - b);
  });
  /**
   * Cards for the rendered rows, and one full-width spacer for each run of rows
   * in between, sized from the measured (or estimated) heights.
   */
  protected readonly visible = computed(() => {
    const offsets = this.offsets();
    const gap = this.gap();
    const columns = this.columns();
    const ids = this.ids();
    const blocks: Block[] = [];
    const reserve = (from: number, to: number) => {
      if (to > from)
        blocks.push({ key: 'rows ' + from, spacer: offsets[to] - offsets[from] - gap });
    };
    let next = 0;
    for (const row of this.rendered()) {
      reserve(next, row);
      const first = row * columns;
      ids.slice(first, first + columns).forEach((id, i) => {
        blocks.push(this.entry(id, first + i + 1));
      });
      next = row + 1;
    }
    reserve(next, this.rows());
    return blocks;
  });

  private entry(id: number, position: number): Entry {
    const item = this.events()[id];
    const dated = item.start.length === 10;
    const doubt = item.check && !dated ? ' · check ' + item.check : '';
    const end = item.end
      ? ' – ' +
        clock(item.end) +
        (item.end.slice(0, 10) === item.start.slice(0, 10) ? '' : ' next day')
      : ' · end unlisted';
    return {
      key: id,
      id,
      item,
      position,
      day: dateLabel(item.start, this.today()),
      checked: item.checkedAt ? dateLabel(item.checkedAt, this.today(), 'MMM d') : '',
      when: dated ? 'Date only · check start time' : clock(item.start) + end + doubt,
      price: cost(item.price),
      page: eventLink(item.title, item.venue, item.id),
    };
  }

  constructor() {
    void this.sharing.check();
    // Measure what was rendered and where the list now sits.
    afterRenderEffect({
      read: () => {
        this.visible();
        untracked(() => this.measure());
      },
    });
    const resize = new (this.document.defaultView?.ResizeObserver ?? NoResize)(() =>
      this.schedule(),
    );
    afterRenderEffect(() => resize.observe(this.list().nativeElement));
    inject(DestroyRef).onDestroy(() => {
      resize.disconnect();
      this.document.defaultView?.cancelAnimationFrame?.(this.frame);
    });
  }

  /** Coalesces scroll and resize work into one measurement per frame. */
  protected schedule() {
    const view = this.document.defaultView;
    if (!view?.requestAnimationFrame) return this.measure();
    if (this.frame) return;
    this.frame = view.requestAnimationFrame(() => {
      this.frame = 0;
      this.measure();
    });
  }

  protected focusIn(event: FocusEvent) {
    const item = (event.target as Element).closest<HTMLElement>('li[data-id]');
    if (item) this.focused.set(Number(item.dataset['id']));
  }

  protected focusOut(event: FocusEvent) {
    const next = event.relatedTarget as Node | null;
    if (!next || !this.list().nativeElement.contains(next)) this.focused.set(null);
  }

  private measure() {
    const list = this.list().nativeElement;
    // The list keeps its measurements while it waits behind the Share page.
    if (!list.isConnected) return;
    const view = this.document.defaultView;
    const styles = view?.getComputedStyle(list);
    const gap = parseFloat(styles?.rowGap ?? '') || this.gap();
    const rem =
      parseFloat(view?.getComputedStyle(this.document.documentElement).fontSize ?? '') || 16;
    const width = list.clientWidth;
    const columns = Math.max(1, Math.floor((width + gap) / (column * rem + gap)));
    if (gap !== this.gap()) this.gap.set(gap);
    if (columns !== this.columns()) {
      this.columns.set(columns);
      return; // Rows regroup on the next render; measure them then.
    }
    const items = list.querySelectorAll<HTMLElement>(':scope > li[data-position]');
    const { usual, rows } = this.heights();
    const heights = [...rows];
    let changed = false;
    items.forEach((item) => {
      const index = Number(item.dataset['position']) - 1;
      if (index % columns) return;
      const height = item.getBoundingClientRect().height;
      const row = index / columns;
      if (height > 0 && Math.abs((heights[row] ?? 0) - height) > 0.5) {
        heights[row] = height;
        changed = true;
      }
    });
    if (changed) {
      const measured = heights.filter((height) => height > 0);
      const average = measured.reduce((a, b) => a + b, 0) / measured.length;
      this.heights.set({ usual: usual || average, rows: heights });
    }
    const top = list.getBoundingClientRect().top;
    const height = view?.innerHeight ?? this.viewport().height;
    const current = this.viewport();
    if (Math.abs(current.top - top) > 0.5 || current.height !== height)
      this.viewport.set({ top, height });
  }
}

interface Entry {
  key: number;
  id: number;
  item: SearchEvent;
  position: number;
  day: string;
  checked: string;
  when: string;
  price: string;
  /** The event's own page, when the event has an id (L2-300). */
  page: string | null;
  spacer?: undefined;
}
type Block = Entry | { key: string; spacer: number };

class NoResize {
  observe() {}
  disconnect() {}
}
