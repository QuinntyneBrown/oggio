import { Component, computed, input, output, signal } from '@angular/core';
import { Icon } from '../icon/icon';
import { TagTint } from './tag-tint';
import { TAG_LONGEST, type TagCount, cleanTag, hasTag, tagKey, tagProblem } from './tags';

let next = 0;

interface Option {
  tag: string;
  total: number | null;
}

/**
 * Add and remove the tags of one event, restaurant or film (L2-393). It suggests tags already in use, so one idea
 * is not spelled several ways. It keeps no copy of the tags: the owner sets `tags` from what `changed` says.
 */
@Component({
  selector: 'og-tag-input',
  host: { class: 'og-ui' },
  imports: [Icon, TagTint],
  styleUrl: './tag.scss',
  templateUrl: './tag-input.html',
})
export class TagInput {
  readonly tags = input.required<readonly string[]>();
  /** Every tag in use, most used first. */
  readonly suggestions = input<readonly TagCount[]>([]);
  readonly label = input('Tags');
  readonly placeholder = input('Add a tag');
  readonly hint = input('Only admins see tags. Use them to find and group things.');
  /** Why the last change was not kept. It replaces the hint. */
  readonly error = input<string | null>(null);
  /** Said politely once a change is kept, such as "Tags saved". */
  readonly status = input('');
  readonly readOnly = input(false);
  readonly disabled = input(false);
  /** The whole list after a tag was added or removed. */
  readonly changed = output<string[]>();

  protected readonly id = 'og-tags-' + next++;
  protected readonly longest = TAG_LONGEST;
  protected readonly text = signal('');
  protected readonly open = signal(false);
  protected readonly active = signal(-1);
  protected readonly typed = computed(() => cleanTag(this.text()));
  protected readonly problem = computed(() => (this.typed() ? tagProblem(this.typed()) : null));
  protected readonly options = computed<Option[]>(() => {
    const words = tagKey(this.typed());
    const free = this.suggestions().filter(
      (one) => !hasTag(this.tags(), one.tag) && tagKey(one.tag).includes(words),
    );
    // Those that start with the text come first. Each group keeps most used first.
    const found: Option[] = [
      ...free.filter((one) => tagKey(one.tag).startsWith(words)),
      ...free.filter((one) => !tagKey(one.tag).startsWith(words)),
    ].slice(0, 6);
    const known = this.suggestions().some((one) => tagKey(one.tag) === words);
    if (words && !this.problem() && !known && !hasTag(this.tags(), this.typed()))
      found.push({ tag: this.typed(), total: null });
    return found;
  });
  protected readonly message = computed(() => this.problem() ?? this.error());

  protected type(value: string) {
    this.text.set(value);
    this.open.set(true);
    this.active.set(-1);
  }
  protected key(event: KeyboardEvent) {
    const options = this.options();
    switch (event.key) {
      case 'ArrowDown':
      case 'ArrowUp': {
        event.preventDefault();
        if (!this.open()) return this.open.set(true);
        if (!options.length) return;
        const step = event.key === 'ArrowDown' ? 1 : -1;
        const from = this.active() < 0 && step < 0 ? 0 : this.active();
        this.active.set((from + step + options.length) % options.length);
        return;
      }
      case 'Enter':
      case ',':
        event.preventDefault();
        if (event.key === 'Enter' && this.open() && options[this.active()])
          return this.add(options[this.active()].tag);
        return this.add(this.text());
      case 'Backspace':
        if (!this.text() && this.tags().length) this.changed.emit(this.tags().slice(0, -1));
        return;
      case 'Escape':
        if (this.open()) event.stopPropagation();
        this.open.set(false);
        this.active.set(-1);
        return;
    }
  }
  /** A tag someone already uses is added in its stored spelling. */
  protected add(raw: string) {
    const tag = cleanTag(raw);
    if (!tag || tagProblem(tag)) return;
    const stored = this.suggestions().find((one) => tagKey(one.tag) === tagKey(tag))?.tag ?? tag;
    this.text.set('');
    this.active.set(-1);
    // The list closes so it does not cover what is under the field. Typing or an arrow key opens it again.
    this.open.set(false);
    if (!hasTag(this.tags(), stored)) this.changed.emit([...this.tags(), stored]);
  }
  protected remove(tag: string) {
    this.changed.emit(this.tags().filter((one) => one !== tag));
  }
  protected leave() {
    this.open.set(false);
    this.active.set(-1);
  }
}
