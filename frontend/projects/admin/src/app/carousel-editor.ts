import { NgTemplateOutlet } from '@angular/common';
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
import { FormField as BindField, form, max, min } from '@angular/forms/signals';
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
  Slider,
  TextField,
} from '@oggio/components';
import { Action, AdminApi } from './admin-api';
import { EventPicker } from './event-picker';
import { CarouselActions } from './carousel-actions';
import { CarouselConfirm, visibilityMessage } from './carousel-confirm';
import { CarouselEvent } from './carousel-event';
import { CarouselMixOrder } from './carousel-mix-order';
import { CarouselOrder } from './carousel-order';
import { CarouselSide, type SideCard } from './carousel-side';
import {
  kindHints,
  queryMistake,
  ruleHints,
  signalHint,
  topUps,
  validateCarousel,
} from './carousel-editor-fields';
import {
  CarouselsApi,
  kinds,
  rules,
  signals,
  type CarouselDraft,
  type CarouselMatch,
  type CarouselList,
  type CarouselPreview,
  type PickedEvent,
  type Shown,
  type TagMatch,
} from './carousels-api';
import { CollectionSource } from './collection-source';
import { QuerySource } from './query-source';
import { ShowChoice } from './show-choice';
import { TagSource } from './tag-source';
import { Feedback } from './feedback';
import { LoadState } from './load-state';

const choices = (items: Record<string, string>) =>
  Object.entries(items).map(([value, label]) => ({ value, label }));

