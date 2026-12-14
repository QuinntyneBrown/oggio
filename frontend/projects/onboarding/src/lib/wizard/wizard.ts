import {
  Component,
  DestroyRef,
  afterRenderEffect,
  computed,
  effect,
  inject,
  linkedSignal,
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import { disabled, form, FormField } from '@angular/forms/signals';
import { ActivatedRoute, Router } from '@angular/router';
import { FAMILY } from '@oggio/api';
import {
  Button,
  ChipGroup,
  Divider,
  FormField as Field,
  Icon,
  RadioGroup,
  RowLink,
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
    Divider,
    Field,
    Icon,
    RadioGroup,
    RowLink,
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
  private readonly lifetime = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly activated = inject(ActivatedRoute);
  private readonly route = toSignal(this.activated.paramMap, { requireSync: true });
  private readonly query = toSignal(this.activated.queryParamMap, { requireSync: true });
  protected readonly editing = computed(() => {
    const state = this.api.state();
    return (
      state?.returnToHousehold || (state?.next === null && this.query().get('from') === 'household')
    );
  });
  protected readonly singleEdit = computed(() => this.editing() && !this.api.state()?.next);
  protected readonly steps = computed(() => this.api.state()?.steps ?? []);
  protected readonly index = computed(() =>
    this.steps().findIndex((s) => s.key === this.route().get('key')),
  );
  protected readonly step = computed(() => this.steps()[this.index()]);
  protected readonly related = computed(() => {
    if (!this.singleEdit()) return [];
    const key = this.step()?.key;
    const rows: { key: string; label: string; value: string }[] = [];
    const add = (target: string, label?: string) => {
      const step = this.steps().find((item) => item.key === target);
      if (!step?.values) return;
      const value =
        target === 'travel'
          ? (this.api.state()?.travelLimit ?? step.values[0]) + ' min'
          : step.values.join(', ');
      rows.push({ key: target, label: label ?? step.question, value });
    };
    if (key === 'cars') add('travel', 'Travel limit');
    if (key === 'partner-name') {
      add('partner-age');
      add('partner-interests');
    }
    if (key === 'child1-name') {
      for (const step of this.steps()) {
        const child = /^child(\d+)-name$/.exec(step.key);
        if (!child) continue;
        const id = 'child' + child[1];
        if (step.key !== key) add(step.key, 'Child ' + child[1] + '’s first name');
        add(id + '-age');
        add(id + '-interests');
        add(id + '-more', 'Add another child after ' + step.values?.[0] + '?');
      }
    }
    if (key === 'name' || key === 'partner-name' || key === 'child1-name') add('home');
    return rows;
  });
  protected readonly options = computed(() =>
    (this.step()?.options ?? []).map((value) => ({ label: value, value })),
  );
  protected readonly minutes = computed(() => Number(this.data().text));
  protected readonly pending = linkedSignal({
    source: this.route,
    computation: (): 'location' | 'save' | undefined => undefined,
  });
  protected readonly busy = computed(() => !!this.pending());
  protected readonly error = linkedSignal({ source: this.route, computation: () => '' });
  private readonly draftKey = computed(
    () => (this.editing() ? 'draft.edit.' : 'draft.') + this.route().get('key'),
  );
  protected readonly data = linkedSignal(() => {
    const step = this.step();
    const draft = sessionStorage.getItem(this.draftKey());
    const values: string[] = draft ? JSON.parse(draft) : (step?.values ?? []);
    const fallback = step?.kind === 'travel' ? '25' : '';
    return {
      text: step?.kind === 'location' && values.length === 3 ? '' : (values[0] ?? fallback),
      values,
    };
  });
  protected readonly savedLocation = computed(() => {
    const step = this.step();
    return step?.kind === 'location' && step.values?.length === 3 ? step.values : null;
  });
  protected readonly incomplete = computed(() => {
    const step = this.step();
    if (step?.key === 'faith') return !step.options?.includes(this.data().text);
    return step?.kind === 'location' && !this.savedLocation() && !this.data().text.trim();
  });
  protected readonly walking = computed(
    () => this.steps().find((step) => step.key === 'cars')?.values?.[0] === 'None',
  );
  // Invert StraightLine.Minutes before rounding the distance for display.
  protected readonly driveKm = computed(() =>
    Math.round(((Number(this.data().text) - 4) * 35) / (60 * 1.25)),
  );
  protected readonly fields = form(this.data, (path) => disabled(path.text, this.busy));
  constructor() {
    // Keep reloadable drafts separate from setup and discard them on leaving the question.
    effect((onCleanup) => {
      if (!this.editing()) return;
      const key = this.draftKey();
      onCleanup(() => sessionStorage.removeItem(key));
    });
    afterRenderEffect(() => {
      this.route();
      document.querySelector<HTMLElement>('h1')?.focus();
    });
  }
  protected remember(text: string) {
    sessionStorage.setItem(this.draftKey(), JSON.stringify([text]));
  }
  protected select(values: string[]) {
    this.data.set({ text: values[0] ?? '', values });
    sessionStorage.setItem(this.draftKey(), JSON.stringify(values));
  }
  protected travel(minutes: number) {
    this.select([String(minutes)]);
  }
  protected back() {
    if (this.singleEdit()) {
      void this.router.navigate(['/household'], { replaceUrl: true });
      return;
    }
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
    this.error.set('');
    this.pending.set('location');
    navigator.geolocation.getCurrentPosition(
      (position) => {
        if (this.lifetime.destroyed || requestRoute !== this.route()) return;
        this.pending.set(undefined);
        void this.save([
          position.coords.latitude.toFixed(2),
          position.coords.longitude.toFixed(2),
          Intl.DateTimeFormat().resolvedOptions().timeZone,
        ]);
      },
      () => {
        if (this.lifetime.destroyed || requestRoute !== this.route()) return;
        this.pending.set(undefined);
        this.error.set(
          'Your browser didn’t share a location. Type your city above instead — it works just as well.',
        );
      },
      { timeout: 10000 },
    );
  }
  protected async save(override?: string[]) {
    if (this.busy()) return;
    this.pending.set('save');
    this.error.set('');
    const step = this.step();
    const editing = this.editing();
    const route = this.route();
    try {
      const { text, values } = this.data();
      const location = !text.trim() && this.savedLocation();
      const answer = location || (step.kind === 'interests' ? values : [text]);
      const state = await this.api.save(step.key, override ?? answer, editing);
      sessionStorage.removeItem('draft.' + step.key);
      if (this.lifetime.destroyed || route !== this.route()) return;
      const destination = editing ? '/household' : '/today';
      await this.router.navigate(state.next ? ['/setup', state.next] : [destination], {
        replaceUrl: editing,
        queryParams: editing && state.next ? { from: 'household' } : {},
      });
    } catch (e) {
      this.error.set(
        e instanceof HttpErrorResponse && e.error?.detail
          ? e.error.detail
          : 'Couldn’t save. Please try again.',
      );
    } finally {
      if (route === this.route()) this.pending.set(undefined);
    }
  }
}
