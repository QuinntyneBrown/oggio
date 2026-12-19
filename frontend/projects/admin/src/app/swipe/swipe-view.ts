import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  model,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import {
  Button,
  cleanTag,
  hasTag,
  Icon,
  TAG_STYLES,
  tagKey,
  tagProblem,
  TagTint,
  TextField,
} from '@oggio/components';
import { TagCatalogue } from '../tag-catalogue';
import { Deck, type Direction } from './deck';
import { InlineImage } from './inline-image';
import { InlineImages, type InlineSource } from './inline-images';
import { SwipeCard } from './swipe-card';
import type { SwipeItem } from './swipe-item';
import { swipeKey } from './swipe-keys';
import type { Stage } from './stage';

const list = (tags: readonly string[]) => tags.join(', ');

/**
 * One item at a time as a card (L2-407). A right swipe adds the picked tags and saves; a left swipe skips; Undo
 * takes off exactly what the last swipe added (L2-408). Drag, buttons and keys all end in `swipe` (L2-409).
 */
@Component({
  selector: 'og-swipe-view',
  imports: [Button, Icon, InlineImage, SwipeCard, TagTint, TextField],
  templateUrl: './swipe-view.html',
  styleUrl: './swipe-view.scss',
  host: { '(document:keydown)': 'key($event)' },
})
export class SwipeView {
  /** The deck as it was dealt: the list's matches, in its order. A new array deals a new deck. */
  readonly ids = input.required<readonly string[]>();
  /** Every item as it is now, by ID, so a card shows its latest tags and picture. */
  readonly lookup = input.required<ReadonlyMap<string, SwipeItem>>();
  /** The card to start on, when coming back from one item's page (L2-402). */
  readonly startAt = input<string | null>(null);
  /** The tags a right swipe adds. */
  readonly picked = model<readonly string[]>([]);
  /** What is being swiped, for the labels: "events". */
  readonly noun = input('items');
  /** Makes an item carry exactly these tags and answers with them as stored. */
  readonly save = input.required<(id: string, tags: readonly string[]) => Promise<string[]>>();
  /** How the page makes and keeps a picture for an item. Without it no card offers one (L2-410). */
  readonly imageSource = input<InlineSource | null>(null);
  /** An item's tags as stored, after a swipe or an undo saved them. */
  readonly saved = output<{ id: string; tags: string[] }>();
  /** A card was swiped away. */
  readonly passed = output<string>();
  readonly exit = output<void>();

  private readonly catalogue = inject(TagCatalogue);
  protected readonly images = inject(InlineImages);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly card = viewChild(SwipeCard);
  protected readonly deck = new Deck();
  protected readonly top = computed(() => this.item(this.deck.top()));
  protected readonly behind = computed(() =>
    this.deck
      .behind()
      .map((id) => this.item(id))
      .filter((item) => !!item),
  );
  protected readonly total = computed(() => this.deck.order().length);
  protected readonly percent = computed(() =>
    this.total() ? Math.round((Math.min(this.deck.at(), this.total()) / this.total()) * 100) : 0,
  );
  /** The words for one of them: "event". */
  protected readonly one = computed(() => this.noun().replace(/s$/, ''));
  protected readonly enter = signal<'stack' | Direction>('stack');
  protected readonly busy = signal(false);
  protected readonly said = signal<{ text: string; undo: boolean } | null>(null);
  protected readonly failed = signal('');
  /** A right swipe went by with no tag picked. */
  protected readonly nudged = signal(false);
  /** Tags typed in "New tag" that nothing carries yet. */
  private readonly made = signal<readonly string[]>([]);
  protected readonly typed = signal('');
  protected readonly problem = signal('');
  /** Every tag in use, most used first, then the new ones. */
  protected readonly offered = computed(() => {
    const inUse = this.catalogue.tags().map((one) => one.tag);
    return [
      ...inUse,
      ...[...this.made(), ...this.picked()].filter(
        (tag, at, all) => !hasTag(inUse, tag) && all.findIndex((one) => same(one, tag)) === at,
      ),
    ];
  });
  /** "Date Night", or "2 tags". */
  protected readonly adds = computed(() =>
    this.picked().length === 1 ? this.picked()[0] : `${this.picked().length} tags`,
  );
  protected readonly stamp = computed(() => (this.picked().length ? '+ ' + this.adds() : 'Next'));
  protected readonly go = computed(() => (this.picked().length ? 'Tag ' + this.adds() : 'Next'));
  protected readonly pickedList = computed(() => list(this.picked()));
  /** The right button's name starts with the words on it, then says the item and, for several tags, which. */
  protected goName(title: string) {
    const picked = this.picked();
    if (!picked.length) return 'Next ' + this.one();
    return `${this.go()} on ${title}` + (picked.length > 1 ? ': ' + list(picked) : '');
  }
  private clock?: ReturnType<typeof setTimeout>;
  private dealt = false;

