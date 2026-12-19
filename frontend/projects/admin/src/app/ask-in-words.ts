import {
  Component,
  computed,
  type ElementRef,
  input,
  model,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Button, Icon } from '@oggio/components';
import { QueryError } from './event-query';
import { type PlainContext, refine, type Written, writeQuery } from './plain-query';

/**
 * Ask on Events: plain words in, a checked query out, to copy or to use at once (L2-405). The words
 * are read in the browser by `writeQuery`. Nothing is sent and nothing runs until Use query.
 * A query already filled in is where Ask starts, until the editor chooses Start fresh (issue 787).
 */
@Component({
  selector: 'og-ask-in-words',
  imports: [Button, Icon],
  template: `
    <section aria-labelledby="ask-title">
      <h2 id="ask-title"><og-icon name="sparkles" />Ask in plain words</h2>
      @if (from(); as query) {
        <div class="start">
          <p class="name">Starting from your query</p>
          <code>{{ query }}</code>
          <div class="go">
            <og-button size="sm" variant="secondary" (activated)="fresh()"
              ><og-icon name="x" />Start fresh</og-button
            >
            <p class="small">Your words add to this query.</p>
          </div>
        </div>
      }
      <label
        ><span class="sr-only">What are you looking for?</span>
        <textarea
          #field
          rows="2"
          maxlength="1000"
          autocomplete="off"
          placeholder="Events happening in the GTA tomorrow"
          [value]="words()"
          (input)="words.set(field.value)"
          (keydown.enter)="enter($event)"
        ></textarea>
      </label>
      <div class="go">
        <og-button size="sm" [disabled]="!words().trim()" (activated)="write()"
          >Write query</og-button
        >
        <p class="small">Days count from today. Regions become the cities your events are in.</p>
      </div>
      @if (written(); as found) {
        <div class="suggestion">
          <p class="name">Suggested query</p>
          <code>{{ found.query }}</code>
          @for (line of found.read; track $index) {
            <p class="small">{{ line }}</p>
          }
          @if (found.unused.length) {
            <p class="small">Not used: {{ found.unused.join(', ') }}</p>
          }
          <div class="actions">
            <og-button size="sm" variant="secondary" (activated)="copy(found.query)"
              ><og-icon [name]="copied() ? 'check' : 'copy'" />Copy<span class="sr-only">
                query</span
              ></og-button
            >
            <og-button size="sm" (activated)="used.emit(found.query)"
              ><og-icon name="play" />Use query</og-button
            >
          </div>
          <p class="done" [class.failed]="!copied()" role="status">{{ said() }}</p>
        </div>
      } @else {
        <p class="small" role="status">{{ said() }}</p>
      }
    </section>
  `,
  styles: `
    section {
      display: grid;
      gap: var(--space-3);
      padding: var(--space-4);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-xl);
      background: var(--color-bg-surface);
      overflow-wrap: anywhere;
    }
    h2 {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      margin: 0;
      font: var(--font-weight-semibold) var(--font-size-sm) / 1.3 var(--font-family-sans);
    }
    textarea {
      display: block;
      width: 100%;
      color: inherit;
      font: inherit;
      background: var(--color-bg-surface);
      border: 1px solid var(--color-border-strong);
      border-radius: var(--radius-lg);
      padding: var(--space-3) var(--space-4);
      resize: vertical;
    }
    .go,
    .actions {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--space-2) var(--space-3);
    }
    .small,
    .name,
    .done {
      margin: 0;
    }
    .small {
      color: var(--color-fg-muted);
      font-size: 0.8125rem;
    }
    .name {
      font-weight: var(--font-weight-semibold);
      font-size: var(--font-size-sm);
    }
    .start,
    .suggestion {
      display: grid;
      gap: var(--space-2);
      padding: var(--space-3);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-subtle);
    }
    code {
      display: block;
      font: var(--text-code);
      white-space: pre-wrap;
      overflow-wrap: anywhere;
    }
    .done {
      min-height: 1lh;
      color: var(--color-success-fg);
      font-weight: var(--font-weight-semibold);
      font-size: 0.8125rem;
    }
    .done.failed {
      color: var(--color-fg-default);
    }
  `,
})
export class AskInWords {
  readonly context = input.required<PlainContext>();
  readonly validate = input.required<(text: string) => unknown>();
  /** The query already filled in, which the words add to. Empty for none. */
  readonly start = input('');
  /** The words typed, kept by the search so they outlast a switch to Query and back. */
  readonly words = model('');
  /** The query to run, when the editor presses Use query. */
  readonly used = output<string>();
  /** Start fresh sets the query aside. It stays in Query until Use query replaces it. */
  private readonly aside = signal(false);
  protected readonly from = computed(() => (this.aside() ? '' : this.start().trim()));
  protected readonly written = signal<Written | null>(null);
  protected readonly copied = signal(false);
  protected readonly said = signal('');
  private readonly field = viewChild.required<ElementRef<HTMLTextAreaElement>>('field');

  /** Put an example in the field, ready to change or write. */
  use(words: string) {
    this.words.set(words);
    this.field().nativeElement.focus();
  }

  /** Write the next query from the words alone. */
  protected fresh() {
    this.aside.set(true);
    this.words.set('');
    this.written.set(null);
    this.copied.set(false);
    this.said.set('Starting fresh. Your query is still in Query.');
    this.field().nativeElement.focus();
  }

  protected enter(event: Event) {
    if ((event as KeyboardEvent).shiftKey || (event as KeyboardEvent).isComposing) return;
    event.preventDefault();
    if (this.words().trim()) this.write();
  }

  protected write() {
    this.copied.set(false);
    const words = writeQuery(this.words(), this.context());
    try {
      if (!words) throw new QueryError('Nothing to write', 0);
      const start = this.from();
      const found = start ? { ...words, query: refine(start, words.query) } : words;
      // Only a query the Events validator accepts is shown (L2-405 criterion 3).
      this.validate()(found.query);
      this.written.set(found);
      this.said.set('');
    } catch (error) {
      if (!(error instanceof QueryError)) throw error;
      this.written.set(null);
      this.said.set(
        'Couldn’t write a query from those words. Try a day, a place, a price or an activity.',
      );
    }
  }

  protected async copy(query: string) {
    try {
      await navigator.clipboard.writeText(query);
      this.copied.set(true);
      this.said.set('Query copied.');
    } catch {
      this.copied.set(false);
      this.said.set('Couldn’t copy. Select the query and copy it instead.');
    }
  }
}
