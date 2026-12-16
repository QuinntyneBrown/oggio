import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  resource,
  signal,
  viewChild,
  viewChildren,
} from '@angular/core';
import { FormField as BindField, form } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import {
  Alert,
  Button,
  DatePicker,
  Dialog,
  FormField,
  Icon,
  PageHeading,
  RadioGroup,
  Select,
  TextField,
} from '@oggio/components';
import { Action, AdminApi } from './admin-api';
import { AddEvents } from './add-events';
import { CarouselEvent } from './carousel-event';
import { ruleHints, signalHint, validateCarousel } from './carousel-editor-fields';
import {
  CarouselsApi,
  kinds,
  rules,
  signals,
  type CarouselDraft,
  type PickedEvent,
} from './carousels-api';
import { Feedback } from './feedback';
import { LoadState } from './load-state';

const choices = (items: Record<string, string>) =>
  Object.entries(items).map(([value, label]) => ({ value, label }));

@Component({
  imports: [
    AddEvents,
    Alert,
    BindField,
    Button,
    CarouselEvent,
    DatePicker,
    DatePipe,
    Dialog,
    Feedback,
    FormField,
    Icon,
    LoadState,
    PageHeading,
    RadioGroup,
    RouterLink,
    Select,
    TextField,
  ],
  selector: 'og-carousel-editor',
  styleUrl: './carousel-editor.scss',
  templateUrl: './carousel-editor.html',
  host: { '(window:beforeunload)': 'beforeUnload($event)' },
})
export class CarouselEditor {
  readonly id = input<string>();
  private readonly api = inject(CarouselsApi);
  private readonly session = inject(AdminApi).session;
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly feedback = viewChild.required(Feedback);
  private readonly summary = viewChild<ElementRef<HTMLElement>>('summary');
  private readonly picker = viewChild(AddEvents);
  private readonly rows = viewChildren<ElementRef<HTMLElement>>('row');
  protected readonly kinds = kinds;
  protected readonly kindOptions = [
    {
      value: 'editorial',
      label: kinds['editorial'],
      hint: 'You choose the events and their order.',
    },
    { value: 'automatic', label: kinds['automatic'], hint: 'A rule fills the carousel each day.' },
    { value: 'personal', label: kinds['personal'], hint: 'Oggio matches events to each family.' },
  ];
  protected readonly sizes = choices({ standard: 'Standard', wide: 'Wide' });
  protected readonly rules = choices(rules);
  protected readonly signals = choices(signals);
  protected readonly ruleHints = ruleHints;
  protected readonly signalHint = signalHint;
  // Other API paths under /carousels (such as /events) return a different resource.
  private readonly invalidId = computed(() => {
    const id = this.id();
    return id !== undefined && !/^[a-f\d]{8}-(?:[a-f\d]{4}-){3}[a-f\d]{12}$/i.test(id);
  });
  protected readonly source = resource({
    params: () => (this.invalidId() ? undefined : this.id()),
    loader: ({ params }) => this.api.get(params),
  });
  protected readonly missing = computed(() => {
    const error = this.source.error();
    return this.invalidId() || (error instanceof HttpErrorResponse && error.status === 404);
  });
  protected readonly detail = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  private readonly initial = computed(() => {
    const draft = this.detail()?.draft;
    return {
      kind: draft?.kind ?? 'editorial',
      title: draft?.title ?? '',
      note: draft?.note ?? '',
      size: draft?.size ?? 'standard',
      showFrom: draft?.showFrom ?? '',
      showUntil: draft?.showUntil ?? '',
      rule: draft?.rule ?? 'thisMorning',
      signal: draft?.signal ?? 'personInterest',
    };
  });
  protected readonly values = linkedSignal(this.initial);
  protected readonly fields = form(this.values);
  protected readonly picks = linkedSignal(() => this.detail()?.events ?? []);
  protected readonly dirty = computed(() => {
    const saved = this.detail()?.events ?? [];
    const picked = this.picks();
    return (
      JSON.stringify(this.initial()) !== JSON.stringify(this.values()) ||
      picked.length !== saved.length ||
      picked.some((item, i) => item.id !== saved[i].id)
    );
  });
  private readonly draft = computed<CarouselDraft>(() => {
    const { kind, size, title, note, showFrom, showUntil, rule, signal } = this.values();
    return {
      kind,
      size,
      title: title.trim(),
      note,
      showFrom: showFrom || null,
      showUntil: showUntil || null,
      rule: kind === 'automatic' ? rule : null,
      signal: kind === 'personal' ? signal : null,
      eventIds: kind === 'editorial' ? this.picks().map((item) => item.id) : [],
      version: this.detail()?.draft.version ?? 0,
    };
  });
  private readonly attempted = linkedSignal({ source: this.detail, computation: () => false });
  protected readonly errors = computed<ReturnType<typeof validateCarousel>>(() =>
    this.attempted() ? validateCarousel(this.values()) : {},
  );
  protected readonly count = computed(() => Object.keys(this.errors()).length);
  protected readonly task = new Action();
  protected readonly stale = signal(false);
  protected readonly confirmLeave = signal<((answer: boolean) => void) | null>(null);
  protected readonly preview = resource({
    params: () => (this.id() && !this.detail() ? undefined : this.draft()),
    loader: async ({ params, abortSignal }) => {
      await new Promise((ready) => setTimeout(ready, 400));
      abortSignal.throwIfAborted();
      return this.api.preview(params);
    },
  });
  protected readonly cards = computed(() =>
    this.preview.hasValue()
      ? this.preview.value().events
      : this.values().kind === 'editorial'
        ? this.picks()
        : [],
  );

