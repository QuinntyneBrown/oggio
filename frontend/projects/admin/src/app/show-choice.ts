import { Component, ElementRef, inject, input, model } from '@angular/core';
import { Checkbox, Icon } from '@oggio/components';
import type { Shown } from './carousels-api';

const choices: { value: Shown; label: string }[] = [
  { value: 'events', label: 'Events' },
  { value: 'films', label: 'Films' },
  { value: 'restaurants', label: 'Restaurants' },
];

/** Whether a carousel from tags or from a query shows events, films and restaurants (L2-412 criterion 4). */
@Component({
  selector: 'og-show-choice',
  imports: [Checkbox, Icon],
  styles: `
    :host {
      display: block;
      min-width: 0;
    }
    fieldset {
      display: grid;
      gap: var(--space-2);
      min-width: 0;
      margin: 0;
      padding: 0;
      border: 0;
    }
    legend {
      margin-bottom: var(--space-2);
      padding: 0;
      font: var(--text-label);
    }
    .boxes {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-2) var(--space-6);
    }
    .error {
      display: flex;
      gap: var(--space-1);
      align-items: center;
      margin: 0;
      color: var(--color-danger-fg);
      font: var(--text-caption);
    }
  `,
  template: `
    <fieldset [attr.aria-describedby]="error() ? 'show-error' : null">
      <legend>Show</legend>
      <div class="boxes">
        @for (choice of choices; track choice.value) {
          <og-checkbox
            [label]="choice.label"
            [invalid]="!!error()"
            [checked]="shows().includes(choice.value)"
            (checkedChange)="toggle(choice.value, $event)"
          />
        }
      </div>
      @if (error()) {
        <p id="show-error" class="error" role="alert">
          <og-icon name="alert-circle" />{{ error() }}
        </p>
      }
    </fieldset>
  `,
})
export class ShowChoice {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly choices = choices;
  readonly shows = model.required<Shown[]>();
  readonly error = input('');

  focus() {
    this.host.querySelector<HTMLElement>('input')?.focus();
  }
  protected toggle(value: Shown, on: boolean) {
    const rest = this.shows().filter((one) => one !== value);
    // Kept in the order families see them.
    const next = on ? [...rest, value] : rest;
    this.shows.set(choices.map((one) => one.value).filter((one) => next.includes(one)));
  }
}
