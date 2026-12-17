import { Component, computed, input, output } from '@angular/core';
import { Button, Dialog } from '@oggio/components';
import type { CollectionRow } from './collections-api';

/** Asks before a page comes down, or before a collection goes for good (L2-330 criteria 9 and 10). */
@Component({
  selector: 'og-collection-retire',
  imports: [Button, Dialog],
  template: `
    <og-dialog
      [heading]="(deleting() ? 'Delete ' : 'Unpublish ') + row().name + '?'"
      [confirmation]="true"
      [busy]="busy()"
      [busyStatus]="deleting() ? 'Deleting…' : 'Unpublishing…'"
      describedby="retire-lead"
      [open]="!!action()"
      (openChange)="cancelled.emit()"
    >
      <p id="retire-lead">{{ words() }}</p>
      <og-button
        actions
        data-autofocus
        variant="ghost"
        [disabled]="busy()"
        (activated)="cancelled.emit()"
        >{{ deleting() ? 'Keep it' : 'Cancel' }}</og-button
      >
      <og-button
        actions
        [variant]="deleting() ? 'danger' : 'primary'"
        [loading]="busy()"
        (activated)="confirmed.emit()"
        >{{
          deleting()
            ? busy()
              ? 'Deleting…'
              : 'Delete collection'
            : busy()
              ? 'Unpublishing…'
              : 'Unpublish'
        }}</og-button
      >
    </og-dialog>
  `,
})
export class CollectionRetire {
  readonly action = input.required<'unpublish' | 'delete' | null>();
  readonly row = input.required<CollectionRow>();
  readonly busy = input.required<boolean>();
  readonly confirmed = output<void>();
  readonly cancelled = output<void>();
  protected readonly deleting = computed(() => this.action() === 'delete');
  protected readonly words = computed(() => {
    const { status, subscribers: count } = this.row();
    const readers = count
      ? `${count.toLocaleString('en-CA')} ${count === 1 ? 'subscriber' : 'subscribers'}`
      : '';
    if (!this.deleting())
      return (
        'Its page will say this collection isn’t available, and carousels on Today stop using it.' +
        (readers &&
          ` Its ${readers} ${count === 1 ? 'stays on the list but gets' : 'stay on the list but get'} nothing until you publish it again.`)
      );
    return (
      (status === 'published'
        ? 'Its page and link stop working for good, and the link is never used again. Carousels on Today stop using it' +
          (readers &&
            `, and its ${readers} ${count === 1 ? 'is removed with their address' : 'are removed with their addresses'}`) +
          '.'
        : 'Its details, sections and history are removed.') + ' This can’t be undone.'
    );
  });
}
