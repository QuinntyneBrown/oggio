import { computed, signal } from '@angular/core';

export type Direction = 'left' | 'right';

/** One swipe: which item, which way, and the tags it added. */
export interface Step {
  id: string;
  direction: Direction;
  added: readonly string[];
}

/**
 * The items being swiped, in the order they were dealt (L2-407). A swipe never reorders it or takes a card out:
 * only `deal` changes what it holds.
 */
export class Deck {
  readonly order = signal<readonly string[]>([]);
  /** The position of the top card. Equal to the length after the last card. */
  readonly at = signal(0);
  readonly history = signal<readonly Step[]>([]);
  readonly top = computed(() => this.order()[this.at()] ?? null);
  /** The two cards behind the top one. */
  readonly behind = computed(() => this.order().slice(this.at() + 1, this.at() + 3));
  readonly done = computed(() => this.order().length > 0 && this.at() >= this.order().length);
  readonly tagged = computed(() => this.history().filter((step) => step.added.length).length);
  readonly skipped = computed(
    () => this.history().filter((step) => step.direction === 'left').length,
  );
  /** "12" of "12 of 84": the last card's number once the round is over. */
  readonly number = computed(() => Math.min(this.at() + 1, this.order().length));
  readonly last = computed(() => this.history().at(-1));

  /** A new deck, from its first card or from the one named. */
  deal(ids: readonly string[], startAt?: string | null) {
    this.order.set([...ids]);
    this.history.set([]);
    this.at.set(Math.max(0, startAt ? ids.indexOf(startAt) : 0));
  }
  step(direction: Direction, added: readonly string[] = []) {
    const id = this.top();
    if (id === null) return;
    this.history.update((all) => [...all, { id, direction, added }]);
    this.at.update((at) => at + 1);
  }
  /** Goes back one swipe and answers with it. */
  back() {
    const step = this.last();
    if (!step) return undefined;
    this.history.update((all) => all.slice(0, -1));
    this.at.update((at) => at - 1);
    return step;
  }
  restart() {
    this.history.set([]);
    this.at.set(0);
  }
}
