import {
  Component,
  computed,
  effect,
  inject,
  input,
  model,
  signal,
  viewChild,
} from '@angular/core';
import { queryMistake } from './carousel-editor-fields';
import type { QueryError } from './event-query';
import { EventSearch } from './event-search';
import { QueryField } from './query-field';
import type { QueryWords } from './query-words';
import { TagCatalogue } from './tag-catalogue';

/** How long typing must pause before a mistake shows, as in a collection's rule. */
const pause = 400;

/** The query a carousel fills itself from, in the event picker's language (L2-413 criteria 2 to 4). */
@Component({
  selector: 'og-query-source',
  imports: [QueryField],
  styles: `
    :host {
      display: grid;
      gap: var(--space-2);
      min-width: 0;
    }
    h2 {
      margin: 0;
    }
    p {
      margin: 0;
    }
  `,
  template: `
    <h2 id="query-title">Query</h2>
    <p id="query-hint" class="small muted">
      Same language as the event picker. For example: city IN ("Toronto", "Mississauga") AND
      startTime &gt;= 17:00 AND tag IN ("Date Night")
    </p>
    <og-query-field
      label="Query"
      placeholder='city IN ("Toronto") AND startTime >= 17:00'
      [words]="words()"
      [error]="shown()"
      [value]="query()"
      (valueChange)="query.set($event)"
      (applied)="check()"
    />
  `,
})
export class QuerySource {
  private readonly catalogue = inject(TagCatalogue);
  private readonly field = viewChild.required(QueryField);
  readonly query = model.required<string>();
  /** The problem a save found, such as "Enter a query.". */
  readonly error = input('');
  /** The mistake once typing pauses. */
  private readonly mistake = signal<QueryError | null>(null);
  protected readonly shown = computed<QueryError | null>(() => {
    const mistake = this.mistake();
    if (mistake) return mistake;
    const error = this.error();
    // A save's own words, such as for an empty query, show the same way, without a column.
    return error ? ({ name: 'Error', message: error, offset: 0 } as QueryError) : null;
  });
  private readonly search = new EventSearch('events');
  /** The collection's word list: no household fields and no occasion (L2-328 criterion 3). */
  protected readonly words = computed<QueryWords>(() => {
    const words = this.search.words([]);
    const tags = this.catalogue.tags().map((one) => JSON.stringify(one.tag));
    return {
      ...words,
      fields: new Map([...words.fields].filter(([key]) => key !== 'occasion')),
      values: (key) => (key === 'tag' ? [...tags, 'null'] : words.values(key)),
    };
  });

  constructor() {
    void this.catalogue.ensure();
    effect((cleanup) => {
      const query = this.query();
      // A mistake that is fixed goes at once. A new one waits for the pause.
      if (!queryMistake(query)) return this.mistake.set(null);
      const timer = setTimeout(() => this.mistake.set(queryMistake(query)), pause);
      cleanup(() => clearTimeout(timer));
    });
  }

  focus() {
    this.field().focus();
  }
  protected check() {
    this.mistake.set(queryMistake(this.query()));
  }
}
