import {
  afterNextRender,
  Component,
  computed,
  effect,
  type ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  model,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { Button, Icon } from '@oggio/components';
import type { QueryError } from './event-query';
import { accept, parts, type QueryWords, suggest, type Suggestion } from './query-words';

let count = 0;

/**
 * A query in code type, coloured by its parts as it is typed, with suggestions for the word at the
 * caret. The colours are drawn over a plain text area, which keeps the text and the caret.
 */
@Component({
  selector: 'og-query-field',
  imports: [Button, Icon],
  templateUrl: './query-field.html',
  styleUrl: './query-field.scss',
})
export class QueryField {
  readonly label = input.required<string>();
  readonly placeholder = input('');
  readonly words = input.required<QueryWords>();
  readonly error = input<QueryError | null>(null);
  readonly value = model.required<string>();
  /** The whole query, when it should run. */
  readonly applied = output<string>();

  protected readonly id = 'query-' + ++count;
  private readonly editor = viewChild.required<ElementRef<HTMLTextAreaElement>>('editor');
  private readonly injector = inject(Injector);
  private readonly caret = signal(0);
  private readonly focused = signal(false);
  private readonly dismissed = signal(false);
  private asked = false;

  /** The text in pieces, the spaces between the parts included. */
  protected readonly pieces = computed(() => {
    const text = this.value();
    const pieces: { kind: string | null; text: string }[] = [];
    let at = 0;
    for (const part of parts(text, this.words())) {
      if (part.start > at) pieces.push({ kind: null, text: text.slice(at, part.start) });
      pieces.push(part);
      at = part.start + part.text.length;
    }
    return [...pieces, { kind: null, text: text.slice(at) }];
  });
  private readonly found = computed(() =>
    suggest(this.value(), Math.min(this.caret(), this.value().length), this.words()),
  );
  protected readonly items = computed(() => this.found().items, {
    equal: (a, b) => a.length === b.length && a.every((item, i) => item.label === b[i].label),
  });
  protected readonly open = computed(
    () => this.focused() && !this.dismissed() && this.items().length > 0,
  );
  /** The suggestion the arrows are on. None at first, so Enter runs the query. */
  protected readonly active = linkedSignal<Suggestion[], number>({
    source: () => this.items(),
    computation: () => -1,
  });

  constructor() {
    // A query that was asked to run and can't goes back to the mistake.
    effect(() => {
      const error = this.error();
      if (!error || !untracked(() => this.asked)) return;
      this.asked = false;
      const { offset } = error;
      const wrong = untracked(() => parts(this.value(), this.words())).find(
        (part) => part.start === offset,
      );
      this.select(offset, offset + (wrong?.text.length ?? 1));
    });
  }

  /** Move the caret here, after the last word. */
  focus() {
    afterNextRender(() => this.select(this.value().length), { injector: this.injector });
    this.dismissed.set(false);
  }
  private select(from: number, to = from) {
    const editor = this.editor().nativeElement;
    editor.focus();
    editor.setSelectionRange(from, to);
    this.caret.set(to);
  }
  protected enter() {
    this.focused.set(true);
    this.dismissed.set(false);
    this.follow();
  }
  protected leave() {
    this.focused.set(false);
  }
  protected follow() {
    this.caret.set(this.editor().nativeElement.selectionStart);
  }
  protected type(text: string) {
    this.value.set(text);
    this.dismissed.set(false);
    this.follow();
  }
  protected choose(item: Suggestion) {
    const { text, caret } = accept(this.value(), this.found(), item.label);
    // Written at once, so a letter typed before the next render lands after it.
    this.editor().nativeElement.value = text;
    this.value.set(text);
    this.dismissed.set(false);
    this.select(caret);
  }
  protected apply(text = this.value()) {
    this.asked = true;
    this.dismissed.set(true);
    this.applied.emit(text);
    // A query that ran leaves no mistake to go back to.
    afterNextRender(() => (this.asked = false), { injector: this.injector });
  }
  protected clear() {
    this.value.set('');
    this.apply('');
    this.editor().nativeElement.focus();
  }
  protected key(event: KeyboardEvent) {
    if (event.isComposing) return;
    const last = this.items().length - 1;
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      const item = this.open() ? this.items()[this.active()] : undefined;
      if (item) this.choose(item);
      else this.apply();
    } else if (!this.open()) return;
    else if (event.key === 'ArrowDown') {
      event.preventDefault();
      this.active.update((index) => (index >= last ? 0 : index + 1));
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      this.active.update((index) => (index <= 0 ? last : index - 1));
    } else if (event.key === 'Escape') {
      // The list closes first, and a dialog around it only after that.
      event.preventDefault();
      event.stopPropagation();
      this.dismissed.set(true);
    }
  }
}
