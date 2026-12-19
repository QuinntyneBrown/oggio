import {
  afterNextRender,
  Component,
  computed,
  effect,
  inject,
  Injector,
  resource,
  signal,
} from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  Button,
  Icon,
  PageHeading,
  Tabs,
  TagFilter,
  TagList,
  TextField,
  tagsInUse,
  tagsPass,
  type TagChoice,
} from '@oggio/components';
import type { PickedEvent } from './carousels-api';
import { compile, condition, QueryError } from './event-query';
import { EventSearch } from './event-search';
import { QueryField } from './query-field';
import type { QueryWords } from './query-words';
import { ItemTags } from './item-tags';
import { LoadState } from './load-state';
import { ManageTags } from './manage-tags';
import { TagCatalogue } from './tag-catalogue';
import { tagParams, tagsAsked } from './tag-address';
import { TagsApi, type TaggedItem, type TagKind } from './tags-api';

const kinds = [
  { kind: 'event', label: 'Event', plural: 'Events', icon: 'calendar' },
  { kind: 'restaurant', label: 'Restaurant', plural: 'Restaurants', icon: 'map-pin' },
  { kind: 'film', label: 'Film', plural: 'Films', icon: 'clapperboard' },
] as const;

/** The chosen tags as an expression in the picker language (L2-396). */
export function tagExpression({ must, not, match }: TagChoice) {
  const any = match === 'any' && must.length > 1;
  const needs = must.map((tag) => condition('tag', '=', tag)).join(any ? ' OR ' : ' AND ');
  const without = not.map((tag) => 'NOT ' + condition('tag', '=', tag));
  return [any && without.length ? '(' + needs + ')' : needs, ...without]
    .filter(Boolean)
    .join(' AND ');
}

/** Oggio Admin › Tags: find events, restaurants and films by the tags staff gave them (L2-395). */
@Component({
  selector: 'og-tags',
  imports: [
    Button,
    Icon,
    ItemTags,
    LoadState,
    PageHeading,
    ManageTags,
    QueryField,
    RouterLink,
    Tabs,
    TagFilter,
    TagList,
    TextField,
  ],
  templateUrl: './tags.html',
  styleUrl: './tags.scss',
})
export class Tags {
  private readonly api = inject(TagsApi);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly injector = inject(Injector);
  private readonly catalogue = inject(TagCatalogue);
  private readonly asked = this.route.snapshot.queryParamMap;
  protected readonly kinds = kinds;
  protected readonly tabs = [{ label: 'Find by tag' }, { label: 'Manage tags' }];
  /** "Find by tag" or "Manage tags", kept in the address as `tab=manage` (L2-398 criterion 1). */
  protected readonly tab = signal(this.asked.get('tab') === 'manage' ? 1 : 0);

  /** Every tagged item. The page narrows them on the device, so a change shows at once. */
  protected readonly source = resource({ loader: () => this.api.items([], [], 'all') });
  /** Tags changed here since the items were read, by kind and ID. */
  private readonly changed = signal<Record<string, string[]>>({});
  private readonly key = (item: TaggedItem) => item.kind + '/' + item.id;
  protected readonly editing = signal<string | null>(null);
  protected readonly items = computed(() =>
    (this.source.hasValue() ? this.source.value() : [])
      .map((item) => ({
        ...item,
        key: this.key(item),
        tags: this.changed()[this.key(item)] ?? item.tags,
      }))
      // An item that lost its last tag stays while its field is open.
      .filter((item) => item.tags.length || item.key === this.editing()),
  );
  protected readonly inUse = computed(() => tagsInUse(this.items().map((item) => item.tags)));

  /** The choice lives in the address, so a reload or a shared link shows the same results (criterion 9). */
  protected readonly choice = signal(tagsAsked(this.asked));
  protected readonly hidden = signal<readonly TagKind[]>(
    (this.asked.get('hide') ?? '')
      .split(',')
      .filter((kind): kind is TagKind => kinds.some((one) => one.kind === kind)),
  );
  protected readonly words = signal(this.asked.get('q') ?? '');
  /** The query being edited, or null while tags are chosen with chips. */
  protected readonly query = signal<string | null>(this.asked.get('query'));