@Component({
  imports: [
    EventPicker,
    Alert,
    BindField,
    Button,
    CarouselConfirm,
    CarouselEvent,
    CarouselMixOrder,
    CarouselOrder,
    CarouselSide,
    CollectionSource,
    QuerySource,
    ShowChoice,
    TagSource,
    DatePicker,
    Dialog,
    Feedback,
    FormField,
    Icon,
    LoadState,
    NgTemplateOutlet,
    PageHeading,
    RadioGroup,
    RouterLink,
    Select,
    Slider,
    TextField,
  ],
  selector: 'og-carousel-editor',
  styleUrl: './carousel-editor.scss',
  templateUrl: './carousel-editor.html',
  host: { '(window:beforeunload)': 'beforeUnload($event)' },
})
export class CarouselEditor {
  readonly id = input<string>();
  /** The AI suggestion under review, from the query of /carousels/new. */
  readonly suggestion = input<string>();
  private readonly api = inject(CarouselsApi);
  private readonly session = inject(AdminApi).session;
  protected readonly unfiltered = computed(() => !!this.session()?.unfilteredCarousels);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly feedback = viewChild.required(Feedback);
  private readonly summary = viewChild<ElementRef<HTMLElement>>('summary');
  private readonly picker = viewChild(EventPicker);
  protected readonly collectionSource = viewChild(CollectionSource);
  protected readonly tagSource = viewChild(TagSource);
  protected readonly querySource = viewChild(QuerySource);
  protected readonly showChoice = viewChild(ShowChoice);
  private readonly rows = viewChildren<ElementRef<HTMLElement>>('row');
  protected readonly kinds = kinds;
  protected readonly kindHints = kindHints;
  protected readonly kindOptions = computed(() =>
    Object.entries(kindHints)
      .filter(([value]) => value !== 'collections' || this.session()?.collections)
      .map(([value, hint]) => ({ value, label: kinds[value], hint })),
  );
  protected readonly topUps = topUps;
  /** Whose carousel the preview shows, for the kinds that depend on the household. */
  protected readonly samples: Record<string, string> = {
    personal: 'Sample family',
    collections: 'Sample household',
  };
  protected readonly sizes = [
    { value: 'standard', label: 'Standard', hint: 'Small cards. Best for most carousels.' },
    { value: 'wide', label: 'Wide', hint: 'Large cards. Use for one or two that lead.' },
  ];
  protected readonly matches = [
    { value: 'any', label: 'Any of them', hint: 'Carries at least one of the tags' },
    { value: 'all', label: 'All of them', hint: 'Carries every tag' },
  ];
  protected readonly combines = [
    { value: 'mix', label: 'Mix them', hint: 'One from each in turn' },
    { value: 'sequence', label: 'One after another', hint: 'All of the first, then the next' },
  ];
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
  private readonly proposal = resource({
    params: () => (this.id() ? undefined : this.suggestion()),
    loader: ({ params }) => this.api.suggestion(params),
  });
  /** The suggestion this draft starts from, with the model's reasons. */
  protected readonly origin = computed(() =>
    this.proposal.hasValue() ? this.proposal.value() : undefined,
  );
  protected readonly loading = computed(() => this.source.isLoading() || this.proposal.isLoading());
  protected readonly failure = computed(() => this.source.error() ?? this.proposal.error());
  protected readonly missing = computed(() => {
    const error = this.failure();
    return this.invalidId() || (error instanceof HttpErrorResponse && error.status === 404);
  });
  protected readonly detail = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  private readonly initial = computed(() => {
    const saved = this.detail()?.draft;
    const draft = saved ?? this.origin();
    return {
      kind: saved?.kind ?? 'editorial',
      title: draft?.title ?? '',
      note: draft?.note ?? '',
      size: draft?.size ?? 'standard',
      showFrom: saved?.showFrom ?? '',
      showUntil: saved?.showUntil ?? '',
      rule: saved?.rule ?? 'thisMorning',
      signal: saved?.signal ?? 'personInterest',
      topUp: saved?.topUp ?? 'approve',
      collections: saved?.collections ?? [],
      combine: saved?.combine ?? 'mix',
      limit: saved?.limit ?? 20,
      tags: saved?.tags ?? [],
      match: saved?.match ?? ('any' as TagMatch),
      query: saved?.query ?? '',
      // Null until chosen: a new carousel starts from its kind's own (L2-412 criterion 4, L2-413 criterion 5).
      shows: saved?.shows ?? (null as Shown[] | null),
    };
  });
  /** What a carousel from tags or from a query shows, its kind's default until chosen. */
  protected readonly shows = computed<Shown[]>(() => {
    const { kind, shows } = this.values();
    return shows ?? (kind === 'query' ? ['events'] : ['events', 'films', 'restaurants']);
  });
  protected readonly values = linkedSignal(this.initial);
  protected readonly fields = form(this.values, ({ limit }) => {
    min(limit, 6);
    max(limit, 30);
  });
  /** The events on screen before any edit: the saved carousel's, or the suggestion's. */
  private readonly given = computed(() => this.detail()?.events ?? this.origin()?.events ?? []);
  protected readonly picks = linkedSignal(() => this.given());
  protected readonly dirty = computed(() => {
    const saved = this.given();
    const picked = this.picks();
    return (
      JSON.stringify(this.initial()) !== JSON.stringify(this.values()) ||
      picked.length !== saved.length ||
      picked.some((item, i) => item.id !== saved[i].id)
    );
  });
  /** Where it stands in the list, which is the order families see. */
  private readonly list = resource({
    params: () => (this.detail() ? this.status() : undefined),
    loader: () => this.api.list(),
  });
  protected readonly position = computed(() => {
    const rows = this.list.hasValue() ? this.list.value().rows : [];
    const index = rows.findIndex((row) => row.id === this.id());
    return index < 0 ? '' : `Position ${index + 1} of ${rows.length}`;
  });
  /** False when the model is switched off. */
  private readonly ai = resource({
    params: () => (this.invalidId() || this.values().kind !== 'editorial' ? undefined : true),
    loader: () => this.api.suggestions(),
  });
  protected readonly aiOff = computed(() => this.ai.hasValue() && !this.ai.value().available);
  /** Events the model proposed that wait for this admin. */
  protected readonly waiting = linkedSignal(() => this.detail()?.waiting ?? []);
  protected readonly toReview = computed(() => {
    const picked = new Set(this.picks().map((item) => item.id));
    return this.waiting().filter((match) => !picked.has(match.event.id));
  });
  protected readonly filling = new Action();
  /** Events added from a suggestion on this screen, until the carousel is saved. */
  private readonly suggestedHere = linkedSignal<unknown, Record<string, string>>({
    source: this.detail,
    computation: () => ({}),
  });
  protected readonly marks = computed(() => ({
    ...Object.fromEntries(
      Object.entries(this.detail()?.addedByAi ?? {}).map(([id, reason]) => [
        id,
        { label: 'Added by AI', reason },
      ]),
    ),
    ...Object.fromEntries(
      Object.entries(this.suggestedHere()).map(([id, reason]) => [
        id,
        { label: 'Suggested by AI', reason },
      ]),
    ),
  }));
  private readonly draft = computed<CarouselDraft>(() => {
    const { kind, size, title, note, showFrom, showUntil, rule, signal, topUp } = this.values();
    const { collections, combine, limit, tags, match, query } = this.values();
    const shows = this.shows();
    // Each kind sends only its own fields: the server refuses another kind's (L2-150).
    const source =
      kind === 'collections'
        ? { collections, combine, limit }
        : kind === 'tags'
          ? { tags, match, shows, limit }
          : kind === 'query'
            ? { query: query.trim(), shows, limit }
            : {};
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
      topUp: kind === 'editorial' ? topUp : null,
      ...source,
    };
  });
  private readonly attempted = linkedSignal({ source: this.detail, computation: () => false });
  protected readonly errors = computed<ReturnType<typeof validateCarousel>>(() =>
    this.attempted() ? validateCarousel({ ...this.values(), shows: this.shows() }) : {},
  );
  protected readonly count = computed(() => Object.keys(this.errors()).length);
  protected readonly task = new Action();
  protected readonly stale = signal(false);
  protected readonly statuses = { draft: 'Draft', live: 'Live', paused: 'Paused' };
  protected readonly status = linkedSignal(() => this.detail()?.status ?? 'draft');
  protected readonly actions = new CarouselActions(
    () => this.feedback(),
    (list) => void this.showStatus(list),
  );
  protected readonly confirmLeave = signal<((answer: boolean) => void) | null>(null);
  protected readonly preview = resource({
    params: () =>
      (this.id() && !this.detail()) || (this.suggestion() && !this.origin())
        ? undefined
        : this.draft(),
    loader: async ({ params, abortSignal }) => {
      await new Promise((ready) => setTimeout(ready, 400));
      abortSignal.throwIfAborted();
      // Nothing to ask the server for yet (L2-412 criterion 8, L2-413 criterion 4).
      const waiting =
        params.kind === 'tags' && !params.tags?.length
          ? 'Choose a tag to see the carousel.'
          : params.kind === 'query' && !params.query
            ? 'Enter a query to see the carousel.'
            : params.kind === 'query' && queryMistake(params.query!)
              ? 'Fix the query to see the carousel.'
              : '';
      if (waiting) {
        const { title, note } = params;
        return { title, note, coverage: waiting, events: [], items: [] } as CarouselPreview;
      }
      return this.api.preview(params);
    },
  });
  protected readonly checked = computed(() => {
    const preview = this.preview.hasValue() ? this.preview.value() : undefined;
    return preview?.sample
      ? {
          ...preview.sample,
          reasons: new Map(preview.events.map((item) => [item.id, item.facts?.reason])),
        }
      : undefined;
  });
  protected readonly cards = computed(() =>
    this.preview.hasValue()
      ? this.preview.value().events
      : this.values().kind === 'editorial'
        ? this.picks()
        : [],
  );

  /** The cards of a carousel from tags or from a query, each event with its own card. */
  protected readonly mixed = computed<SideCard[] | null>(() => {
    const kind = this.values().kind;
    if (kind !== 'tags' && kind !== 'query') return null;
    const preview = this.preview.hasValue() ? this.preview.value() : undefined;
    return (preview?.items ?? []).map((item) => {
      if (item.kind !== 'event') return item;
      const event = preview?.events.find((one) => one.id === item.id) ?? {
        id: item.id,
        title: item.title,
        day: item.line,
        time: '',
        venue: '',
        photo: item.picture,
        score: null,
        cost: '',
      };
      return { ...item, event };
    });
  });

  /** What stands under the preview: how it was filled, or what is still missing. */
  protected readonly caption = computed(() => {
    if (this.preview.hasValue()) return this.preview.value().coverage;
    if (this.preview.isLoading()) return 'Updating preview…';
    if (this.values().kind !== 'editorial') return 'Complete the fields to see a preview.';
    return this.picks().length ? 'All chosen events.' : 'Add events to see the carousel.';
  });

  /** What collections fill the carousel with. The last answer stays while the next is worked out. */
  protected readonly order = linkedSignal<CarouselPreview | undefined, CarouselPreview | undefined>(
    {
      source: () => (this.preview.hasValue() ? this.preview.value() : undefined),
      computation: (now, before) => now ?? before?.value,
    },
  );

  constructor() {
    const info = this.router.currentNavigation()?.extras.info as
      'draft-created' | { published?: string; unpublished?: string } | undefined;
    if (info === 'draft-created') {
      afterNextRender(() => this.feedback().show('Draft saved.'));
    } else if (info?.published) {
      const message = `${info.published} is live. ${visibilityMessage(this.unfiltered())}`;
      afterNextRender(() => this.feedback().show(message));
    } else if (info?.unpublished) {
      const message = `Draft saved. ${info.unpublished}`;
      afterNextRender(() => this.feedback().error(message));
    }
  }
  // Only the status follows the server, so edits still on screen stay there.
  private async showStatus(list?: CarouselList) {
    const rows = (list ?? (await this.api.list())).rows;
    const row = rows.find((item) => item.id === this.id());
    if (row) this.status.set(row.status);
  }
  protected save() {
    if (!this.valid()) return;
    const id = this.id();
    return this.task.run(async () => {
      const saved = await this.write();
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
    });
  }
  protected chooseCollections(collections: string[]) {
    this.values.update((values) => ({ ...values, collections }));
  }
  protected chooseTags(tags: string[]) {
    this.values.update((values) => ({ ...values, tags }));
  }
  protected chooseShows(shows: Shown[]) {
    this.values.update((values) => ({ ...values, shows }));
  }
  protected setQuery(query: string) {
    this.values.update((values) => ({ ...values, query }));
  }
  private valid() {
    if (this.stale()) return false;
    this.attempted.set(true);
    if (!this.count()) return true;
    afterNextRender(() => this.summary()?.nativeElement.focus(), { injector: this.injector });
    return false;
  }
  /** Ask first. Nothing is saved until the admin says to put it live. */
  protected publish() {
    if (!this.valid()) return;
    return this.ask('publish');
  }
  protected ask(action: 'publish' | 'delete') {
    return this.task.run(async () => {
      const list = await this.api.list();
      const id = this.id();
      const draft = this.draft();
      const saved = list.rows.findIndex((row) => row.id === id);
      const row = {
        id: id ?? '',
        kind: draft.kind,
        title: draft.title,
        size: draft.size,
        rule: draft.rule,
        signal: draft.signal,
        status: this.status(),
        eventCount: draft.eventIds.length,
        collections: draft.collections?.length,
        tags: draft.tags,
        issue: null,
        toReview: 0,
      };
      const rows = [...list.rows];
      if (saved < 0) rows.push(row);
      else if (action === 'publish') rows[saved] = row;
      this.actions.ask(action, row.id, { version: list.version, rows });
    });
  }
  protected async confirm() {
    const asked = this.actions.question();
    if (!asked) return;
    if (asked.action === 'delete') {
      const done = await this.actions.confirm();
      if (!done) return;
      this.picks.set(this.given());
      this.values.set(this.initial());
      await this.router.navigate(['/carousels'], { info: { deleted: done.id } });
      return;
    }
    if (this.id() && !this.dirty()) return void (await this.actions.confirm());
    // Publish what is on screen: save it, then ask the list for its new version.
    this.actions.question.set(null);
    await this.task.run(async () => {
      const saved = await this.write();
      this.actions.ask('publish', saved.id, await this.api.list());
      if (this.id()) this.source.set(saved);
      const done = await this.actions.confirm();
      if (!this.id()) {
        // The draft now exists, so say on its own page how publishing went.
        this.picks.set(this.given());
        this.values.set(this.initial());
        await this.router.navigate(['/carousels', saved.id], {
          replaceUrl: true,
          info: done ? { published: saved.draft.title } : { unpublished: this.actions.failure() },
        });
      }
    });
  }
  private async write() {
    const id = this.id();
    try {
      if (id) return await this.api.update(id, this.draft());
      const origin = this.origin();
      // A reviewed suggestion becomes an ordinary draft that remembers where it started.
      return origin
        ? await this.api.accept(origin.id, this.draft())
        : await this.api.create(this.draft());
    } catch (error) {
      this.stale.set(error instanceof HttpErrorResponse && error.status === 409);
      throw error;
    }
  }
  protected fill() {
    return this.filling.run(async () => {
      const { title, note } = this.draft();
      const found = await this.api.match(title, note, []);
      // Keep anything chosen by hand while the model was thinking.
      for (const match of found) this.suggest(match);
    });
  }
  protected suggest({ event, reason }: CarouselMatch) {
    if (this.picks().length >= 30 || this.picks().some((item) => item.id === event.id)) return;
    this.picks.update((list) => [...list, event]);
    this.suggestedHere.update((all) => ({ ...all, [event.id]: reason }));
  }
  protected suggestAll() {
    for (const match of this.toReview()) this.suggest(match);
  }
  protected skip({ event }: CarouselMatch) {
    return this.task.run(async () => {
      const saved = await this.api.skip(this.id()!, [event.id]);
      // Only the waiting list changes, so unsaved edits stay on screen.
      this.waiting.set(saved.waiting);
    });
  }
  protected pause() {
    return this.task.run(async () => {
      const list = await this.api.list();
      await this.actions.pause(this.id()!, this.detail()!.draft.title, list.version);
    });
  }
  protected reload() {
    this.task.error.set('');
    this.stale.set(false);
    this.source.reload();
    this.proposal.reload();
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
