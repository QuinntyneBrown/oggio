import {
  afterRenderEffect,
  computed,
  DestroyRef,
  DOCUMENT,
  type ElementRef,
  inject,
  linkedSignal,
  signal,
  type Signal,
  untracked,
} from '@angular/core';

/** A first guess at a row's height in pixels, used until a row has been measured. */
const estimate = 88;
/** The most rows in the page at once, so a very tall screen can't render everything (L2-403 3). */
const most = 60;

/** One row to render, with its place in the list counting from 1. */
export interface VirtualRow<T> {
  key: string;
  item: T;
  position: number;
  spacer?: undefined;
}
/** Room kept for rows that are not in the page. */
export interface VirtualSpacer {
  key: string;
  spacer: number;
}
export type VirtualBlock<T> = VirtualRow<T> | VirtualSpacer;

/**
 * A list virtually scrolled against the page (L2-403), the way Find outings is (L2-112).
 * Only the rows on screen and one screen height above and below are rendered, with a spacer
 * for the height of the rest. The row holding keyboard focus and its neighbours stay rendered,
 * so Tab and Shift+Tab reach every row. Create it in an injection context; the list element
 * holds `li[data-key]` rows and handles `focusin` and `focusout` with `focusIn` and `focusOut`.
 */
export class VirtualRows<T> {
  private readonly document = inject(DOCUMENT);
  /** The list's top relative to the viewport, and the viewport height. */
  private readonly viewport = signal({
    top: 0,
    height: this.document.defaultView?.innerHeight ?? 800,
  });
  /** Measured heights by key, and the height assumed for the rest. New items start again. */
  private readonly heights = linkedSignal<string[], { usual: number; rows: Map<string, number> }>({
    source: () => this.keys(),
    computation: () => ({ usual: 0, rows: new Map() }),
  });
  /** The key of the row that holds keyboard focus. */
  private readonly focused = signal<string | null>(null);
  private frame = 0;
  private shown: string[] | null = null;
  /** A row to bring into view once the rows around it have been measured. */
  private revealing: { key: string; top: number | null; tries: number } | null = null;

  /** The keys in order. An edit to one item keeps them, so the list stays where it is. */
  private readonly keys = computed(() => this.items().map(this.keyOf), {
    equal: (a, b) => a.length === b.length && a.every((key, i) => key === b[i]),
  });
  /** offsets[i] is the top of row i within the list; the last is the list's height. */
  private readonly offsets = computed(() => {
    const { usual, rows } = this.heights();
    const offsets = [0];
    for (const [i, key] of this.keys().entries())
      offsets.push(offsets[i] + (rows.get(key) ?? (usual || estimate)));
    return offsets;
  });
  /** The rows near the screen: one screen height above and below the visible part. */
  private readonly range = computed(() => {
    const offsets = this.offsets();
    const count = this.keys().length;
    const { top, height } = this.viewport();
    const from = -top - height;
    // At least the first screenful, even while the list waits below other content.
    const to = Math.max(-top + 2 * height, height);
    let start = 0;
    while (start < count - 1 && offsets[start + 1] <= from) start++;
    let end = start;
    while (end < count && offsets[end] < to && end - start < most) end++;
    return { start, end: Math.max(end, Math.min(count, start + 1)) };
  });
  /** The rows in the range, plus the focused row and its neighbours wherever they are. */
  private readonly rendered = computed(() => {
    const { start, end } = this.range();
    const rows = new Set<number>();
    for (let row = start; row < end; row++) rows.add(row);
    const pinned = this.focused();
    const index = pinned === null ? -1 : this.keys().indexOf(pinned);
    for (const near of [index - 1, index, index + 1])
      if (index >= 0 && near >= 0 && near < this.keys().length) rows.add(near);
    return [...rows].sort((a, b) => a - b);
  });
  /** Rows to render, with a spacer for each run of rows in between. */
  readonly blocks = computed<VirtualBlock<T>[]>(() => {
    const offsets = this.offsets();
    const items = this.items();
    const keys = this.keys();
    const blocks: VirtualBlock<T>[] = [];
    const reserve = (from: number, to: number) => {
      if (to > from) blocks.push({ key: 'rows ' + from, spacer: offsets[to] - offsets[from] });
    };
    let next = 0;
    for (const row of this.rendered()) {
      reserve(next, row);
      blocks.push({ key: keys[row], item: items[row], position: row + 1 });
      next = row + 1;
    }
    reserve(next, items.length);
    return blocks;
  });