  protected readonly expression = computed(() => tagExpression(this.choice()));
  private readonly read = computed(() => {
    const text = this.query();
    if (text === null) return { problem: '', error: null, passes: null };
    try {
      const { filter } = compile(text, 'events');
      return { problem: '', error: null, passes: filter };
    } catch (error) {
      return {
        problem: error instanceof Error ? error.message : 'Check the query.',
        error: error instanceof QueryError ? error : new QueryError('Check the query.', 0),
        passes: null,
      };
    }
  });
  /** The problem as the query field shows it, under the query and at its column. */
  protected readonly queryError = computed(() => this.read().error);
  /** The picker language's words, with the tags in use offered as values of `tag`. */
  protected readonly queryWords = computed<QueryWords>(() => {
    const words = new EventSearch().words([]);
    const tags = [...this.inUse().map((one) => JSON.stringify(one.tag)), 'null'];
    return { ...words, values: (field) => (field === 'tag' ? tags : words.values(field)) };
  });
  protected readonly problem = computed(() => this.read().problem);
  /** The items the tags or the query choose, before a kind is hidden or text narrows them. */
  private readonly chosen = computed(() => {
    const items = this.items();
    if (this.query() === null) return items.filter((item) => tagsPass(item.tags, this.choice()));
    const passes = this.read().passes;
    if (!passes) return [];
    // A restaurant or a film has only a title and tags here, so a test of any other fact leaves it out.
    const rows = items.map(
      (item) =>
        ({
          id: item.key,
          title: item.title,
          venue: '',
          score: null,
          facts: { tags: item.tags },
        }) as unknown as PickedEvent,
    );
    const found = new Set(passes(rows, () => false).map((row) => row.id));
    return items.filter((item) => found.has(item.key));
  });
  private readonly worded = computed(() => {
    const words = this.words().trim().toLowerCase();
    return this.chosen().filter(
      (item) =>
        item.title.toLowerCase().includes(words) ||
        item.tags.some((tag) => tag.toLowerCase().includes(words)),
    );
  });
  protected readonly counts = computed(() =>
    kinds.map((one) => ({
      ...one,
      on: !this.hidden().includes(one.kind),
      count: this.worded().filter((item) => item.kind === one.kind).length,
    })),
  );
  protected readonly results = computed(() =>
    this.worded().filter((item) => !this.hidden().includes(item.kind)),
  );
  protected readonly said = computed(() => {
    const count = this.results().length;
    const things = count + (count === 1 ? ' thing' : ' things');
    const { must, not, match } = this.choice();
    if (this.query() !== null || !must.length) return things;
    const quoted = must.map((tag) => '“' + tag + '”');
    const out = not.length
      ? ', leaving out ' + not.map((tag) => '“' + tag + '”').join(' and ')
      : '';
    if (must.length === 1) return things + ' tagged with ' + quoted[0] + out;
    return match === 'any'
      ? things + ' tagged with any of ' + quoted.join(' or ') + out
      : things + ' tagged with all of ' + quoted.join(' and ') + out;
  });
  /** Why nothing shows, in the words of criterion 6. */
  protected readonly nothing = computed(() => {
    if (this.problem()) return 'Fix the query to see results';
    if (this.chosen().length) return 'Nothing matches';
    if (this.query() !== null) return 'Nothing matches the query';
    const { must, match } = this.choice();
    if (must.length < 2) return 'Nothing has those tags';
    return match === 'any' ? 'Nothing has any of those tags' : 'Nothing has all of those tags';
  });
  protected readonly canMatchAny = computed(
    () =>
      this.query() === null &&
      !this.chosen().length &&
      this.choice().must.length > 1 &&
      this.choice().match === 'all',
  );

  constructor() {
    effect(() => {
      const queryParams = {
        ...tagParams(this.choice()),
        hide: this.hidden().join(',') || null,
        q: this.words().trim() || null,
        query: this.query(),
        tab: this.tab() === 1 ? 'manage' : null,
      };
      void this.router.navigate([], { relativeTo: this.route, queryParams, replaceUrl: true });
    });
  }

  protected choose(tab: number) {
    // Counts may have changed on Find by tag, so Manage tags reads them again.
    if (tab === 1) void this.catalogue.reload();
    this.tab.set(tab);
  }
  /** A tag chosen on Manage tags: Find by tag shows what carries it (L2-398 criterion 4). */
  protected findTag(tag: string) {
    this.query.set(null);
    this.choice.set({ must: [tag], not: [], match: 'all' });
    this.tab.set(0);
  }

  protected link(item: TaggedItem) {
    return item.kind === 'event'
      ? ['/events', item.id, 'details']
      : item.kind === 'restaurant'
        ? ['/restaurants', item.id]
        : ['/jobs', 'films'];
  }
  protected label(kind: TagKind) {
    return kinds.find((one) => one.kind === kind)!;
  }
  protected toggle(kind: TagKind) {
    this.hidden.update((off) =>
      off.includes(kind) ? off.filter((one) => one !== kind) : [...off, kind],
    );
  }
  protected matchAny() {
    this.choice.update((choice) => ({ ...choice, match: 'any' }));
  }
  protected asQuery() {
    this.query.set(this.expression());
  }
  protected retag(key: string, tags: string[]) {
    this.changed.update((all) => ({ ...all, [key]: tags }));
  }
  protected edit(key: string, row: HTMLElement) {
    this.editing.set(key);
    afterNextRender(() => row.querySelector<HTMLElement>('[role="combobox"]')?.focus(), {
      injector: this.injector,
    });
  }
  protected done(row: HTMLElement) {
    this.editing.set(null);
    afterNextRender(() => row.querySelector<HTMLElement>('.retag')?.focus(), {
      injector: this.injector,
    });
  }
}
