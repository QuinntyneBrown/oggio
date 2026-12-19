import { Component, computed, input, linkedSignal, output } from '@angular/core';
import { Button, Checkbox, Dialog } from '@oggio/components';
import type { PickedEvent } from './carousels-api';
import { condition } from './event-query';
import { similarTitles } from './similar-titles';

/**
 * "Hide similar" on a row of Events: the event's title and others of its kind, each ticked, to leave
 * out of the list as one query condition (L2-404). It changes no event and asks the server nothing.
 */
@Component({
  selector: 'og-hide-similar',
  imports: [Button, Checkbox, Dialog],
  template: `<og-dialog
    [heading]="'Hide events like “' + (event()?.title ?? '') + '”'"
    [open]="!!event()"
    (openChange)="!$event && closed.emit()"
    [describedby]="'hide-similar-about'"
  >
    @if (event(); as shown) {
      <p id="hide-similar-about">
        @if (proposal().found) {
          These recurring events are like {{ shown.title }}. Untick any you want to keep. Nothing is
          deleted: this only filters the list.
        } @else {
          Couldn’t find events like this one, so only “{{ shown.title }}” will be hidden.
        }
      </p>
      <ul>
        @for (item of proposal().titles; track item.title; let n = $index) {
          <li>
            <og-checkbox
              [label]="item.title"
              [describedBy]="'hide-similar-count-' + n"
              [checked]="ticked().has(item.title)"
              (checkedChange)="tick(item.title, $event)"
            />
            <span class="count" [id]="'hide-similar-count-' + n">{{
              item.count + (item.count === 1 ? ' event' : ' events')
            }}</span>
          </li>
        }
      </ul>
      <p class="adds">Adds to the query</p>
      <code>{{ chosen().length ? preview() : 'Nothing, tick a title to hide it' }}</code>
    }
    <og-button actions variant="ghost" (activated)="closed.emit()">Cancel</og-button>
    <og-button actions [disabled]="!chosen().length" (activated)="apply()">{{
      action()
    }}</og-button>
  </og-dialog>`,
  styles: `
    ul {
      list-style: none;
      margin: var(--space-4) 0 0;
      padding: 0;
      border-block: var(--admin-line);
    }
    li {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--space-3);
      min-height: var(--target-comfortable);
    }
    li + li {
      border-top: var(--admin-line);
    }
    og-checkbox {
      min-width: 0;
      font-weight: 600;
    }
    .count {
      flex: none;
      color: var(--muted);
      font: var(--caption);
      font-variant-numeric: tabular-nums;
    }
    .adds {
      color: var(--muted);
      font: var(--caption);
      font-weight: 600;
      margin-block: var(--space-4) var(--space-1);
    }
    code {
      display: block;
      overflow-wrap: anywhere;
      padding: var(--space-2) var(--space-3);
      border-radius: var(--radius);
      background: var(--color-bg-subtle);
      font: var(--caption);
      font-family: var(--font-family-mono, ui-monospace, monospace);
    }
  `,
})
export class HideSimilar {
  /** The event whose kind to hide. Null keeps the dialog closed. */
  readonly event = input<PickedEvent | null>(null);
  /** The events the list shows now, so a title hidden earlier is not proposed again. */
  readonly events = input<PickedEvent[]>([]);
  readonly applied = output<string[]>();
  readonly closed = output<void>();

  protected readonly proposal = computed(() => {
    const event = this.event();
    return event ? similarTitles(event, this.events()) : { titles: [], found: false };
  });
  protected readonly ticked = linkedSignal(
    () => new Set(this.proposal().titles.map((item) => item.title)),
  );
  protected readonly chosen = computed(() =>
    this.proposal()
      .titles.map((item) => item.title)
      .filter((title) => this.ticked().has(title)),
  );
  protected readonly preview = computed(() => 'NOT ' + condition('title', 'IN', this.chosen()));
  protected readonly action = computed(() => {
    const n = this.chosen().length;
    return n ? 'Hide ' + n + (n === 1 ? ' title' : ' titles') : 'Hide titles';
  });
  protected tick(title: string, on: boolean) {
    this.ticked.update((set) => {
      const next = new Set(set);
      if (on) next.add(title);
      else next.delete(title);
      return next;
    });
  }
  protected apply() {
    if (this.chosen().length) this.applied.emit(this.chosen());
  }
}
