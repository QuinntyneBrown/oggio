import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  model,
  resource,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { Checkbox, Icon } from '@oggio/components';
import { described } from './collection-words';
import { CollectionsApi, type CollectionRow } from './collections-api';
import { LoadState } from './load-state';
import { scoreTime } from './score-time';

const most = 5;

/** The collections a carousel fills itself from, chosen ones first and in order (L2-331 criteria 2 and 3). */
@Component({
  selector: 'og-collection-source',
  imports: [Checkbox, Icon, LoadState, RouterLink],
  styleUrl: './collection-source.scss',
  template: `
    <section aria-labelledby="source-title">
      <h2 id="source-title">Source</h2>
      <p class="small muted">
        Choose 1 to 5 published or scheduled collections. Chosen ones come first, in order.
      </p>
      @if (error()) {
        <p class="error">{{ error() }}</p>
      }
      <og-load-state
        label="collections"
        [loading]="source.isLoading()"
        [error]="source.error()"
        (retry)="source.reload()"
      >
        @if (rows().length) {
          <ul>
            @for (row of rows(); track row.id) {
              <li [class.off]="row.off" [attr.data-id]="row.id">
                <og-checkbox
                  [label]="'Use ' + row.name"
                  [hideLabel]="true"
                  [describedBy]="'source-' + row.id"
                  [checked]="row.place > 0"
                  [disabled]="row.off || (full() && !row.place)"
                  (checkedChange)="use(row, $event)"
                />
                <span class="art">
                  @if (row.hero; as hero) {
                    <img [src]="hero.src" alt="" loading="lazy" [attr.data-focus]="hero.focus" />
                  } @else {
                    <og-icon name="image-off" />
                  }
                </span>
                <span class="about">
                  <a [routerLink]="['/collections', row.id]">{{ row.name }}</a>
                  <small [id]="'source-' + row.id">{{ row.line }}</small>
                </span>
                @if (row.place && picked().length > 1) {
                  <span class="tools">
                    <button
                      type="button"
                      data-move="up"
                      [attr.aria-label]="'Move up: ' + row.name"
                      [disabled]="row.place === 1"
                      (click)="move(row, -1)"
                    >
                      <og-icon name="arrow-up" />
                    </button>
                    <button
                      type="button"
                      data-move="down"
                      [attr.aria-label]="'Move down: ' + row.name"
                      [disabled]="row.place === picked().length"
                      (click)="move(row, 1)"
                    >
                      <og-icon name="arrow-down" />
                    </button>
                  </span>
                }
              </li>
            }
          </ul>
        } @else {
          <p>No collections yet. <a routerLink="/collections">Go to Collections</a></p>
        }
      </og-load-state>
      <p class="sr-only" role="status">{{ said() }}</p>
    </section>
  `,
})
export class CollectionSource {
  private readonly api = inject(CollectionsApi);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  /** Their IDs, in order. */
  readonly chosen = model.required<string[]>();
  readonly error = input('');
  protected readonly source = resource({ loader: () => this.api.list() });
  protected readonly said = signal('');
  protected readonly full = computed(() => this.chosen().length >= most);
  private readonly all = computed(() => (this.source.hasValue() ? this.source.value().rows : []));
  protected readonly picked = computed(() =>
    this.chosen().flatMap((id) => this.all().find((row) => row.id === id) ?? []),
  );
  protected readonly rows = computed(() => {
    const picked = this.picked();
    return [...picked, ...this.all().filter((row) => !picked.includes(row))].map((row) => {
      const place = picked.indexOf(row) + 1;
      // One that was chosen and then unpublished can still be taken out.
      return { ...row, place, off: row.status === 'draft' && !place, line: line(row) };
    });
  });

  focus() {
    this.host.querySelector<HTMLElement>('input:not(:disabled)')?.focus();
  }
  protected use({ id, name }: CollectionRow, on: boolean) {
    const rest = this.chosen().filter((other) => other !== id);
    this.chosen.set(on ? [...rest, id] : rest);
    this.said.set(on ? `${name} is ${rest.length + 1} of ${rest.length + 1}` : `${name} removed`);
    // Its row moves, which would drop the focus.
    this.focusOn(id, 'input');
  }
  protected move({ id, name }: CollectionRow, by: -1 | 1) {
    const next = this.picked().map((row) => row.id);
    const to = next.indexOf(id) + by;
    next.splice(to - by, 1);
    next.splice(to, 0, id);
    this.chosen.set(next);
    this.said.set(`${name} is now ${to + 1} of ${next.length}`);
    // The button is off at either end, so the one beside it takes focus there.
    const up = to === next.length - 1 || (by < 0 && to > 0);
    this.focusOn(id, `[data-move=${up ? 'up' : 'down'}]`);
  }
  private focusOn(id: string, what: string) {
    afterNextRender(
      () => this.host.querySelector<HTMLElement>(`[data-id="${CSS.escape(id)}"] ${what}`)?.focus(),
      { injector: this.injector },
    );
  }
}

function line(row: CollectionRow) {
  const { size } = described(row);
  if (row.status === 'draft') return size + ' · draft — publish it to use here';
  if (row.status === 'scheduled') return size + ' · live from ' + scoreTime(row.goesLiveAt!);
  return size + (row.mode === 'rule' ? ' · updates itself' : ' · hand-picked');
}