  constructor() {
    if (this.router.currentNavigation()?.extras.info === 'draft-created') {
      afterNextRender(() => this.feedback().show('Draft saved.'));
    }
  }
  protected save() {
    if (this.stale()) return;
    this.attempted.set(true);
    if (this.count()) {
      afterNextRender(() => this.summary()?.nativeElement.focus(), { injector: this.injector });
      return;
    }
    const id = this.id();
    return this.task.run(async () => {
      try {
        const saved = id
          ? await this.api.update(id, this.draft())
          : await this.api.create(this.draft());
        if (id) {
          this.source.set(saved);
          this.feedback().show('Changes saved.');
        } else {
          // Show the saved heading only on the reloadable URL, never on /new.
          await this.router.navigate(['/carousels', saved.id], {
            replaceUrl: true,
            info: 'draft-created',
          });
        }
      } catch (error) {
        this.stale.set(error instanceof HttpErrorResponse && error.status === 409);
        throw error;
      }
    });
  }
  protected reload() {
    this.task.error.set('');
    this.stale.set(false);
    this.source.reload();
  }
  canLeave(): boolean | Promise<boolean> {
    if (!this.dirty()) return true;
    if (this.task.busy() || this.confirmLeave()) return false;
    return new Promise((resolve) => this.confirmLeave.set(resolve));
  }
  protected decide(leave: boolean) {
    this.confirmLeave()?.(leave);
    this.confirmLeave.set(null);
  }
  protected beforeUnload(event: BeforeUnloadEvent) {
    if (this.session()?.me && this.dirty()) event.preventDefault();
  }
  protected add(items: PickedEvent[]) {
    const first = this.picks().length;
    this.picks.update((rows) => [...rows, ...items]);
    this.focusPick(first);
  }
  protected change(index: number, step: -1 | 0 | 1) {
    const rows = [...this.picks()];
    const [item] = rows.splice(index, 1);
    if (step) rows.splice(index + step, 0, item);
    this.picks.set(rows);
    this.focusPick(Math.min(index + step, rows.length - 1));
  }
  private focusPick(index: number) {
    afterNextRender(
      () => {
        if (index < 0) this.picker()?.focus();
        else this.rows()[index]?.nativeElement.focus();
      },
      { injector: this.injector },
    );
  }
}
