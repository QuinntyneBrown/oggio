import { HttpErrorResponse } from '@angular/common/http';
import {
  afterNextRender,
  Component,
  computed,
  inject,
  Injector,
  input,
  linkedSignal,
  resource,
  signal,
  viewChild,
  viewChildren,
} from '@angular/core';
import { disabled, FormField as BindField, form, readonly } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { EventsReturn } from './events-return';
import {
  Alert,
  Button,
  Dialog,
  FormField,
  Icon,
  PageHeading,
  Select,
  Skeleton,
} from '@oggio/components';
import { AdminApi } from './admin-api';
import { ItemTags } from './item-tags';
import { DetailsField } from './details-field';
import {
  changedOn,
  detailProblems,
  detailsToSave,
  detailValues,
  refusedProblems,
  statuses,
  type Problem,
  type TextKey,
} from './details-model';
import { EventTabs } from './event-tabs';
import { Feedback } from './feedback';

/** The optional details staff add to one event (L2-303). */
@Component({
  selector: 'og-details',
  imports: [
    Alert,
    BindField,
    Button,
    DetailsField,
    Dialog,
    EventTabs,
    Feedback,
    FormField,
    Icon,
    ItemTags,
    PageHeading,
    RouterLink,
    Select,
    Skeleton,
  ],
  templateUrl: './details.html',
  styleUrl: './details.scss',
  host: { '(window:beforeunload)': 'beforeUnload($event)' },
})
export class Details {
  readonly id = input.required<string>();
  private readonly returns = inject(EventsReturn);
  /** The Events list as it was left, or the plain list (L2-402). */
  protected readonly back = computed(() => this.returns.link(this.id()));
  private readonly api = inject(AdminApi);
  private readonly injector = inject(Injector);
  private readonly feedback = viewChild.required(Feedback);
  private readonly boxes = viewChildren(DetailsField);
  private readonly saveButton = viewChild<Button>('send');
  protected readonly statuses = statuses;
  protected readonly source = resource({
    params: () => this.id(),
    loader: ({ params }) => this.api.details(params),
  });
  protected readonly page = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  protected readonly missing = computed(() => {
    const error = this.source.error();
    const cause = error?.cause ?? error;
    return cause instanceof HttpErrorResponse && cause.status === 404;
  });
  private readonly initial = computed(() => detailValues(this.page()?.details ?? {}));
  protected readonly values = linkedSignal(this.initial);
  protected readonly saving = signal(false);
  protected readonly fields = form(this.values, (path) => {
    // What is being saved cannot change under the save.
    readonly(path, () => this.saving());
    disabled(path.status, () => this.saving());
  });
  protected readonly dirty = computed(
    () => JSON.stringify(this.initial()) !== JSON.stringify(this.values()),
  );
  /** Limits are checked from the first Save, and then as each field is corrected. */
  private readonly attempted = linkedSignal({ source: this.page, computation: () => false });
  /** What the server refused. It stands until something is typed. */
  private readonly refused = linkedSignal<unknown, Problem[]>({
    source: this.values,
    computation: () => [],
  });
  protected readonly problems = computed(() => {
    if (!this.attempted()) return [];
    const found = detailProblems(this.values());
    return found.length ? found : this.refused();
  });
  protected readonly errors = computed(
    () =>
      Object.fromEntries(this.problems().map(({ key, message }) => [key, message])) as Partial<
        Record<TextKey, string>
      >,
  );
  protected readonly failure = signal<'' | 'failed' | 'forbidden' | 'stale'>('');
  /** This admin saved since the page loaded, so the last change reads "just now". */
  private readonly savedHere = linkedSignal({ source: this.id, computation: () => false });
  protected readonly changed = computed(() => {
    const page = this.page();
    if (!page?.changedBy || !page.changedAt) return 'Nothing added yet';
    const when = this.savedHere() ? 'just now' : changedOn(page.changedAt);
    return `Last changed by ${page.changedBy}, ${when}`;
  });
  protected readonly confirmLeave = signal<((answer: boolean) => void) | null>(null);

  protected retry() {
    this.source.reload();
  }

  /** Takes the other person's details. Nothing typed here is kept. */
  protected reload() {
    this.failure.set('');
    this.savedHere.set(false);
    this.source.reload();
  }

  protected async save() {
    const page = this.page();
    if (!page || this.saving()) return;
    this.attempted.set(true);
    this.refused.set([]);
    if (this.problems().length) return this.show(this.problems()[0].key);
    const id = this.id();
    this.saving.set(true);
    this.failure.set('');
    let refused: Problem[] = [];
    try {
      const next = await this.api.saveDetails(id, page.version, detailsToSave(this.values()));
      if (id !== this.id()) return;
      this.source.set(next);
      this.savedHere.set(true);
      this.feedback().show('Details saved');
    } catch (error) {
      if (id !== this.id()) return;
      const status = error instanceof HttpErrorResponse ? error.status : 0;
      if (status === 400) refused = refusedProblems((error as HttpErrorResponse).error);
      if (refused.length) this.refused.set(refused);
      else this.failure.set(status === 409 ? 'stale' : status === 403 ? 'forbidden' : 'failed');
    } finally {
      this.saving.set(false);
    }
    if (refused.length) return this.show(refused[0].key);
    // The button could not hold focus while it was disabled.
    afterNextRender(
      () => {
        if (document.activeElement === document.body) this.saveButton()?.focus();
      },
      { injector: this.injector },
    );
  }

  /** Moves to a field with a problem, from Save or from the summary. */
  protected show(key: TextKey) {
    afterNextRender(() => this.box(key)?.focus(), { injector: this.injector });
  }

  protected box(key: TextKey) {
    return this.boxes().find((box) => box.key() === key);
  }

  protected focusLost() {
    this.saveButton()?.focus();
  }

  canLeave(): boolean | Promise<boolean> {
    if (!this.dirty()) return true;
    if (this.saving() || this.confirmLeave()) return false;
    return new Promise((resolve) => this.confirmLeave.set(resolve));
  }

  protected decide(leave: boolean) {
    this.confirmLeave()?.(leave);
    this.confirmLeave.set(null);
  }

  protected beforeUnload(event: BeforeUnloadEvent) {
    if (this.api.session()?.me && this.dirty()) event.preventDefault();
  }
}
