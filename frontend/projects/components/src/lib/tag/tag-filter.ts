import { Component, computed, input, output, signal } from '@angular/core';
import { Icon } from '../icon/icon';
import { TagTint } from './tag-tint';
import { type TagCount, hasTag, tagKey } from './tags';

/** Which tags a list must have and which it leaves out. */
export interface TagChoice {
  must: string[];
  not: string[];
  match: 'all' | 'any';
}

/** Whether an item with these tags passes: no leave-out tag, and all or any of the must-haves (L2-394). */
export function tagsPass(tags: readonly string[], { must, not, match }: TagChoice) {
  if (not.some((tag) => hasTag(tags, tag))) return false;
  if (!must.length) return true;
  return match === 'any'
    ? must.some((tag) => hasTag(tags, tag))
    : must.every((tag) => hasTag(tags, tag));
}

/** The tags a list's rows carry, most used first and then A to Z. */
export function tagsInUse(rows: Iterable<readonly string[]>): TagCount[] {
  const found = new Map<string, TagCount>();
  for (const tags of rows)
    for (const tag of tags) {
      const one = found.get(tagKey(tag));
      if (one) one.total++;
      else found.set(tagKey(tag), { tag, total: 1 });
    }
  return [...found.values()].sort((a, b) => b.total - a.total || a.tag.localeCompare(b.tag));
}

let next = 0;

/**
 * Narrow a list by tags (L2-394): must-have tags, all of them or any of them, and tags to leave out. It keeps no
 * copy of the choice: the owner sets `choice` from what `changed` says.
 */
@Component({
  selector: 'og-tag-filter',
  host: { class: 'og-ui' },
  imports: [Icon, TagTint],
  styleUrl: './tag.scss',
  templateUrl: './tag-filter.html',
})
export class TagFilter {
  /** The tags in use on this list, each with how many rows carry it. */
  readonly available = input.required<readonly TagCount[]>();
  readonly choice = input.required<TagChoice>();
  readonly heading = input('Tags');
  /** Say "· AND" and "· OR" after the two ways to match, as the Tags page does. */
  readonly words = input(false);
  /** Words before the tags to pick from, such as "Popular:". */
  readonly caption = input('');
  /** How many tags show before "Show all". */
  readonly most = input(6);
  readonly changed = output<TagChoice>();

  protected readonly id = 'og-tag-filter-' + next++;
  protected readonly find = signal('');
  protected readonly all = signal(false);
  protected readonly chosen = computed(
    () => this.choice().must.length + this.choice().not.length > 0,
  );
  protected readonly join = computed(() => (this.choice().match === 'any' ? 'or' : 'and'));
  private readonly free = computed(() => {
    const { must, not } = this.choice();
    const words = tagKey(this.find().trim());
    return this.available().filter(
      (one) => !hasTag(must, one.tag) && !hasTag(not, one.tag) && tagKey(one.tag).includes(words),
    );
  });
  protected readonly count = computed(() => this.free().length);
  protected readonly listed = computed(() =>
    this.all() || this.find().trim() ? this.free() : this.free().slice(0, this.most()),
  );
  protected readonly hidden = computed(() => this.count() - this.listed().length);

  /** Enter in "Find a tag" takes the first tag it found. */
  protected take() {
    const first = this.listed()[0];
    if (!first) return;
    this.find.set('');
    this.need(first.tag);
  }
  protected need(tag: string) {
    const { must, not, match } = this.choice();
    this.changed.emit({ must: [...must, tag], not, match });
  }
  protected leaveOut(tag: string) {
    const { must, not, match } = this.choice();
    this.changed.emit({ must, not: [...not, tag], match });
  }
  protected drop(tag: string) {
    const { must, not, match } = this.choice();
    const keep = (tags: string[]) => tags.filter((one) => one !== tag);
    this.changed.emit({ must: keep(must), not: keep(not), match });
  }
  protected set(match: 'all' | 'any', focus?: HTMLElement | null) {
    if (match !== this.choice().match) this.changed.emit({ ...this.choice(), match });
    focus?.focus();
  }
  protected clear() {
    this.changed.emit({ must: [], not: [], match: 'all' });
  }
}
