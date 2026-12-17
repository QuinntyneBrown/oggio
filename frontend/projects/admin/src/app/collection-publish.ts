import { Component, input, model, output } from '@angular/core';
import { Button, Dialog } from '@oggio/components';

/** Asks before families see a collection, or its changes (L2-330 criterion 3). */
@Component({
  selector: 'og-collection-publish',
  imports: [Button, Dialog],
  styles: `
    p {
      color: var(--muted);
    }
    strong {
      color: var(--ink);
      font:
        400 0.875rem/1.5 ui-monospace,
        SFMono-Regular,
        Menlo,
        monospace;
      overflow-wrap: anywhere;
    }
  `,
  template: `
    <og-dialog
      [heading]="published() ? 'Publish your changes?' : 'Publish ' + name() + '?'"
      [confirmation]="true"
      [busy]="busy()"
      busyStatus="Publishing…"
      describedby="publish-lead"
      [(open)]="open"
    >
      <p id="publish-lead">
        The page goes live at <strong>oggio.ca/c/{{ slug() }}</strong> with {{ events() }}
        {{ events() === 1 ? 'event' : 'events' }}.
        @if (subscribers(); as count) {
          {{ count.toLocaleString('en-CA') }}
          {{ count === 1 ? 'subscriber gets' : 'subscribers get' }} the next update as normal.
        }
      </p>
      <og-button actions variant="ghost" [disabled]="busy()" (activated)="open.set(false)"
        >Cancel</og-button
      >
      <og-button actions [loading]="busy()" (activated)="confirmed.emit()">{{
        busy() ? 'Publishing…' : 'Publish now'
      }}</og-button>
    </og-dialog>
  `,
})
export class CollectionPublish {
  readonly open = model.required<boolean>();
  readonly name = input.required<string>();
  readonly slug = input.required<string>();
  readonly events = input.required<number>();
  /** Null while its emails are off. */
  readonly subscribers = input.required<number | null>();
  readonly published = input.required<boolean>();
  readonly busy = input.required<boolean>();
  readonly confirmed = output<void>();
}
