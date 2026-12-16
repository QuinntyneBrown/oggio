import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  Injector,
  linkedSignal,
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import { disabled, form, FormField } from '@angular/forms/signals';
import { ActivatedRoute, Router } from '@angular/router';
import { FAMILY, setupProgress, setupRoute } from '@oggio/api';
import {
  Alert,
  Button,
  ChipGroup,
  Divider,
  FormField as Field,
  Icon,
  RadioGroup,
  OnboardingShell,
  TextField,
  InlineMessage,
  Footer,
} from '@oggio/components';
import { removal } from './household-edit';

const homes = [
  { value: 'solo', label: 'Just me', icon: 'user' },
  { value: 'partner', label: 'Me and a partner', icon: 'users' },
  { value: 'kids', label: 'Me and my kids', icon: 'baby' },
  { value: 'family', label: 'Me, a partner and kids', icon: 'home' },
] as const;

function draftValues(key: string): string[] | undefined {
  const draft = sessionStorage.getItem(key);
  if (draft === null) return;
  try {
    const values: unknown = JSON.parse(draft);
    if (
      Array.isArray(values) &&
      values.every((value) => typeof value === 'string') &&
      (values.length === 1 ||
        (key === 'draft.faith' && values.length === 0) ||
        (key === 'draft.about' && values.length === 2) ||
        (key === 'draft.location' && values.length === 4))
    )
      return values;
  } catch {
    // A broken entry should never hide the last saved answer.
  }
  sessionStorage.removeItem(key);
  return undefined;
}