  /** What draws the stack and the glow: Three.js on WebGPU or WebGL, or the page's own CSS (L2-411). */
  protected readonly renderer = signal<'css' | 'webgpu' | 'webgl'>('css');
  /** The graphics have started, or have failed to and CSS stays. */
  protected readonly settled = signal(false);
  protected readonly graphics = signal<Stage | null>(null);
  protected readonly bursts = signal(0);
  private readonly stageBox = viewChild<ElementRef<HTMLElement>>('stage');
  private readonly slotBox = viewChild<ElementRef<HTMLElement>>('slot');
  private readonly styles = inject(TAG_STYLES);
  /** How far the top card has been dragged. */
  private readonly dragged = signal(0);
  /** The token a right swipe glows in: the first picked tag's colour, or green with none picked. */
  protected readonly goToken = computed(() => {
    const [first] = this.picked();
    return first === undefined ? '--color-success-fg' : this.tagToken(first);
  });
  /** The token the glow takes now, or nothing while the card rests. */
  protected readonly glowing = computed(() =>
    this.dragged() > 4 ? this.goToken() : this.dragged() < -4 ? '--color-danger-fg' : null,
  );
  private gone = false;

  constructor() {
    void this.catalogue.ensure();
    afterNextRender(() => void this.startGraphics());
    inject(DestroyRef).onDestroy(() => {
      this.gone = true;
      this.graphics()?.dispose();
    });
    // The graphics draw the cards behind the top one, with the pictures they have now.
    effect(() => {
      const stage = this.graphics();
      if (!stage) return;
      const behind = this.deck.done() ? [] : this.behind();
      stage.setStack(
        behind.map((item) => ({ id: item.id, src: item.image?.src ?? null })),
        this.deck.done() ? null : (this.top()?.id ?? null),
      );
    });
    // They are told where the card is, and again whenever the stage or the card changes size.
    effect((onCleanup) => {
      const stage = this.graphics();
      const box = this.stageBox()?.nativeElement;
      const slot = this.slotBox()?.nativeElement;
      if (!stage || !box || !slot) return;
      const measure = () => {
        const [outer, card] = [box.getBoundingClientRect(), slot.getBoundingClientRect()];
        stage.layout(
          outer.width,
          outer.height,
          card.width,
          card.height,
          card.left + card.width / 2 - (outer.left + outer.width / 2),
          card.top + card.height / 2 - (outer.top + outer.height / 2),
        );
      };
      const watch = new ResizeObserver(measure);
      watch.observe(box);
      watch.observe(slot);
      measure();
      onCleanup(() => watch.disconnect());
    });
    effect(() => {
      const ids = this.ids();
      untracked(() => {
        this.deck.deal(ids, this.dealt ? null : this.startAt());
        this.dealt = true;
        this.enter.set('stack');
        this.say(null);
        this.failed.set('');
      });
    });
  }

  /**
   * Three.js is fetched here, the first time Swipe opens. When neither WebGPU nor WebGL starts, or
   * starting takes too long, the CSS stack and glow stay.
   */
  private async startGraphics() {
    const box = this.stageBox()?.nativeElement;
    try {
      if (!box) return;
      const { createStage } = await import('./stage');
      const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
      const stage = await createStage(box, { reduced, lost: () => this.endGraphics() });
      if (this.gone) return stage.dispose();
      this.graphics.set(stage);
      this.renderer.set(stage.backend);
    } catch {
      // Nothing to say: the page already draws the cards itself.
    } finally {
      this.settled.set(true);
    }
  }
  /** The browser took the graphics away. The page draws the stack and the glow again. */
  private endGraphics() {
    this.graphics()?.dispose();
    this.graphics.set(null);
    this.renderer.set('css');
  }
  private tagToken(tag: string) {
    const colour = this.styles().get(tagKey(tag))?.colour ?? 'sand';
    // Ink's chip is light words on ink, so its ground is the colour that shows.
    return `--color-tag-${colour}-${colour === 'ink' ? 'bg' : 'fg'}`;
  }
  protected moved({ x, degrees }: { x: number; degrees: number }) {
    this.dragged.set(x);
    this.graphics()?.setDrag(x, degrees, this.glowing() ?? this.goToken());
  }
  /** The cards behind shift a little with the pointer. */
  protected point(event: PointerEvent) {
    const stage = this.graphics();
    if (!stage) return;
    const box = (event.currentTarget as HTMLElement).getBoundingClientRect();
    stage.setPointer(
      ((event.clientX - box.left) / box.width) * 2 - 1,
      ((event.clientY - box.top) / box.height) * 2 - 1,
    );
  }

