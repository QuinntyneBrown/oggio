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
  publishProblems,
  slugTyped,
  type EditedSection,
  type Problems,
} from './collection-words';
import { CollectionEventsTab } from './collection-events-tab';
import { CollectionHero } from './collection-hero';
import { CollectionPreview } from './collection-preview';
import { CollectionPublish } from './collection-publish';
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

function without(problems: Problems, ...groups: string[]): Problems {
  return Object.fromEntries(
    Object.entries(problems).filter(([field]) => !groups.includes(field.split('.')[0])),
  );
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
    CollectionPublish,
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
  /** What stopped the last save, by field. */
  private readonly refused = linkedSignal<unknown, Problems>({
    source: this.detail,
    computation: () => ({}),
  });
  /** Publish was asked for and something is missing. From then on each gap goes as it is filled. */
  private readonly publishing = linkedSignal({ source: this.detail, computation: () => false });
  private readonly needs = computed<Problems>(() => {
    const draft = this.values();
    return this.publishing() && draft ? publishProblems(draft, this.detail()?.others ?? []) : {};
  });
  protected readonly problems = computed<Problems>(() => ({ ...this.needs(), ...this.refused() }));
  /** What to fix before publishing, each with where it is. */
  protected readonly toFix = computed(() =>
    (Object.entries(this.needs()) as [keyof Problems, string][]).map(([field, message]) => {
      const [, section] = /^sections\.(\d+)/.exec(field) ?? [];
      const words = message.replace(/\.$/, '');
      return { field, words: section ? `Section ${+section + 1}: ${words}` : words };
    }),
  );
  /** What the bar says and offers. Nothing is left to do once families see what is saved. */
  protected readonly bar = computed(() => {
    const detail = this.detail();
    if (!detail) return null;
    const published = detail.row.status === 'published';
    const note = published
      ? 'the live page won’t change until you publish'
      : 'it stays a draft until you publish';
    const label = this.dirty()
      ? 'Unsaved changes'
      : detail.unpublished
        ? 'Unpublished changes'
        : detail.row.status === 'draft'
          ? 'Draft'
          : '';
    return label ? { label, note, publish: published ? 'Publish changes' : 'Publish' } : null;
  });
  protected readonly asking = signal(false);
  private readonly sections = viewChild(CollectionSections);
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
    this.refused.update((all) => without(all, field));
  }
  protected setEvents(events: readonly CollectionEvent[]) {
    this.values.update((values) => values && { ...values, events });
    this.refused.update((all) => without(all, 'events'));
  }
  protected setSections(sections: readonly EditedSection[]) {
    this.values.update((values) => values && { ...values, sections });
    this.refused.update((all) => without(all, 'sections'));
  }
  protected setHero(hero: HeroImage | null) {
    this.values.update((values) => values && { ...values, hero });
    this.refused.update((all) => without(all, 'hero', 'alt', 'focus'));
  }
  protected save() {
    const typed = this.values();
    if (!typed) return;
    this.refused.set(detailProblems(typed));
    if (Object.keys(this.refused()).length) return this.focusProblem();
    return this.send(false);
  }
  /** Asks first, once nothing is missing. */
  protected askToPublish() {
    this.publishing.set(true);
    this.refused.set({});
    if (this.toFix().length) this.focusAfterRender('.fix .alert');
    else this.asking.set(true);
  }
  protected publish() {
    return this.send(true);
  }
  private send(publish: boolean) {
    const typed = this.values();
    const version = this.detail()?.version;
    if (!typed || !version) return;
    return this.task.run(async () => {
      try {
        const saved = await this.api[publish ? 'publish' : 'save'](this.id(), {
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
        else this.focusAfterRender('h1');
        this.asking.set(false);
        const { address, link } = described(saved.row);
        if (publish)
          this.messages().done('Published · ' + address, 'View page', () =>
            window.open(link, '_blank', 'noopener'),
          );
        else this.messages().show('Draft saved');
      } catch (error) {
        // What went wrong is shown on the page, so the question goes.
        this.asking.set(false);
        this.explain(error, publish);
      }
    });
  }
  private explain(error: unknown, publish: boolean) {
    const problem = error instanceof HttpErrorResponse ? error.error : null;
    if (problem?.field) {
      this.refused.set({ [problem.field]: problem.detail });
      this.focusProblem();
    } else if (problem?.actor) {
      this.stale.set(`${problem.actor} changed this collection ${editedWhen(problem.at)}.`);
    } else {
      this.messages().error(
        'Couldn’t save. Try again.',
        'Try again',
        () => void (publish ? this.publish() : this.save()),
      );
    }
  }
  private focusProblem() {
    this.goTo(Object.keys(this.refused())[0]);
  }
  /** Opens the tab and section that hold a field, then goes to it. An alert about events takes focus itself. */
  protected goTo(field: string) {
    this.tab.set(field === 'events' ? 1 : 0);
    const [, at, part] = field.split('.');
    if (part) this.afterRender(() => this.sections()?.show(+at, part));
    else
      this.focusAfterRender(
        `button[data-field="${field}"], [data-field="${field}"] :is(input, textarea)`,
      );
  }
  private focusAfterRender(selector: string) {
    this.afterRender(() => this.host.querySelector<HTMLElement>(selector)?.focus());
  }
  private afterRender(work: () => void) {
    afterNextRender(work, { injector: this.injector });
  }
  /** The bar goes once nothing is unsaved, so focus waits on the heading. */
  private focusHeading() {
    this.host.querySelector('h1')?.focus();
  }
  protected discard() {
    this.values.set(this.saved());
    this.refused.set({});
    this.publishing.set(false);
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