  constructor(
    private readonly items: Signal<T[]>,
    private readonly keyOf: (item: T) => string,
    private readonly list: Signal<ElementRef<HTMLElement> | undefined>,
  ) {
    const view = this.document.defaultView;
    const schedule = () => this.schedule();
    view?.addEventListener('scroll', schedule, { passive: true });
    view?.addEventListener('resize', schedule);
    const resize = new (view?.ResizeObserver ?? NoResize)(schedule);
    let watched: HTMLElement | null = null;
    // Measure what was rendered and where the list now sits.
    afterRenderEffect({
      read: () => {
        this.blocks();
        const list = this.list()?.nativeElement ?? null;
        untracked(() => {
          if (list !== watched) {
            resize.disconnect();
            if (list) resize.observe(list);
            watched = list;
          }
          this.restart(list);
          this.measure();
        });
      },
    });
    inject(DestroyRef).onDestroy(() => {
      view?.removeEventListener('scroll', schedule);
      view?.removeEventListener('resize', schedule);
      resize.disconnect();
      view?.cancelAnimationFrame?.(this.frame);
    });
  }

  focusIn(event: FocusEvent) {
    const row = (event.target as Element).closest<HTMLElement>('li[data-key]');
    if (row) this.focused.set(row.dataset['key'] ?? null);
  }

  focusOut(event: FocusEvent) {
    const next = event.relatedTarget as Node | null;
    const list = this.list()?.nativeElement;
    if (!next || !list?.contains(next)) this.focused.set(null);
  }

  /** Where a row stands against the window, or null when it is not in the page. */
  top(key: string) {
    const row = this.list()?.nativeElement.querySelector<HTMLElement>(
      `:scope > li[data-key="${CSS.escape(key)}"]`,
    );
    return row ? row.getBoundingClientRect().top : null;
  }

  /**
   * Bring a row into view, where it stood before or else centred, whether or not it is in the page yet (L2-402 3). Its place
   * comes from the measured or assumed heights, which change as rows render, so each measurement
   * that follows checks again until the row is in view.
   */
  reveal(key: string, top: number | null = null) {
    this.revealing = { key, top, tries: 0 };
    this.bringIntoView();
  }

  private bringIntoView() {
    const pending = this.revealing;
    const list = this.list()?.nativeElement;
    const view = this.document.defaultView;
    const index = pending ? this.keys().indexOf(pending.key) : -1;
    if (!pending || !list || !view || index < 0 || pending.tries++ > 10) {
      this.revealing = null;
      return;
    }
    const row = list.querySelector<HTMLElement>(
      `:scope > li[data-key="${CSS.escape(pending.key)}"]`,
    );
    const box = row?.getBoundingClientRect();
    const wanted = pending.top;
    const placed = wanted === null || (box !== undefined && Math.abs(box.top - wanted) < 1);
    if (box && box.top >= 0 && box.bottom <= view.innerHeight && placed) {
      this.revealing = null;
      return;
    }
    // Where the row is now, against the window, and where it should be: where it was, or centred.
    const offsets = this.offsets();
    const height = box?.height ?? offsets[index + 1] - offsets[index];
    const now = box ? box.top : list.getBoundingClientRect().top + offsets[index];
    const goal = wanted ?? (view.innerHeight - height) / 2;
    view.scrollTo({ top: Math.max(0, view.scrollY + now - goal), behavior: 'instant' });
  }

  /**
   * New matches start again from the first: bring the list's top back into view (L2-403 6).
   * The first matches to arrive leave the window alone, so a restored place is kept.
   */
  private restart(list: HTMLElement | null) {
    const keys = this.keys();
    if (keys === this.shown) return;
    const first = !this.shown?.length;
    this.shown = keys;
    if (first || !list) return;
    const top = list.getBoundingClientRect().top;
    if (top < 0) this.document.defaultView?.scrollBy(0, top);
  }

  /** Coalesces scroll and resize work into one measurement per frame. */
  private schedule() {
    const view = this.document.defaultView;
    if (!view?.requestAnimationFrame) return this.measure();
    if (this.frame) return;
    this.frame = view.requestAnimationFrame(() => {
      this.frame = 0;
      this.measure();
    });
  }

  private measure() {
    const list = this.list()?.nativeElement;
    if (!list?.isConnected) return;
    const { usual, rows } = this.heights();
    const heights = new Map(rows);
    let changed = false;
    list.querySelectorAll<HTMLElement>(':scope > li[data-key]').forEach((row) => {
      const key = row.dataset['key']!;
      const height = row.getBoundingClientRect().height;
      if (height > 0 && Math.abs((heights.get(key) ?? 0) - height) > 0.5) {
        heights.set(key, height);
        changed = true;
      }
    });
    if (changed) {
      const measured = [...heights.values()];
      const average = measured.reduce((a, b) => a + b, 0) / measured.length;
      this.heights.set({ usual: usual || average, rows: heights });
    }
    const top = list.getBoundingClientRect().top;
    const height = this.document.defaultView?.innerHeight ?? this.viewport().height;
    const current = this.viewport();
    if (Math.abs(current.top - top) > 0.5 || current.height !== height)
      this.viewport.set({ top, height });
    if (this.revealing && !changed) this.bringIntoView();
  }
}

class NoResize {
  observe() {}
  disconnect() {}
}
