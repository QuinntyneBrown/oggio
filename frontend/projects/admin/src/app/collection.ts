import { HttpErrorResponse } from '@angular/common/http';
import {
  afterNextRender,
  afterRenderEffect,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  resource,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import {
  Alert,
  Button,
  Dialog,
  FormField,
  Icon,
  Link,
  Menu,
  type MenuItem,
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
  ruleProblem,
  slugTyped,
  type EditedSection,
  type Problems,
} from './collection-words';
import { CollectionEmailsTab } from './collection-emails';
import { CollectionEventsTab } from './collection-events-tab';
import { CollectionRestaurantsTab } from './collection-restaurants-tab';
import { CollectionHero } from './collection-hero';
import { CollectionPreview } from './collection-preview';
import { CollectionQueries } from './collection-queries';
import { CollectionPublish } from './collection-publish';
import { CollectionRetire } from './collection-retire';
import { CollectionSections } from './collection-sections';
import {
  CollectionsApi,
  type CollectionDetail,
  type CollectionEmails,
  type CollectionEvent,
  type CollectionRestaurant,
  type CollectionRow,
  type CollectionWords,
  type HeroImage,
  type RuleMatch,
} from './collections-api';
import { CopyLink } from './copy-link';
import { Feedback } from './feedback';
import { LoadState } from './load-state';
import { scoreTime } from './score-time';

/** What a rule found, or why it cannot be read. */
interface Chosen extends RuleMatch {
  problem: string;
}
interface Picked {
  mode: CollectionRow['mode'];
  rule: string;
  /** The hand-picked events. */
  events: readonly CollectionEvent[];
  restaurants: readonly CollectionRestaurant[];
  sections: readonly EditedSection[];
  emails: CollectionEmails;
}

const nothing: Chosen = { count: 0, events: [], noPicture: 0, problem: '' };
const opened = ({ row, events, noPicture }: CollectionDetail): Chosen => ({
  count: row.events,
  events,
  noPicture,
  problem: '',
});

function without(problems: Problems, ...groups: string[]): Problems {
  return Object.fromEntries(
    Object.entries(problems).filter(([field]) => !groups.includes(field.split('.')[0])),
  );
}

/** The query of a carousel that shows one. Another keeps its query only while the editor is open. */
function queryOf({ kind, source, query }: EditedSection) {
  return kind === 'carousel' && source === 'query' ? query.trim() : '';
}

/** The draft as it is compared: the rule or the list, whichever chooses its events. */
function facts(draft: (CollectionWords & Picked) | undefined) {
  if (!draft) return '';
  const rule = draft.mode === 'rule';
  return JSON.stringify({
    ...draft,
    rule: rule ? draft.rule.trim() : '',
    events: rule ? [] : draft.events,
    sections: draft.sections.map((section) => ({ ...section, query: queryOf(section) })),
  });
}

/** The editor of one collection: its page, its events, its draft and its history (L2-326 to L2-330, L2-341). */
@Component({
  selector: 'og-collection',
  imports: [
    Alert,
    Button,
    CollectionEmailsTab,
    CollectionEventsTab,
    CollectionRestaurantsTab,
    CollectionHero,
    CollectionPreview,
    CollectionPublish,
    CollectionRetire,
    CollectionSections,
    CopyLink,
    Dialog,
    Feedback,
    FormField,
    Icon,
    Link,
    LoadState,
    Menu,
    PageHeading,
    RouterLink,
    Tabs,
    Textarea,
    TextField,
  ],
  templateUrl: './collection.html',
  styleUrl: './collection.scss',
  host: { '(window:beforeunload)': 'beforeUnload($event)' },
  providers: [CollectionQueries],
})
export class Collection {
  private readonly api = inject(CollectionsApi);
  private readonly queries = inject(CollectionQueries);
  private readonly session = inject(AdminApi).session;
  protected readonly testing = signal(false);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);
  private readonly router = inject(Router);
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
        mode: detail.row.mode,
        rule: detail.rule,
        events: detail.row.mode === 'picked' ? detail.events : [],
        restaurants: detail.restaurants ?? [],
        sections: detail.sections.map((section) => {
          const event = detail.featured.find(({ id }) => id === section.eventId);
          return event ? { ...section, event } : section;
        }),
        emails: detail.emails,
      }
    );
  });
  protected readonly values = linkedSignal(() => this.saved());
  protected readonly dirty = computed(() => facts(this.values()) !== facts(this.saved()));
  private readonly rule = computed(() => {
    const draft = this.values();
    return draft?.mode === 'rule' ? draft.rule.trim() : null;
  });
  /** What the rule finds, worked out once typing pauses. A saved one came with its events. */
  protected readonly match = resource({
    params: () => {
      const rule = this.rule();
      const detail = this.detail();
      return rule === null || !detail ? undefined : { rule, detail };
    },
    loader: async ({ params: { rule, detail }, abortSignal }): Promise<Chosen> => {
      if (detail.row.mode === 'rule' && rule === detail.rule) return opened(detail);
      if (!rule) return nothing;
      await new Promise((done) => setTimeout(done, 400));
      const problem = ruleProblem(rule);
      if (problem || abortSignal.aborted) return { ...nothing, problem };
      try {
        return { ...(await this.api.match(rule)), problem };
      } catch (error) {
        const refusal = error instanceof HttpErrorResponse ? error.error : null;
        if (refusal?.field !== 'rule') throw error;
        return { ...nothing, problem: refusal.detail };
      }
    },
  });
  /** The last answer stays while the next is worked out, and while the rule has an error. */
  private readonly found = linkedSignal<Chosen | undefined, Chosen | undefined>({
    source: () => (this.match.hasValue() ? this.match.value() : undefined),
    computation: (now, before) =>
      now?.problem && before?.value
        ? { ...before.value, problem: now.problem }
        : (now ?? before?.value),
  });
  /** The events the collection would have now, whichever way they are chosen. */
  protected readonly chosen = computed<Chosen>(() => {
    const draft = this.values();
    if (draft?.mode === 'picked')
      return { ...nothing, count: draft.events.length, events: [...draft.events] };
    const detail = this.detail();
    const found = this.found() ?? (detail?.row.mode === 'rule' ? opened(detail) : nothing);
    // An error belongs to the rule before, when this one got no answer.
    return this.match.error() ? { ...found, problem: '' } : found;
  });
  /** The rule as it was when a hand-picked list was left for it. */
  private readonly left = linkedSignal<unknown, string | null>({
    source: this.saved,
    computation: () => null,
  });
  protected readonly tab = signal(0);
  protected readonly tabs = computed(() => [
    { label: 'Page' },
    { label: 'Events · ' + this.chosen().count },
    { label: 'Places to eat · ' + (this.values()?.restaurants.length ?? 0) },
    { label: 'Email updates' },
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
    return this.publishing() && draft
      ? publishProblems(
          { ...draft, events: this.chosen().events },
          this.detail()?.others ?? [],
          (query) => {
            const answer = this.queries.of(query);
            return answer?.failed ? undefined : answer?.count;
          },
        )
      : {};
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
    const dirty = this.dirty();
    const at = detail.row.goesLiveAt && scoreTime(detail.row.goesLiveAt);
    const note = at
      ? `${dirty ? 'what you save goes' : published ? 'your changes go' : 'it goes'} live ${at}`
      : published
        ? 'the live page won’t change until you publish'
        : 'it stays a draft until you publish';
    const label = dirty
      ? 'Unsaved changes'
      : at
        ? 'Scheduled'
        : detail.unpublished
          ? 'Unpublished changes'
          : published
            ? ''
            : 'Draft';
    return label ? { label, note, publish: published ? 'Publish changes' : 'Publish' } : null;
  });
  protected readonly asking = signal(false);
  /** Why the time in the question was refused. */
  protected readonly timeProblem = signal('');
  /** What More actions offers. The last two ask first. */
  protected readonly more = computed(() => {
    const row = this.detail()?.row;
    const items: MenuItem[] = [];
    if (row?.goesLiveAt) items.push({ label: 'Cancel schedule', icon: 'x' });
    if (row?.status === 'published')
      items.push({ label: 'Unpublish', icon: 'eye-off', opens: true });
    items.push({ label: 'Delete collection', icon: 'trash', danger: true, opens: true });
    return items;
  });
  protected readonly retiring = signal<'unpublish' | 'delete' | null>(null);
  private readonly sections = viewChild(CollectionSections);
  /** Who saved first, once a save was refused for it. */
  protected readonly stale = linkedSignal({ source: this.detail, computation: () => '' });
  protected readonly task = new Action();
  protected readonly confirmLeave = signal<((answer: boolean) => void) | null>(null);

  /** The different queries of the carousels. Other edits leave them as they are, and ask nothing. */
  private readonly wanted = computed(
    () => [...new Set((this.values()?.sections ?? []).map(queryOf).filter(Boolean))],
    { equal: (one, other) => one.join('\n\n') === other.join('\n\n') },
  );

  constructor() {
    // The saved ones are asked for at once, and a typed one once typing pauses.
    effect((onCleanup) => {
      const wanted = this.wanted();
      const timer = setTimeout(() => this.queries.ask(wanted), untracked(this.dirty) ? 400 : 0);
      onCleanup(() => clearTimeout(timer));
    });
    // The bar arrives with the first change. Keep the field being typed in clear of it on a small phone.
    afterRenderEffect(() => {
      if (this.dirty() && this.host.contains(document.activeElement))
        document.activeElement!.scrollIntoView({ block: 'nearest' });
    });
  }

  protected type(field: Exclude<keyof CollectionWords, 'hero'> | 'rule', words: string) {
    this.values.update((values) => values && { ...values, [field]: words });
    this.refused.update((all) => without(all, field));
  }
  protected setRestaurants(restaurants: readonly CollectionRestaurant[]) {
    this.values.update((values) => values && { ...values, restaurants });
    this.refused.update((all) => without(all, 'restaurants'));
  }
  protected setEvents(events: readonly CollectionEvent[]) {
    this.values.update((values) => values && { ...values, events });
    this.refused.update((all) => without(all, 'events'));
  }
  /** A list starts with the rule's events, unless the rule is as it was when the list was left for it. */
  protected setMode(mode: CollectionRow['mode']) {
    const draft = this.values();
    if (!draft) return;
    const kept = draft.rule === this.left();
    const events = mode === 'rule' || kept ? draft.events : this.chosen().events;
    if (mode === 'rule') this.left.set(draft.rule);
    this.values.set({ ...draft, mode, events });
    this.refused.update((all) => without(all, 'events', 'rule'));
  }
  protected setSections(sections: readonly EditedSection[]) {
    this.values.update((values) => values && { ...values, sections });
    this.refused.update((all) => without(all, 'sections'));
  }
  protected setEmails(emails: CollectionEmails) {
    this.values.update((values) => values && { ...values, emails });
  }
  protected async sendTest() {
    const id = this.detail()?.row.id;
    if (!id || this.testing()) return;
    this.testing.set(true);
    try {
      await this.api.testEmail(id);
      this.messages().show('Test email sent to ' + this.session()?.me?.email);
    } catch (error) {
      const reason = error instanceof HttpErrorResponse ? error.error?.detail : null;
      this.messages().error(
        reason ?? 'Couldn’t send the test. Try again.',
        'Try again',
        () => void this.sendTest(),
      );
    } finally {
      this.testing.set(false);
    }
  }
  protected fixed(fields: string[]) {
    this.refused.update((all) => without(all, ...fields));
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
    // The latest saved draft goes live by itself at its time, so it may leave nothing out.
    if (this.detail()?.row.goesLiveAt && !this.ready()) return;
    return this.send();
  }
  /** Asks first, once nothing is missing. */
  protected askToPublish() {
    this.timeProblem.set('');
    if (this.ready()) this.asking.set(true);
  }
  /** Lists what is missing and goes there, or says that nothing is. */
  private ready() {
    this.publishing.set(true);
    this.refused.set({});
    if (!this.toFix().length) return true;
    this.focusAfterRender('.fix .alert');
    return false;
  }
  /** Publishes now, or at a time such as "2026-06-15T07:00" in Toronto. */
  protected publish(at: string | null) {
    this.timeProblem.set('');
    return this.send({ at });
  }
  protected chooseMore(index: number) {
    const { label, opens } = this.more()[index];
    if (opens) this.retiring.set(label === 'Unpublish' ? 'unpublish' : 'delete');
    else void this.withdraw('unschedule');
  }
  protected retire(action: 'unpublish' | 'delete') {
    return action === 'unpublish' ? this.withdraw(action) : this.remove();
  }
  private remove(): Promise<void> | undefined {
    const row = this.detail()?.row;
    const version = this.detail()?.version;
    if (!row || !version) return;
    return this.task.run(async () => {
      try {
        await this.api.remove(row.id, version);
      } catch (error) {
        this.retiring.set(null);
        this.explain(error, () => this.remove());
        return;
      }
      // Nothing is left to save, so leaving asks nothing.
      this.values.set(this.saved());
      await this.router.navigate(['/collections'], { info: { deleted: row.name } });
    });
  }
  /** Returns a collection to a draft. Anything typed stays. */
  private withdraw(action: 'unschedule' | 'unpublish') {
    const version = this.detail()?.version;
    if (!version) return;
    return this.task.run(async () => {
      try {
        const saved = await this.api.withdraw(this.id(), action, version);
        this.accept(saved, this.dirty());
        this.retiring.set(null);
        this.focusAfterRender('h1');
        this.messages().show(action === 'unpublish' ? 'Unpublished' : 'Schedule cancelled');
      } catch (error) {
        this.retiring.set(null);
        this.explain(error, () => this.withdraw(action));
      }
    });
  }
  /** Takes what the server now holds. */
  private accept(saved: CollectionDetail, keepTyped: boolean) {
    const typed = this.values();
    this.source.set(saved);
    if (keepTyped) this.values.set(typed);
  }
  private send(publish?: { at: string | null }) {
    const typed = this.values();
    const version = this.detail()?.version;
    if (!typed || !version) return;
    return this.task.run(async () => {
      try {
        const details = {
          version,
          name: typed.name.trim(),
          tagline: typed.tagline.trim(),
          intro: typed.intro.trim(),
          slug: typed.slug,
          hero: typed.hero && { ...typed.hero, alt: typed.hero.alt.trim() },
          mode: typed.mode,
          rule: typed.rule.trim(),
          restaurantIds: typed.restaurants.map((item) => item.id),
          eventIds: typed.mode === 'picked' ? typed.events.map((event) => event.id) : [],
          sections: typed.sections.map((section) => ({
            ...section,
            query: queryOf(section),
            event: undefined,
          })),
          emails: {
            ...typed.emails,
            headline: typed.emails.headline.trim(),
            intro: typed.emails.intro.trim(),
          },
        };
        const saved = publish
          ? await this.api.publish(this.id(), details, publish.at)
          : await this.api.save(this.id(), details);
        // Anything typed while the save travelled stays, as a new change.
        const typedSince = this.values() !== typed;
        this.accept(saved, typedSince);
        if (!typedSince) this.focusAfterRender('h1');
        this.asking.set(false);
        const { address, link, goesLiveAt } = described(saved.row);
        if (publish && goesLiveAt) this.messages().show('Scheduled for ' + scoreTime(goesLiveAt));
        else if (publish)
          this.messages().done('Published · ' + address, 'View page', () =>
            window.open(link, '_blank', 'noopener'),
          );
        else this.messages().show('Draft saved');
      } catch (error) {
        const problem = error instanceof HttpErrorResponse ? error.error : null;
        if (problem?.field === 'goesLiveAt') return this.timeProblem.set(problem.detail);
        // Anything else is shown on the page, so the question goes.
        this.asking.set(false);
        this.explain(error, () => (publish ? this.publish(publish.at) : this.save()));
      }
    });
  }
  private explain(error: unknown, again: () => unknown) {
    const problem = error instanceof HttpErrorResponse ? error.error : null;
    if (problem?.field) {
      this.refused.set({ [problem.field]: problem.detail });
      this.focusProblem();
    } else if (problem?.actor) {
      this.stale.set(`${problem.actor} changed this collection ${editedWhen(problem.at)}.`);
    } else {
      this.messages().error('Couldn’t save. Try again.', 'Try again', () => void again());
    }
  }
  private focusProblem() {
    this.goTo(Object.keys(this.refused())[0]);
  }
  /** Opens the tab and section that hold a field, then goes to it. An alert about events takes focus itself. */
  protected goTo(field: string) {
    this.tab.set(
      ['events', 'rule'].includes(field)
        ? 1
        : field === 'restaurants'
          ? 2
          : ['every', 'headline', 'mailIntro'].includes(field)
            ? 3
            : 0,
    );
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
    this.left.set(null);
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
