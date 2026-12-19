import {
  afterRenderEffect,
  Component,
  computed,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import type { Pick } from '@oggio/api';
import { Destination } from '../destination';
import { EventScore } from '../event-score/event-score';
import { ScoreReason } from '../event-score/score-reason';
import { eventLink } from '../event-link';
import { Icon } from '../icon/icon';
import { sourceLink } from '../listing-source/listing-source';
import { NOT_INTERESTED } from '../not-interested/not-interested';
import { PickArt } from '../pick-art/pick-art';
import { uniqueId } from '../unique-id';

/**
 * One of today's picks as a slim strip (L2-033): the image, a facts row, the title, the venue,
 * the add pill projected as `[add]`, and ⋯ for everything else (L2-237).
 */
@Component({
  selector: 'og-pick-strip',
  imports: [Destination, EventScore, Icon, PickArt, ScoreReason],
  host: {
    '(document:pointerdown)': 'outside($event)',
    '(document:keydown.escape)': 'escape()',
  },
  styleUrl: './pick-strip.scss',
  templateUrl: './pick-strip.html',
})
export class PickStrip {
  readonly pick = input.required<Pick>();
  readonly reworded = input<string>();
  /** The Share page, once sharing is on (L2-285). */
  readonly share = input('');
  readonly saveState = input<'idle' | 'pending' | 'saved' | 'failed'>('idle');
  readonly canRephrase = input(false);
  readonly rephrasing = input(false);
  readonly save = output<void>();
  readonly rephrase = output<void>();
  protected readonly id = uniqueId();
  protected readonly menuId = 'pick-menu-' + this.id;
  protected readonly open = signal(false);
  protected readonly opener = inject(NOT_INTERESTED, { optional: true });
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly more = viewChild.required<ElementRef<HTMLButtonElement>>('more');
  private readonly menu = viewChild<ElementRef<HTMLElement>>('menu');
  protected readonly page = computed(() => {
    const { title, venue, id } = this.pick();
    return eventLink(title, venue, id);
  });
  protected readonly listing = computed(() => sourceLink(this.pick().url));
  protected readonly reason = computed(() => this.reworded() ?? this.pick().reason);
  protected readonly saveLabel = computed(
    () =>
      ({ idle: 'Save event', pending: 'Saving…', saved: 'Saved', failed: 'Retry save' })[
        this.saveState()
      ],
  );

  constructor() {
    afterRenderEffect(() => {
      if (this.open()) this.items()[0]?.focus();
    });
  }

  private items() {
    return [
      ...(this.menu()?.nativeElement.querySelectorAll<HTMLElement>('[role="menuitem"]') ?? []),
    ];
  }

  protected toggle() {
    if (this.open()) this.close();
    else this.open.set(true);
  }

  protected close(focus = true) {
    this.open.set(false);
    if (focus) this.more().nativeElement.focus();
  }

  /** Escape closes an open menu wherever focus is. A handler that returned false would cancel the key. */
  protected escape() {
    if (this.open()) this.close();
  }

  protected outside(event: PointerEvent) {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) this.close(false);
  }

  protected navigate(event: KeyboardEvent) {
    if (event.key === 'Tab') {
      this.open.set(false);
      return;
    }
    const items = this.items();
    const i = items.indexOf(event.target as HTMLElement);
    const n = items.length;
    const next =
      event.key === 'ArrowDown'
        ? (i + 1) % n
        : event.key === 'ArrowUp'
          ? (i + n - 1) % n
          : event.key === 'Home'
            ? 0
            : event.key === 'End'
              ? n - 1
              : -1;
    if (next < 0 || !n) return;
    event.preventDefault();
    items[next].focus();
  }

  protected chooseSave() {
    if (this.saveState() !== 'pending' && this.saveState() !== 'saved') this.save.emit();
    this.close();
  }

  protected hide() {
    const id = this.pick().id;
    this.close();
    if (id) this.opener?.open(id, this.more().nativeElement);
  }
}
