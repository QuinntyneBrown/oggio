import { Component } from '@angular/core';
import { afterRenderEffect, computed, inject, linkedSignal, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import { form, FormField } from '@angular/forms/signals';
import { ActivatedRoute, Router } from '@angular/router';
import { FAMILY } from '@oggio/api';
import {
  Button,
  ChipGroup,
  RadioGroup,
  Landscape,
  StepLayout,
  TextField,
  Slider,
  InlineMessage,
  FormLayout,
} from '@oggio/components';
@Component({
  selector: 'og-wizard',
  imports: [
    FormField,
    Button,
    ChipGroup,
    RadioGroup,
    Landscape,
    StepLayout,
    TextField,
    Slider,
    InlineMessage,
    FormLayout,
  ],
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
  protected readonly options = computed(() =>
    (this.step()?.options ?? []).map((value) => ({ label: value, value })),
  );
  protected readonly minutes = computed(() => Number(this.data().text));
  protected readonly busy = linkedSignal({ source: this.route, computation: () => false });
  protected readonly error = signal('');
  protected readonly data = linkedSignal(() => {
    const step = this.step();
    const draft = sessionStorage.getItem('draft.' + step?.key);
    const values: string[] = draft ? JSON.parse(draft) : (step?.values ?? []);
    const fallback = step?.kind === 'travel' ? '25' : '';
    return {
      text: step?.kind === 'location' && values.length === 3 ? '' : (values[0] ?? fallback),
      values,
    };
  });
  protected readonly walking = computed(
    () => this.steps().find((step) => step.key === 'cars')?.values?.[0] === 'None',
  );
  // Invert StraightLine.Minutes before rounding the distance for display.
  protected readonly driveKm = computed(() =>
    Math.round(((Number(this.data().text) - 4) * 35) / (60 * 1.25)),
  );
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
  protected select(values: string[]) {
    this.data.set({ text: values[0] ?? '', values });
    sessionStorage.setItem('draft.' + this.step().key, JSON.stringify(values));
  }
  protected travel(minutes: number) {
    this.select([String(minutes)]);
  }
  protected back() {
    const previous = this.steps()[this.index() - 1];
    this.error.set('');
    if (previous) void this.router.navigate(['/setup', previous.key]);
  }
  protected locate() {
    if (!navigator.geolocation) {
      this.error.set('Enter a city or postal code instead.');
      return;
    }
    const requestRoute = this.route();
    this.busy.set(true);
    navigator.geolocation.getCurrentPosition(
      (position) => {
        if (requestRoute !== this.route()) return;
        this.busy.set(false);
        void this.save(undefined, [
          position.coords.latitude.toFixed(2),
          position.coords.longitude.toFixed(2),
          Intl.DateTimeFormat().resolvedOptions().timeZone,
        ]);
      },
      () => {
        if (requestRoute !== this.route()) return;
        this.busy.set(false);
        this.error.set('Location unavailable. Try your city or postal code.');
      },
      { timeout: 10000 },
    );
  }
  protected async save(event?: Event, override?: string[]) {
    event?.preventDefault();
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    const step = this.step();
    try {
      const { text, values } = this.data();
      const answer =
        step.kind === 'interests' || (step.kind === 'location' && !text && values.length === 3)
          ? values
          : [text];
      const state = await this.api.save(step.key, override ?? answer);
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
