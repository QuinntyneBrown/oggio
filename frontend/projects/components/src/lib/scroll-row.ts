import { afterRenderEffect, Directive, ElementRef, inject, input, signal } from '@angular/core';

/**
 * A list that scrolls sideways. It knows whether it is at either end, moves by four fifths of its width, and
 * brings whatever takes focus fully into view. Nothing moves by itself (L2-139, L2-320).
 */
@Directive({
  selector: 'ul[ogScrollRow]',
  exportAs: 'ogScrollRow',
  host: { '(scroll)': 'measure()', '(focusin)': 'reveal($event)' },
})
export class ScrollRow {
  /** What the list shows. The ends move when it changes. */
  readonly items = input.required<unknown>({ alias: 'ogScrollRow' });
  readonly atStart = signal(true);
  readonly atEnd = signal(false);
  private readonly track = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  constructor() {
    afterRenderEffect((cleanup) => {
      this.items();
      this.measure();
      if (typeof ResizeObserver === 'undefined') return;
      const watch = new ResizeObserver(() => this.measure());
      watch.observe(this.track);
      cleanup(() => watch.disconnect());
    });
  }

  protected measure() {
    const { scrollLeft, clientWidth, scrollWidth } = this.track;
    this.atStart.set(scrollLeft <= 1);
    this.atEnd.set(scrollLeft + clientWidth >= scrollWidth - 1);
  }

  move(direction: -1 | 1) {
    const still = matchMedia('(prefers-reduced-motion: reduce)').matches;
    this.track.scrollBy({
      left: direction * 0.8 * this.track.clientWidth,
      behavior: still ? 'instant' : 'smooth',
    });
  }

  protected reveal(event: FocusEvent) {
    const target = event.target as Element;
    const options = { block: 'nearest', inline: 'nearest', behavior: 'instant' } as const;
    target.closest('li')?.scrollIntoView(options);
    // A tall poster's link can reach past its item, so the focused control itself comes into view too.
    target.scrollIntoView(options);
  }
}
