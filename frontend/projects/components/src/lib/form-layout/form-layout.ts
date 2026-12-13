import { Component, input, output, afterRenderEffect, viewChild, ElementRef } from '@angular/core';
import { Button } from '../button/button';

@Component({
  styleUrl: './form-layout.scss',
  selector: 'og-form-layout',
  host: { class: 'og-ui' },
  imports: [Button],
  templateUrl: './form-layout.html',
})
export class FormLayout {
  readonly submitting = input(false);
  readonly disabled = input(false);
  readonly errors = input<readonly { id: string; message: string }[]>([]);
  readonly submitLabel = input('Save');
  readonly submitted = output<void>();
  private readonly summary = viewChild<ElementRef<HTMLElement>>('summary');

  constructor() {
    afterRenderEffect(() => {
      if (this.errors().length) this.summary()?.nativeElement.focus();
    });
  }

  protected submit(event: Event) {
    event.preventDefault();
    if (!this.submitting() && !this.disabled()) this.submitted.emit();
  }
}