@Component({
  selector: 'og-wizard',
  imports: [
    FormField,
    Alert,
    Button,
    ChipGroup,
    Divider,
    Field,
    Icon,
    RadioGroup,
    OnboardingShell,
    TextField,
    InlineMessage,
    Footer,
  ],
  styleUrl: './wizard.scss',
  templateUrl: './wizard.html',
})
export class Wizard {
  private readonly api = inject(FAMILY);
  private readonly lifetime = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly router = inject(Router);
  private readonly activated = inject(ActivatedRoute);
  private readonly route = toSignal(this.activated.paramMap, { requireSync: true });
  protected readonly steps = computed(() => this.api.state()?.steps ?? []);
  protected readonly about = computed(() => this.route().get('key') === 'about');
  protected readonly step = computed(() =>
    this.steps().find((s) => s.key === (this.about() ? 'name' : this.route().get('key'))),
  );
  protected readonly progress = computed(() =>
    setupProgress(this.api.state(), this.step()?.key ?? ''),
  );
  private readonly homeStep = computed(() => this.steps().find((step) => step.key === 'home'));
  protected readonly homes = homes;
  protected readonly removal = computed(() =>
    this.about() ? removal(this.homeStep(), this.selectedHome()?.label ?? '') : undefined,
  );
  protected readonly options = computed(() =>
    (this.step()?.options ?? []).map((value) => ({ label: value, value })),
  );
  protected readonly pending = linkedSignal({
    source: this.route,
    computation: (): 'location' | 'save' | undefined => undefined,
  });
  protected readonly busy = computed(() => !!this.pending());
  protected readonly error = linkedSignal({ source: this.route, computation: () => '' });
  protected readonly homeError = linkedSignal({ source: this.route, computation: () => '' });
  /** The save failed for a reason the answer cannot change, such as a lost connection. */
  private readonly blameless = linkedSignal({ source: this.error, computation: () => false });
  /** The message, when it is about the answer. */
  protected readonly fieldError = computed(() => (this.blameless() ? '' : this.error()));
  protected readonly canLocate = !!navigator.geolocation;
  private readonly draftKey = computed(() => 'draft.' + this.route().get('key'));
  private readonly initial = computed(() => {
    const step = this.step();
    const draft = draftValues(this.draftKey());
    if (this.about()) {
      const text = draft?.[0] ?? draftValues('draft.name')?.[0] ?? step?.values?.[0] ?? '';
      const savedHome = draftValues('draft.home')?.[0] ?? this.homeStep()?.values?.[0];
      const home = draft?.[1] ?? homes.find((option) => option.label === savedHome)?.value ?? '';
      return { text, values: [text, home] };
    }
    const values = draft ?? step?.values ?? [];
    return {
      text: step?.kind === 'location' && values.length >= 3 ? '' : (values[0] ?? ''),
      values,
    };
  });
  protected readonly data = linkedSignal(this.initial);
  protected readonly home = linkedSignal(() => this.initial().values[1] ?? '');
  private readonly selectedHome = computed(() =>
    homes.find((option) => option.value === this.home()),
  );
  protected readonly savedLocation = computed(() => {
    const step = this.step();
    return step?.kind === 'location' && step.values?.length === 3 ? step.values : null;
  });
  protected readonly found = computed(() => {
    const values = this.data().values;
    return this.step()?.kind === 'location' && values.length === 4
      ? { placeName: values[3], coordinates: values.slice(0, 3) }
      : undefined;
  });
  protected readonly incomplete = computed(() => {
    const step = this.step();
    if (step?.key === 'faith') return !step.options?.includes(this.data().text);
    return (
      step?.kind === 'location' &&
      !this.savedLocation() &&
      !this.found() &&
      !this.data().text.trim()
    );
  });
  protected readonly fields = form(this.data, (path) => disabled(path.text, this.busy));
  protected remember(text: string) {
    this.error.set('');
    if (this.found()) this.data.set({ text, values: [] });
    sessionStorage.setItem(
      this.draftKey(),
      JSON.stringify(this.about() ? [text, this.home()] : [text]),
    );
  }
  protected chooseHome(value: string) {
    this.homeError.set('');
    this.home.set(value);
    sessionStorage.setItem(this.draftKey(), JSON.stringify([this.data().text, value]));
  }
  protected select(values: string[]) {
    this.error.set('');
    this.data.set({ text: values[0] ?? '', values });
    sessionStorage.setItem(this.draftKey(), JSON.stringify(values));
  }
  protected back() {
    const previous = this.progress().previous;
    this.error.set('');
    void this.router.navigate(previous ? ['/setup', previous] : ['/']);
  }
  protected locate() {
    if (this.busy()) return;
    if (!navigator.geolocation) {
      this.error.set('Enter a city or postal code instead.');
      return;
    }
    const requestRoute = this.route();
    const used = document.activeElement as HTMLElement | null;
    this.error.set('');
    this.pending.set('location');
    // Browser permission prompts and the city preview can outlast the native position timeout.
    const deadline = AbortSignal.timeout(10000);
    const current = () =>
      !deadline.aborted && !this.lifetime.destroyed && requestRoute === this.route();
    const finish = (error = '') => {
      deadline.removeEventListener('abort', denied);
      if (this.lifetime.destroyed || requestRoute !== this.route()) return;
      this.pending.set(undefined);
      this.error.set(error);
      // Someone who has moved on, such as to Back, stays there.
      if ([document.body, used].includes(document.activeElement as HTMLElement | null))
        this.returnFocus(used);
    };
    const denied = () =>
      finish(
        "Your browser didn't share a location. Type your city above instead — it works just as well.",
      );
    deadline.addEventListener('abort', denied, { once: true });
    navigator.geolocation.getCurrentPosition(
      async (position) => {
        if (!current()) return;
        const coordinates = [
          position.coords.latitude.toFixed(2),
          position.coords.longitude.toFixed(2),
          Intl.DateTimeFormat().resolvedOptions().timeZone,
        ];
        try {
          const placeName = await this.api.previewLocation(coordinates);
          if (!current()) return;
          const values = [...coordinates, placeName];
          this.data.set({ text: '', values });
          sessionStorage.setItem(this.draftKey(), JSON.stringify(values));
          finish();
        } catch {
          if (current())
            finish('Couldn’t find your location. Try again or enter a city or postal code.');
        }
      },
      () => {
        if (current()) denied();
      },
      { timeout: 10000 },
    );
  }
  protected async save(skip = false) {
    if (this.busy() || (!skip && this.incomplete())) return;
    const step = this.step();
    if (!step) return;
    const home = this.about() ? this.selectedHome() : undefined;
    if (this.about()) {
      this.error.set(
        this.data().text.trim() ? '' : 'Add your first name so we know what to call you.',
      );
      this.homeError.set(home ? '' : "Choose who's at home.");
      if (this.error() || this.homeError()) {
        this.returnFocus();
        return;
      }
    }
    this.pending.set('save');
    this.error.set('');
    const used = document.activeElement as HTMLElement | null;
    const removed = this.removal();
    const route = this.route();
    try {
      const { text } = this.data();
      const point = !text.trim() && (this.found()?.coordinates ?? this.savedLocation());
      const state = home
        ? await this.api.save('about', { name: text, home: home.value })
        : step.key === 'faith'
          ? await this.api.save('faith', { faith: skip ? null : text })
          : await this.api.save('location', point ? { point } : { place: text });
      if (home) {
        sessionStorage.removeItem('draft.about');
        sessionStorage.removeItem('draft.home');
      }
      sessionStorage.removeItem('draft.' + step.key);
      if (removed) {
        for (const key of Object.keys(sessionStorage)) {
          const draft = /^draft\.(?:edit\.)?(.+)$/.exec(key);
          if (draft && removed.drops(draft[1])) sessionStorage.removeItem(key);
        }
      }
      if (this.lifetime.destroyed || route !== this.route()) return;
      await this.router.navigate(setupRoute(state));
    } catch (e) {
      const detail =
        e instanceof HttpErrorResponse && (e.error?.errors?.[step.key]?.[0] ?? e.error?.detail);
      const homeIssue = e instanceof HttpErrorResponse && e.error?.errors?.home?.[0];
      if (home && homeIssue) this.homeError.set(homeIssue);
      else if (home && detail === 'Choose an option.') this.homeError.set(detail);
      else this.error.set(detail || 'Couldn’t save. Please try again.');
      // Too many saves is not about the answer, so keep it out of the field and say so beside the button.
      this.blameless.set(!detail || (e instanceof HttpErrorResponse && e.status === 429));
      this.returnFocus(used);
    } finally {
      if (route === this.route()) this.pending.set(undefined);
    }
  }
  /** Saving disables the form and drops focus. Go to the field to correct, or back to the button. */
  private returnFocus(used?: HTMLElement | null) {
    afterNextRender(
      () => {
        const field = this.host.nativeElement.querySelector<HTMLElement>(
          this.homeError() && !this.fieldError()
            ? 'fieldset[aria-invalid="true"] input[type=radio]'
            : 'input[aria-invalid="true"]',
        );
        (field ?? used)?.focus();
        // A long question can put its message a screen away from the control that was used.
        this.host.nativeElement
          .querySelector('[role="alert"]')
          ?.scrollIntoView?.({ block: 'nearest' });
      },
      { injector: this.injector },
    );
  }
}