  private item(id: string | null | undefined) {
    return id == null ? undefined : this.lookup().get(id);
  }
  protected isPicked(tag: string) {
    return hasTag(this.picked(), tag);
  }
  protected toggle(tag: string) {
    this.nudged.set(false);
    const picked = this.picked();
    const next = hasTag(picked, tag) ? picked.filter((one) => !same(one, tag)) : [...picked, tag];
    // In the bar's order, whatever order they were pressed in.
    const order = this.offered();
    const place = (one: string) => order.findIndex((other) => same(other, one));
    this.picked.set(next.sort((a, b) => place(a) - place(b)));
  }
  protected clear() {
    this.picked.set([]);
  }
  /** "New tag": a tag in use is pressed in its stored spelling; a new one joins the bar, pressed. */
  protected add(event: Event) {
    event.preventDefault();
    const tag = cleanTag(this.typed());
    const problem = tagProblem(tag);
    this.problem.set(problem ?? '');
    if (problem) return;
    const known = this.offered().find((one) => same(one, tag));
    if (!known) this.made.update((all) => [...all, tag]);
    if (!this.isPicked(tag)) this.toggle(known ?? tag);
    this.typed.set('');
  }

  private say(message: { text: string; undo: boolean } | null) {
    clearTimeout(this.clock);
    this.said.set(message);
    if (message) this.clock = setTimeout(() => this.said.set(null), 4000);
  }

  protected key(event: KeyboardEvent) {
    const asked = swipeKey(event);
    if (!asked) return;
    event.preventDefault();
    void (asked === 'undo' ? this.undo() : this.swipe(asked));
  }

  /** One decision about the top card. The deck moves only when what it has to save is saved. */
  async swipe(direction: Direction) {
    const item = this.top();
    if (!item || this.busy()) return;
    this.busy.set(true);
    this.failed.set('');
    try {
      const picked = this.picked();
      const added = direction === 'right' ? picked.filter((tag) => !hasTag(item.tags, tag)) : [];
      const gone = this.card()?.fly(direction) ?? Promise.resolve();
      if (added.length) {
        try {
          const [tags] = await Promise.all([this.save()(item.id, [...item.tags, ...added]), gone]);
          this.saved.emit({ id: item.id, tags });
          // A tag nothing carried until now is in use from here on.
          if (
            added.some(
              (tag) =>
                !hasTag(
                  this.catalogue.tags().map((one) => one.tag),
                  tag,
                ),
            )
          )
            void this.catalogue.reload();
        } catch {
          await gone;
          this.card()?.back();
          this.failed.set('Tags weren’t saved. Try again.');
          return;
        }
      } else await gone;
      this.enter.set('stack');
      this.deck.step(direction, added);
      this.moved({ x: 0, degrees: 0 });
      // A burst in the colours of the tags just added.
      if (added.length && this.graphics()?.burst(added.map((tag) => this.tagToken(tag))))
        this.bursts.update((count) => count + 1);
      // A preview not saved, or a picture still being made, leaves with its card (L2-410).
      this.images.drop(item.id);
      this.passed.emit(item.id);
      this.nudged.set(direction === 'right' && !picked.length);
      if (direction === 'left' || !picked.length) this.say(null);
      else if (added.length) this.say({ text: 'Tagged ' + list(added), undo: true });
      else this.say({ text: 'Already tagged ' + list(picked), undo: false });
      if (this.deck.done()) this.focus('.end button');
    } finally {
      this.busy.set(false);
    }
  }

  /** Goes back one swipe. What that swipe added is taken off first, and only then does the deck move. */
  async undo() {
    const step = this.deck.last();
    if (!step || this.busy()) return;
    this.busy.set(true);
    this.failed.set('');
    try {
      if (step.added.length) {
        const tags = (this.item(step.id)?.tags ?? []).filter((tag) => !hasTag(step.added, tag));
        try {
          this.saved.emit({ id: step.id, tags: await this.save()(step.id, tags) });
        } catch {
          this.failed.set('Couldn’t undo. Try again.');
          return;
        }
      }
      const ended = this.deck.done();
      this.enter.set(step.direction);
      this.deck.back();
      this.moved({ x: 0, degrees: 0 });
      this.nudged.set(false);
      this.say(step.added.length ? { text: 'Removed ' + list(step.added), undo: false } : null);
      if (ended) this.focus('.controls .go');
    } finally {
      this.busy.set(false);
    }
  }

  protected restart() {
    this.enter.set('stack');
    this.deck.restart();
    this.say(null);
    this.focus('.controls .go');
  }

  /** The control that was pressed is gone, so focus goes to the one that took its place. */
  private focus(selector: string) {
    afterNextRender(() => this.host.querySelector<HTMLElement>(selector)?.focus(), {
      injector: this.injector,
    });
  }
}

const same = (a: string, b: string) => tagKey(a) === tagKey(b);
