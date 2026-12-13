import { Component } from '@angular/core';
import { afterRenderEffect, computed, inject, linkedSignal, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import { form, FormField } from '@angular/forms/signals';
import { ActivatedRoute, Router } from '@angular/router';
import { FAMILY } from '@oggio/api';
import { Button, Chip, Landscape, StepLayout } from '@oggio/components';
@Component({
  selector: 'og-wizard',
  imports: [FormField, Button, Chip, Landscape, StepLayout],
  styleUrl: './wizard.scss',
  templateUrl: './wizard.html',
})
export class Wizard {
  private readonly api = inject(FAMILY);
  private readonly router = inject(Router);
  private readonly route = toSignal(inject(ActivatedRoute).paramMap, { requireSync: true });
  protected readonly steps = computed(() => this.api.state()?.steps ?? []);
  protected readonly index = computed(() =>
    this.steps().findIndex((s) => s.key === this.route().get('key')),
  );
  protected readonly step = computed(() => this.steps()[this.index()]);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly data = linkedSignal(() => {
    const step = this.step();
    const draft = sessionStorage.getItem('draft.' + step?.key);
    const values: string[] = draft ? JSON.parse(draft) : (step?.values ?? []);
    return { text: values[0] ?? '', values };
  });
  protected readonly fields = form(this.data);
  constructor() {
    afterRenderEffect(() => {
      this.route();
      document.querySelector<HTMLElement>('h1')?.focus();
    });
  }
  protected remember(text: string) {
    sessionStorage.setItem('draft.' + this.step().key, JSON.stringify([text]));
  }
  protected select(value: string) {
    this.data.set({ text: value, values: [value] });
    this.remember(value);
  }
  protected back() {
    const previous = this.steps()[this.index() - 1];
    this.error.set('');
    if (previous) void this.router.navigate(['/setup', previous.key]);
  }
  protected async save(event: Event) {
    event.preventDefault();
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    const step = this.step();
    try {
      const state = await this.api.save(step.key, [this.data().text]);
      sessionStorage.removeItem('draft.' + step.key);
      await this.router.navigate(state.next ? ['/setup', state.next] : ['/today']);
    } catch (e) {
      this.error.set(
        e instanceof HttpErrorResponse && e.error?.detail
          ? e.error.detail
          : 'Couldn’t save. Please try again.',
      );
    } finally {
      this.busy.set(false);
    }
  }
}
