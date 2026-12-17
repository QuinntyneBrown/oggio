import { Component, computed, inject, model, output, signal } from '@angular/core';
import { Alert, Button, Dialog, FormField, TextField } from '@oggio/components';
import { HttpErrorResponse } from '@angular/common/http';
import { Action } from './admin-api';
import { nameProblem, slugFrom } from './collection-words';
import { CollectionsApi, type CollectionRow } from './collections-api';

/** Asks for a name, shows the address it makes and creates the draft (L2-325 criteria 7 and 8). */
@Component({
  selector: 'og-new-collection',
  imports: [Alert, Button, Dialog, FormField, TextField],
  template: `
    <og-dialog
      heading="New collection"
      [(open)]="open"
      [busy]="task.busy()"
      busyStatus="Creating the collection…"
    >
      @if (open()) {
        <og-form-field label="Name" [help]="help()" [error]="problem()">
          <og-text-field
            [value]="name()"
            (valueChange)="type($event)"
            [maxLength]="60"
            autocomplete="off"
            data-autofocus
            (keydown.enter)="create()"
          />
        </og-form-field>
        @if (task.error()) {
          <og-alert tone="danger">{{ task.error() }}</og-alert>
        }
      }
      <og-button actions variant="ghost" [disabled]="task.busy()" (activated)="open.set(false)"
        >Cancel</og-button
      >
      <og-button actions [loading]="task.busy()" (activated)="create()">{{
        task.busy() ? 'Creating…' : 'Create and edit'
      }}</og-button>
    </og-dialog>
  `,
})
export class NewCollection {
  private readonly api = inject(CollectionsApi);
  readonly open = model(false);
  readonly created = output<CollectionRow>();
  protected readonly task = new Action();
  protected readonly name = signal('');
  protected readonly problem = signal('');
  protected readonly help = computed(
    () =>
      `Its page will be at oggio.ca/c/${slugFrom(this.name()) || '…'}. It stays a draft until you publish.`,
  );

  start() {
    this.name.set('');
    this.problem.set('');
    this.task.error.set('');
    this.open.set(true);
  }
  protected type(name: string) {
    this.name.set(name);
    this.problem.set('');
  }
  protected create() {
    if (this.task.busy()) return;
    this.problem.set(nameProblem(this.name()));
    if (this.problem()) return;
    return this.task.run(async () => {
      try {
        this.created.emit(await this.api.create(this.name().trim()));
      } catch (error) {
        // A name that cannot be used is the field's own error. Anything else is the dialog's.
        if (!(error instanceof HttpErrorResponse) || ![400, 409].includes(error.status))
          throw error;
        this.problem.set(error.error?.detail ?? 'Choose another name.');
      }
    });
  }
}
