import { HttpErrorResponse } from '@angular/common/http';
import {
  afterNextRender,
  afterRenderEffect,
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
} from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  Alert,
  Button,
  Dialog,
  FormField,
  Icon,
  Link,
  PageHeading,
  Tabs,
  Textarea,
  TextField,
} from '@oggio/components';
import { Action, AdminApi } from './admin-api';
import {
  described,
  detailProblems,
  editedWhen,
  slugTyped,
  type EditedSection,
  type Problems,
} from './collection-words';
import { CollectionEventsTab } from './collection-events-tab';
import { CollectionHero } from './collection-hero';
import { CollectionPreview } from './collection-preview';
import { CollectionSections } from './collection-sections';
import {
  CollectionsApi,
  type CollectionEvent,
  type CollectionWords,
  type HeroImage,
} from './collections-api';
import { CopyLink } from './copy-link';
import { Feedback } from './feedback';
import { LoadState } from './load-state';

interface Picked {
  events: readonly CollectionEvent[];
  sections: readonly EditedSection[];
}

/** The editor of one collection: its page, its events, its draft and its history (L2-326 to L2-330, L2-341). */
@Component({
  selector: 'og-collection',
  imports: [
    Alert,
    Button,
    CollectionEventsTab,
    CollectionHero,
    CollectionPreview,
    CollectionSections,
    CopyLink,
    Dialog,
    Feedback,
    FormField,
    Icon,
    Link,
    LoadState,
    PageHeading,
    RouterLink,
    Tabs,
    Textarea,
    TextField,
  ],
  templateUrl: './collection.html',
  styleUrl: './collection.scss',
  host: { '(window:beforeunload)': 'beforeUnload($event)' },
})
export class Collection {
  private readonly api = inject(CollectionsApi);
  private readonly session = inject(AdminApi).session;
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);
  private readonly messages = viewChild.required(Feedback);
  readonly id = input.required<string>();
  protected readonly source = resource({
    params: () => this.id(),
    loader: ({ params }) => this.api.get(params),
  });
  protected readonly detail = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  protected readonly item = computed(() => {
    const detail = this.detail();
    return detail ? described(detail.row) : null;
  });
  protected readonly history = computed(() =>
    (this.detail()?.history ?? []).map((line) => ({ ...line, when: editedWhen(line.at) })),
  );
  protected readonly gone = computed(() => {
    const error = this.source.error();
    return ((error?.cause ?? error) as HttpErrorResponse | undefined)?.status === 404;
  });
  protected readonly slugTyped = slugTyped;
  private readonly saved = computed<(CollectionWords & Picked) | undefined>(() => {
    const detail = this.detail();
    return (
      detail && {
        ...detail.draft,
        events: detail.events,
        sections: detail.sections.map((section) => {
          const event = detail.featured.find(({ id }) => id === section.eventId);
          return event ? { ...section, event } : section;
        }),
      }
    );
  });
  protected readonly values = linkedSignal(() => this.saved());
  protected readonly dirty = computed(
    () => JSON.stringify(this.values()) !== JSON.stringify(this.saved()),
  );
  protected readonly tab = signal(0);
  protected readonly tabs = computed(() => [
    { label: 'Page' },
    { label: 'Events · ' + (this.values()?.events.length ?? 0) },
  ]);
  protected readonly problems = linkedSignal<unknown, Problems>({
    source: this.detail,
    computation: () => ({}),
  });
  /** Who saved first, once a save was refused for it. */
  protected readonly stale = linkedSignal({ source: this.detail, computation: () => '' });
  protected readonly task = new Action();
  protected readonly confirmLeave = signal<((answer: boolean) => void) | null>(null);

  constructor() {
    // The bar arrives with the first change. Keep the field being typed in clear of it on a small phone.
    afterRenderEffect(() => {
      if (this.dirty() && this.host.contains(document.activeElement))
        document.activeElement!.scrollIntoView({ block: 'nearest' });
    });
  }

  protected type(field: Exclude<keyof CollectionWords, 'hero'>, words: string) {
    this.values.update((values) => values && { ...values, [field]: words });
    this.problems.update((all) => ({ ...all, [field]: undefined }));
  }
  protected setEvents(events: readonly CollectionEvent[]) {
    this.values.update((values) => values && { ...values, events });
    this.problems.update((all) => ({ ...all, events: undefined }));
  }
  protected setSections(sections: readonly EditedSection[]) {
    this.values.update((values) => values && { ...values, sections });
    this.problems.update((all) =>
      Object.fromEntries(Object.entries(all).filter(([field]) => !field.startsWith('sections'))),
    );
  }
  protected setHero(hero: HeroImage | null) {
    this.values.update((values) => values && { ...values, hero });
    this.problems.update((all) => ({
      ...all,
      hero: undefined,
      alt: undefined,
      focus: undefined,
    }));
  }
  protected save() {
    const typed = this.values();
    const version = this.detail()?.version;
    if (!typed || !version) return;
    this.problems.set(detailProblems(typed));
    if (Object.keys(this.problems()).length) return this.focusProblem();
    return this.task.run(async () => {
      try {
        const saved = await this.api.save(this.id(), {
          version,
          name: typed.name.trim(),
          tagline: typed.tagline.trim(),
          intro: typed.intro.trim(),
          slug: typed.slug,
          hero: typed.hero && { ...typed.hero, alt: typed.hero.alt.trim() },
          eventIds: typed.events.map((event) => event.id),
          sections: typed.sections.map((section) => ({ ...section, event: undefined })),
        });
        // Anything typed while the save travelled stays, as a new change.
        const now = this.values();
        this.source.set(saved);
        if (now !== typed) this.values.set(now);
        else this.focusHeading();
        this.messages().show('Draft saved');
      } catch (error) {
        this.refused(error);
      }
    });
  }
  private refused(error: unknown) {
    const problem = error instanceof HttpErrorResponse ? error.error : null;
    if (problem?.field) {
      this.problems.set({ [problem.field]: problem.detail });
      this.focusProblem();
    } else if (problem?.actor) {
      this.stale.set(`${problem.actor} changed this collection ${editedWhen(problem.at)}.`);
    } else {
      this.messages().error('Couldn’t save. Try again.', 'Try again', () => void this.save());
    }
  }
  /** Opens the tab that holds the problem, then goes to its field. An alert about events takes focus itself. */
  private focusProblem() {
    this.tab.set(this.problems().events ? 1 : 0);
    afterNextRender(() => this.host.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus(), {
      injector: this.injector,
    });
  }
  /** The bar goes once nothing is unsaved, so focus waits on the heading. */
  private focusHeading() {
    this.host.querySelector('h1')?.focus();
  }
  protected discard() {
    this.values.set(this.saved());
    this.problems.set({});
    this.focusHeading();
  }
  protected reload() {
    this.focusHeading();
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
}
