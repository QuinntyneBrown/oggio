import { Component, computed, ElementRef, inject, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Icon, TagList } from '@oggio/components';
import type { Direction } from './deck';
import type { SwipeItem } from './swipe-item';

/** How far a card must be dragged, or how fast it must be flicked, to count as a swipe (L2-409). */
const FAR = 120;
const FAST = 650;
const AWAY = 900;
/** A pointer that has not moved for this long, in milliseconds, has stopped. */
const REST = 100;

/**
 * The top card of the deck (L2-407). It follows a sideways drag, shows which way it is going, and leaves or
 * springs back when it is let go (L2-409). What a swipe means is the deck's business, not the card's.
 */
@Component({
  selector: 'og-swipe-card',
  imports: [Icon, RouterLink, TagList],
  styleUrl: './swipe-card.scss',
  host: { '[class]': '"from-" + enter()' },
  template: `
    @let item = this.item();
    <article
      [class.held]="held()"
      [style.transform]="transform()"
      [style.--pull]="glow() ? pull() : 0"
      [class.right]="x() > 0"
      (pointerdown)="down($event)"
      (pointermove)="move($event)"
      (pointerup)="up($event)"
      (pointercancel)="cancel()"
    >
      <div class="photo" [class.veiled]="veiled()">
        @if (shown(); as picture) {
          <img [src]="picture.src" [alt]="picture.alt" draggable="false" />
        } @else {
          <span class="none"><og-icon name="image-off" />No image yet</span>
        }
        <ng-content />
        @if (x() > 8) {
          <span class="stamp stamp--go" [style.opacity]="reach()">{{ stamp() }}</span>
        } @else if (x() < -8) {
          <span class="stamp stamp--skip" [style.opacity]="reach()">Skip</span>
        }
      </div>
      <div class="body">
        <h2>{{ item.title }}</h2>
        <div class="lines">
          @for (line of item.lines; track $index) {
            <p>
              <og-icon [name]="line.icon" /><span>{{ line.text }}</span>
            </p>
          }
        </div>
        <div class="tags">
          @if (item.tags.length) {
            <og-tag-list [tags]="item.tags" [most]="4" />
          } @else {
            <span class="quiet">No tags yet</span>
          }
        </div>
        <div class="foot">
          @if (item.status; as status) {
            <span class="standing" [class.on]="status.on"
              ><span class="dot"></span>{{ status.label }}</span
            >
          }
          @if (item.site; as site) {
            <a class="text-action site" [href]="site" target="_blank" rel="noopener noreferrer"
              >Organiser site<span class="sr-only"> for {{ item.title }} (opens in a new tab)</span
              ><og-icon name="external-link"
            /></a>
          }
          @if (item.details; as details) {
            <a class="text-action" [routerLink]="details"
              >Details<span class="sr-only"> of {{ item.title }}</span
              ><og-icon name="arrow-up-right"
            /></a>
          }
        </div>
      </div>
    </article>
  `,
})
export class SwipeCard {
  readonly item = input.required<SwipeItem>();
  /** A picture shown in the cover's place, such as an unsaved preview (L2-410). */
  readonly preview = input<{ src: string; alt: string } | null>(null);
  /** A picture is being made for this card, so the one it shows is veiled (L2-410). */
  readonly veiled = input(false);
  /** Whether the card draws its own glow. The graphics draw it when they run (L2-411). */
  readonly glow = input(true);
  /** The words of the right stamp: "+ Date Night", "+ 2 tags" or "Next". */
  readonly stamp = input.required<string>();
  /** Where the card comes from: the stack, or the side it left by when a swipe is undone. */
  readonly enter = input<'stack' | Direction>('stack');
  /** Let go past the distance or at speed. */
  readonly released = output<Direction>();
  /** Where the card is, for whatever draws behind it. */
  readonly moved = output<{ x: number; degrees: number }>();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly x = signal(0);
  protected readonly held = signal(false);
  protected readonly shown = computed(() => this.preview() ?? this.item().image);
  /** The card turns a little as it goes, and not at all with reduced motion (L2-411). */
  private readonly degrees = computed(() =>
    this.still.matches ? 0 : Math.max(-14, Math.min(14, (this.x() / 400) * 14)),
  );
  protected readonly transform = computed(() =>
    this.x() ? `translateX(${this.x()}px) rotate(${this.degrees()}deg)` : null,
  );
  /** 0 at rest, 1 once the card is far enough to count. */
  protected readonly reach = computed(() => Math.min(1, Math.abs(this.x()) / FAR));
  protected readonly pull = computed(() => Math.min(1, Math.abs(this.x()) / 140));
  private start: { id: number; x: number; y: number } | null = null;
  private last = { x: 0, at: 0, speed: 0 };
  private readonly still = matchMedia('(prefers-reduced-motion: reduce)');

  private set(x: number) {
    this.x.set(x);
    this.moved.emit({ x, degrees: this.degrees() });
  }

  protected down(event: PointerEvent) {
    const target = event.target as Element;
    // A press on a button, a link or the image control is that control's, never a drag (L2-410).
    if (event.button !== 0 || target.closest('button, a, input, [data-no-swipe-keys]')) return;
    this.start = { id: event.pointerId, x: event.clientX, y: event.clientY };
    this.last = { x: event.clientX, at: event.timeStamp, speed: 0 };
  }
  protected move(event: PointerEvent) {
    const start = this.start;
    if (!start || start.id !== event.pointerId) return;
    const [dx, dy] = [event.clientX - start.x, event.clientY - start.y];
    if (!this.held()) {
      // Up and down is the page scrolling.
      if (Math.abs(dx) < 6 || Math.abs(dx) < Math.abs(dy)) return;
      this.held.set(true);
      // The card keeps the pointer when it leaves the card. A pointer that can't be kept still drags.
      try {
        (event.currentTarget as Element).setPointerCapture(event.pointerId);
      } catch {
        /* not a pointer the browser tracks */
      }
    }
    const elapsed = event.timeStamp - this.last.at;
    if (elapsed > 0)
      this.last = {
        x: event.clientX,
        at: event.timeStamp,
        speed: ((event.clientX - this.last.x) / elapsed) * 1000,
      };
    this.set(dx);
  }
  protected up(event: PointerEvent) {
    if (!this.start || this.start.id !== event.pointerId) return;
    this.start = null;
    if (!this.held()) return;
    this.held.set(false);
    // A card held still and then let go was not flicked.
    const speed = event.timeStamp - this.last.at > REST ? 0 : this.last.speed;
    const x = this.x();
    if (x > FAR || (x > 0 && speed > FAST)) this.released.emit('right');
    else if (x < -FAR || (x < 0 && speed < -FAST)) this.released.emit('left');
    else this.back();
  }
  protected cancel() {
    this.start = null;
    this.held.set(false);
    this.back();
  }

  /** The card leaves by one side. Resolves when it has gone, at once with reduced motion (L2-411). */
  fly(direction: Direction) {
    if (this.still.matches) return Promise.resolve();
    const card = this.host.querySelector('article')!;
    return new Promise<void>((done) => {
      const end = () => {
        clearTimeout(timer);
        card.removeEventListener('transitionend', end);
        done();
      };
      // A transition that never starts, in a hidden tab for one, must not hold the deck up.
      const timer = setTimeout(end, 450);
      card.addEventListener('transitionend', end);
      this.set(direction === 'right' ? AWAY : -AWAY);
    });
  }
  /** The card returns to the middle. */
  back() {
    this.set(0);
  }
}
