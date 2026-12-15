import { Component, input, model, output } from '@angular/core';
import { Alert, Button, Dialog } from '@oggio/components';
import { Action } from './admin-api';
import { EventList } from './catalogue';
import type { eventRow } from './models';

@Component({
  selector: 'og-publish',
  imports: [Alert, Button, Dialog],
  template: ` <og-dialog
    heading="Put this event on the home page?"
    [open]="!!next()"
    (openChange)="close()"
    [busy]="task.busy()"
    [confirmation]="true"
  >
    @if (next(); as item) {
      @if (item.cover; as cover) {
        <img [src]="cover.src" [alt]="cover.alt" />
      }
      <p>
        <strong>{{ item.event.title }}</strong> becomes the first thing every visitor sees
        @if (list().home(); as current) {
          , replacing <strong>{{ current.event.title }}</strong>
        }
        .
      </p>
    }
    @if (task.error()) {
      <og-alert tone="danger">{{ task.error() }}</og-alert>
    }
    <og-button actions variant="ghost" [disabled]="task.busy()" (activated)="close()"
      >Cancel</og-button
    >
    <og-button actions [loading]="task.busy()" (activated)="confirm()">Put it live</og-button>
  </og-dialog>`,
  styles: 'img{border-radius:var(--radius);height:auto;aspect-ratio:16/9}',
})
export class Publish {
  readonly list = input.required<EventList>();
  readonly next = model<ReturnType<typeof eventRow> | null>(null);
  readonly done = output<string>();
  protected readonly task = new Action();
  protected close() {
    this.next.set(null);
    this.task.error.set('');
  }
  protected confirm() {
    const item = this.next();
    if (!item || item.live || item.reason) return;
    return this.task.run(async () => {
      const response = await this.list().api.publish(item.event.id);
      this.list().source.set(response);
      this.close();
      this.done.emit(item.event.title);
    });
  }
}
