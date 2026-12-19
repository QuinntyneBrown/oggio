import { resolve } from 'node:path';
import type { Page, Route } from '@playwright/test';
import type {
  CarouselDraft,
  CarouselDetail,
  PickedEvent,
  SuggestedCarousel,
} from '../../projects/admin/src/app/carousels-api';
import { CollectionServer } from './admin-collections';
import type { DetailsPage } from '../../projects/admin/src/app/details-model';
import type {
  Admin,
  AdminEvent,
  Catalogue,
  EventImage,
  ListedScore,
  ScorePage,
  Session,
} from '../../projects/admin/src/app/models';

type StoredDetails = Pick<DetailsPage, 'version' | 'changedBy' | 'changedAt' | 'details'>;
const nothingAdded: StoredDetails = { version: '', changedBy: null, changedAt: null, details: {} };

export const photos = resolve('../docs/mocks/assets/admin');

function photo(id: string, alt = ''): EventImage {
  return {
    id,
    src: '/api/admin/photos/' + id,
    alt,
    size: '280 KB',
    dims: '1280 × 800',
    uploadedBy: 'Priya Shah',
    uploadedAt: '11 Jun',
  };
}

function catalogue(): Catalogue {
  const event: AdminEvent = {
    id: 'seashore',
    title: 'Seashore safari',
    venue: 'Hove Lagoon',
    organiser: 'Sea Life Trust',
    day: 'Sat',
    date: '13 Jun',
    isoDate: '2026-06-13',
    time: '10:00 AM – 11:00 AM',
    cost: 'Free',
    published: true,
    coverId: 's1',
    images: [
      photo('s1', 'Family at the rock pools'),
      photo('s2', 'Child holding a crab'),
      photo('s3'),
    ],
  };
  return {
    defaultId: event.id,
    events: [
      event,
      {
        ...event,
        id: 'print',
        title: 'Family print workshop',
        venue: 'Hove Museum',
        organiser: 'Brighton Museums',
        coverId: 'p1',
        images: [photo('p1', 'Children printing with paint')],
      },
      {
        ...event,
        id: 'lanterns',
        title: 'Lantern parade',
        venue: 'Hove Park',
        organiser: 'Arts Club',
        coverId: null,
        images: [],
      },
      {
        ...event,
        id: 'story',
        title: 'Storytime',
        venue: 'Jubilee Library',
        organiser: 'Libraries',
        published: false,
        coverId: 'l1',
        images: [photo('l1', 'Storytelling circle')],
      },
      {
        ...event,
        id: 'farm',
        title: 'Feeding time',
        venue: 'City farm',
        organiser: 'Friends of the farm',
        coverId: 'f1',
        images: [photo('f1')],
      },
    ],
  };
}

/** Mutable data is per browser context. Every write must use the admin header. */
export interface PastUpload {
  id: string;
  fileName: string;
  length: number;
  by: string | null;
  at: string;
  status: 'Uploading' | 'Checked' | 'Cancelled';
  rows: number | null;
}

export class AdminServer {
  readonly members: Admin[] = [
    {
      id: 'a1',
      role: 'Owner',
      name: 'Priya Shah',
      email: 'priya@example.org',
      initials: 'PS',
      lastSeen: 'Now',
    },
    {
      id: 'a2',
      role: 'Editor',
      name: 'Tom Okafor',
      email: 'tom@example.org',
      initials: 'TO',
      lastSeen: 'Yesterday',
    },
  ];
  readonly session: Session = { me: this.members[0], configured: true, emailInvites: true };
  googleAccount = this.members[0];
  /** What was asked of Nano Banana: each prompt, and each instruction with the option it changes. */
  readonly generations: {
    kind?: string;
    prompt?: string;
    count?: number;
    id?: string;
    instruction?: string;
  }[] = [];
  /** The pictures the next generation returns. One or two, as the model sends them. */
  generated = [
    { id: 'g1', src: '/api/admin/photos/g1', alt: 'Families carrying paper lanterns at dusk' },
    { id: 'g2', src: '/api/admin/photos/g2', alt: '' },
  ];
  readonly data = catalogue();
  readonly drafts: CarouselDetail[] = [];
  /** Collections are off until a test sets `session.collections`. */
  readonly collections = new CollectionServer();
  /** The restaurants of Admin › Restaurants (L2-387). */
  restaurants: {
    id: string;
    slug: string;
    name: string;
    cuisine: string;
    area: string;
    priceRange: number | null;
    status: string;
    updatedAt: string;
    address?: string;
    familyDetails?: string[];
    photos?: number;
    cover?: string | null;
  }[] = [];
  /** Staff's tags by kind and item ID, such as `restaurant/1` (L2-392). */
  tags: Record<string, string[]> = {};
  /** Each tag's colour and meaning, by key (L2-400). A tag with none is Sand. */
  tagStyles: Record<string, { colour: string; meaning: string }> = {};
  /** Who first added each tag and when, by key (L2-398). Unlisted tags were added by Priya Shah on 2 May. */
  tagAdded: Record<string, { by: string; at: string }> = {};
  /** Each rename, delete and style a page sent (L2-399, L2-400). */
  tagChanges: { change: 'rename' | 'delete' | 'styles'; body: Record<string, string> }[] = [];
  /** The next change to a tag fails. */
  tagChangeFail = false;
  /** Each list of tags a page saved, with the item it was for. */
  tagsSent: { item: string; tags: string[] }[] = [];
  /** The next save of tags fails. */
  tagsFail = false;
  /** The films a tag can be put on, by number, for the Tags page (L2-395). */
  filmTitles: Record<string, string> = { 4: 'Fox', 5: 'The Kite Makers' };
  /** Reading the tagged items fails until this is false. */
  tagItemsFail = false;
  /** Hold the tagged items back, to show the loading state. */
  tagItemsHeld: Promise<void> | null = null;
  /** Every tagged item as the Tags page lists it: events, then restaurants, then films. */
  taggedItems() {
    const of = (kind: string, id: string) => this.tags[kind + '/' + id] ?? [];
    return [
      ...this.data.events.map((event) => ({
        kind: 'event',
        id: event.id,
        title: event.title,
        line: `${event.day} ${event.date} · ${event.venue}`,
        picture: null,
        tags: of('event', event.id),
      })),
      ...this.restaurants.map((row) => ({
        kind: 'restaurant',
        id: row.id,
        title: row.name,
        line: `${row.cuisine} · ${row.area}`,
        picture: null,
        tags: of('restaurant', row.id),
      })),
      ...Object.entries(this.filmTitles).map(([id, title]) => ({
        kind: 'film',
        id,
        title,
        line: 'G · 1h 28m',
        picture: null,
        tags: of('film', id),
      })),
    ].filter((item) => item.tags.length);
  }
  /** Every tag in use, most used first and then by name, as the server lists them. */
  tagsInUse() {
    const counts = new Map<
      string,
      {
        tag: string;
        events: number;
        restaurants: number;
        films: number;
        total: number;
        colour: string;
        meaning: string;
        addedBy: string;
        addedAt: string;
      }
    >();
    for (const [item, tags] of Object.entries(this.tags))
      for (const tag of tags) {
        const key = tag.toLowerCase();
        const style = this.tagStyles[key] ?? { colour: 'sand', meaning: '' };
        const count = counts.get(key) ?? {
          tag,
          events: 0,
          restaurants: 0,
          films: 0,
          total: 0,
          ...style,
          addedBy: this.tagAdded[key]?.by ?? 'Priya Shah',
          addedAt: this.tagAdded[key]?.at ?? '2026-05-02T09:00:00Z',
        };
        count[(item.split('/')[0] + 's') as 'events' | 'restaurants' | 'films']++;
        count.total++;
        counts.set(key, count);
      }
    return [...counts.values()].sort((a, b) => b.total - a.total || a.tag.localeCompare(b.tag));
  }
  /** The pictures each restaurant holds, by id, and every change sent to them (L2-374). */
  readonly restaurantPhotos = new Map<
    string,
    { id: string; src: string; alt: string; cover: boolean; generated: boolean }[]
  >();
  readonly photoChanges: { id: string; change: unknown }[] = [];
  /** The counts sent for restaurants in feeds (L2-389). */
  restaurantFeed: number[] = [];
  /** What the restaurant form last sent (L2-388). */
  restaurantSent: Record<string, unknown>[] = [];
  /** The order and statuses version the carousel list was last read at. */
  listVersion = 0;
  private removed?: { item: CarouselDetail; index: number };
  /** Carousels the AI proposed. None reaches the list of carousels until an admin saves it. */
  readonly suggestions: SuggestedCarousel[] = [];
  /** What the next Suggest carousels requests add, oldest first. With none left nothing is new. */
  readonly proposals: SuggestedCarousel[][] = [];
  /** False when the model is switched off by configuration. */
  aiAvailable = true;
  private dismissed?: { item: SuggestedCarousel; index: number };
  /** The events the next event suggestion requests answer with. */
  matches: string[] = [];
  readonly matchRequests: { title: string; note: string; exclude: string[] }[] = [];
  readonly scores = new Map<string, ScorePage>();
  readonly decisions: { decision: string; number?: number; reason?: string }[] = [];
  /** What the next re-scores answer, oldest first. With none left the score does not change. */
  readonly rescores: { outcome: 'unchanged' | 'scored' | 'held'; page: ScorePage }[] = [];
  readonly requests: string[] = [];
  /** Optional details by event (L2-303). An event with none has nothing added yet. */
  readonly details = new Map<string, StoredDetails>();
  /** What each save of details sent, oldest first. */
  readonly detailSaves: Record<string, unknown>[] = [];
  /** Field problems the next save of details is refused with. */
  detailProblems: Record<string, string[]> | null = null;
  /** Uploaded event files. `rows` and `note` answer the next check. */
  readonly imports = {
    received: 0,
    length: 0,
    cancelled: 0,
    rows: 3 as number | null,
    note: null as string | null,
    /** Every upload, newest first. The server pages and searches them. */
    history: [] as PastUpload[],
    broken: false,
  };
  readonly errors: string[] = [];
  private readonly uploads = new Map<string, File>();
  private previous?: AdminEvent;
  private readonly rejected: string[] = [];

  constructor(private readonly page: Page) {}

  // A navigation ending in HTTP 204 leaves the sign-in page waiting for a provider.
  async deferGoogle() {
    await this.page.route('**/api/admin/google', (route) => route.fulfill({ status: 204 }), {
      times: 1,
    });
  }

  /** Queue Google accounts that are not on the admin list. Later attempts use `googleAccount`. */
  rejectGoogle(...emails: string[]) {
    this.rejected.push(...emails);
  }

  /** Admin data requested so far. Session, sign-in and sign-out calls carry none. */
  get privateRequests() {
    return this.requests.filter((request) =>
      /\/api\/admin\/(events|admins|photos|home|carousels|collections)\b/.test(request),
    );
  }

  /** Keep the family app's own requests away from this admin server. */
  async stubFamilySite() {
    await this.page.route('http://127.0.0.1:4782/api/**', (route) =>
      route.fulfill({ status: 503 }),
    );
  }

  get uploadedFileNames() {
    return Array.from(this.uploads.values(), (file) => file.name);
  }

  async failNext(endpoint: string, status = 503, detail = '') {
    await this.page.route(
      '**/api/admin/' + endpoint,
      (route) => route.fulfill({ status, json: { detail } }),
      { times: 1 },
    );
  }

  async hold(endpoint: string) {
    let release!: () => void;
    const wait = new Promise<void>((done) => {
      release = done;
    });
    await this.page.route(
      '**/api/admin/' + endpoint,
      async (route) => {
        await wait;
        await route.fallback();
      },
      { times: 1 },
    );
    return release;
  }

  private ready(ids: string[]) {
    return this.collections.rows.some((row) => ids.includes(row.id) && row.status !== 'draft');
  }
  private carouselList() {
    return {
      version: this.listVersion,
      rows: this.drafts.map(({ id, draft, status }) => ({
        id,
        ...draft,
        status,
        eventCount: draft.eventIds.length,
        toReview: this.drafts.find((item) => item.id === id)!.waiting.length,
        collections: draft.collections?.length,
        issue:
          draft.kind === 'editorial' && draft.eventIds.length < 3
            ? 'Needs 3 events'
            : draft.kind === 'collections' && !this.ready(draft.collections!)
              ? 'Needs a collection'
              : draft.kind === 'tags' && !this.carrying(draft.tags!, 'any').length
                ? 'Needs a tag'
                : null,
      })),
    };
  }

  /** The tagged items that carry any or all of these tags, whatever their letter case. */
  private carrying(tags: readonly string[], match: 'any' | 'all') {
    const wanted = tags.map((tag) => tag.toLowerCase());
    return this.taggedItems().filter((item) => {
      const has = (tag: string) => item.tags.some((one) => one.toLowerCase() === tag);
      return wanted.length > 0 && (match === 'all' ? wanted.every(has) : wanted.some(has));
    });
  }

  /** What a carousel from tags or from a query shows: one of each kind in turn (L2-414). */
  private mixed(draft: CarouselDraft) {
    const shows = draft.shows ?? [];
    const published = this.data.events.filter((event) => event.published);
    const found =
      draft.kind === 'tags'
        ? this.carrying(draft.tags ?? [], draft.match ?? 'any').filter(
            (item) => item.kind !== 'event' || published.some((event) => event.id === item.id),
          )
        : [
            ...published.map((event) => ({
              kind: 'event',
              id: event.id,
              title: event.title,
              line: `${event.day} ${event.date} · ${event.venue}`,
              picture: null,
            })),
            ...Object.entries(this.filmTitles).map(([id, title]) => ({
              kind: 'film',
              id,
              title,
              line: 'G · 1h 28m',
              picture: null,
            })),
            ...this.restaurants.map((row) => ({
              kind: 'restaurant',
              id: row.id,
              title: row.name,
              line: `${row.cuisine} · ${row.area}`,
              picture: null,
            })),
          ];
    const lists = (['event', 'film', 'restaurant'] as const)
      .filter((kind) => shows.includes(`${kind}s` as 'events'))
      .map((kind) => found.filter((item) => item.kind === kind));
    const items: { kind: string; id: string; title: string; line: string; picture: null }[] = [];
    for (let turn = 0; lists.some((list) => list[turn]); turn++)
      for (const list of lists) if (list[turn]) items.push(list[turn]);
    const shown = items
      .slice(0, draft.limit ?? 20)
      .map(({ kind, id, title, line, picture }) => ({ kind, id, title, line, picture }));
    const count = (kind: string, one: string, many: string) => {
      const n = shown.filter((item) => item.kind === kind).length;
      return n ? `${n} ${n === 1 ? one : many}` : '';
    };
    const parts = [
      count('event', 'event', 'events'),
      count('film', 'film', 'films'),
      count('restaurant', 'restaurant', 'restaurants'),
    ].filter(Boolean);
    const said =
      parts.length > 1 ? parts.slice(0, -1).join(', ') + ' and ' + parts.at(-1) : parts[0];
    const empty =
      draft.kind === 'tags'
        ? 'Choose a tag to see the carousel.'
        : 'Enter a query to see the carousel.';
    const coverage = !said
      ? draft.kind === 'tags' && draft.tags?.length
        ? 'Nothing carries these tags.'
        : empty
      : draft.kind === 'tags'
        ? `${said} carry these tags.`
        : `${said} match.`;
    const events = shown
      .filter((item) => item.kind === 'event')
      .map((item) => this.card(published.find((event) => event.id === item.id)!));
    return { title: draft.title, note: draft.note, coverage, events, items: shown };
  }

  /** Publish, pause, reorder, delete and restore. Returns false for any other request. */
  private carouselAction(route: Route, id: string | undefined, action: string | undefined) {
    const method = route.request().method();
    const index = this.drafts.findIndex((item) => item.id === id);
    if (action === 'publish' || action === 'resume')
      (this.drafts[index] as { status: string }).status = 'live';
    else if (action === 'pause') (this.drafts[index] as { status: string }).status = 'paused';
    else if (action === 'restore') {
      this.drafts.splice(this.removed!.index, 0, this.removed!.item);
    } else if (method === 'DELETE') {
      this.removed = { item: this.drafts.splice(index, 1)[0], index };
    } else if (method === 'PUT' && id === 'order') {
      const ids: string[] = route.request().postDataJSON().ids;
      this.drafts.sort((a, b) => ids.indexOf(a.id) - ids.indexOf(b.id));
    } else return false;
    this.listVersion++;
    return route.fulfill({ json: this.carouselList() }).then(() => true);
  }

  sample = false;
  departed = false;
  private skatingId?: string;

  // The later event comes first in the catalogue to catch incorrect ordering.
  swimAndSkate() {
    this.sample = true;
    const [skate, swim] = this.data.events;
    this.skatingId = skate.id;
    Object.assign(skate, {
      title: 'Family skating',
      time: '5:30 PM',
      venue: 'Maple Arena, Toronto',
    });
    Object.assign(swim, { title: 'Family swim', time: '5:00 PM', venue: 'Birch Pool, Toronto' });
  }

  /** `from` is the postal code drives start at. Only the swim is within an hour of one. */
  private card(event: AdminEvent, from?: string | null): PickedEvent {
    const skate = event.id === this.skatingId;
    const swim = event === this.data.events[1];
    return {
      id: event.id,
      title: event.title,
      facts: this.sample
        ? {
            organiser: event.organiser,
            date: event.isoDate,
            startTime: skate ? '17:30' : this.skatingId && swim ? '17:00' : '16:30',
            city: 'Toronto',
            distance: 4,
            driveMinutes: !from ? 20 : swim ? 45 : 90,
            minAge: 1,
            maxAge: 12,
            activity: [skate ? 'Skating' : 'Swimming'],
            category: 'Sport',
            price: 0,
            verified: true,
            reason: !this.departed && (swim || skate) ? null : 'Leave by 4:10 PM.',
            checkedAt: '2026-06-13 16:15',
          }
        : undefined,
      day: event.day + ' ' + event.date,
      time: event.time,
      cost: event.cost,
      venue: event.venue,
      score: null,
      photo: event.images.find((image) => image.id === event.coverId)?.src ?? null,
    };
  }

  /** A waiting suggestion made of published fixture events. */
  suggestion(title: string, eventIds: string[], note = '', size: 'standard' | 'wide' = 'standard') {
    const events = eventIds.map((id) => this.data.events.find((event) => event.id === id)!);
    return {
      id: crypto.randomUUID(),
      title,
      note,
      size,
      reason: `${events.length} events share this theme over the next two weekends.`,
      events: events.map((event) => this.card(event)),
      reasons: Object.fromEntries(events.map((event) => [event.id, event.title + ' fits.'])),
    } satisfies SuggestedCarousel;
  }

  /** A published fixture event as the model would propose it. */
  match(id: string) {
    const event = this.data.events.find((item) => item.id === id)!;
    return { event: this.card(event), reason: event.title + ' fits.' };
  }

  /** A saved hand-picked carousel. */
  carousel(title: string, eventIds: string[], extra: Partial<CarouselDetail> = {}) {
    const events = eventIds.map((id) => this.match(id).event);
    const detail: CarouselDetail = {
      id: crypto.randomUUID(),
      slug: 'local',
      status: 'live',
      draft: {
        kind: 'editorial',
        size: 'standard',
        title,
        note: '',
        showFrom: null,
        showUntil: null,
        rule: null,
        signal: null,
        eventIds,
        version: 1,
        topUp: 'approve',
      },
      events,
      history: [{ summary: 'Draft created', actor: 'Priya Shah', at: new Date().toISOString() }],
      waiting: [],
      addedByAi: {},
      ...extra,
    };
    this.drafts.push(detail);
    return detail;
  }

  private suggestionList() {
    return { suggestions: this.suggestions, available: this.aiAvailable, upcoming: 9 };
  }

  private suggested(route: Route, id: string | undefined, action: string | undefined) {
    const request = route.request();
    const json = (value: unknown) => route.fulfill({ json: value });
    const index = this.suggestions.findIndex((item) => item.id === id);
    if (request.method() === 'GET') {
      if (!id) return json(this.suggestionList());
      return index < 0 ? route.fulfill({ status: 404 }) : json(this.suggestions[index]);
    }
    if (!id) {
      if (!this.aiAvailable) return route.fulfill({ status: 503 });
      const added = this.proposals.shift() ?? [];
      this.suggestions.push(...added);
      return json({ added: added.length, list: this.suggestionList() });
    }
    if (action === 'restore') {
      this.suggestions.splice(this.dismissed!.index, 0, this.dismissed!.item);
      return json(this.suggestionList());
    }
    if (index < 0) return route.fulfill({ status: 404 });
    const [item] = this.suggestions.splice(index, 1);
    if (action === 'dismiss') {
      this.dismissed = { item, index };
      return json(this.suggestionList());
    }
    // Accept: the edited draft becomes an ordinary carousel.
    const draft: CarouselDraft = request.postDataJSON();
    const published = this.data.events.filter((event) => event.published);
    const detail = {
      id: crypto.randomUUID(),
      slug: 'local',
      status: 'draft' as const,
      draft: { ...draft, version: 1 },
      events: draft.eventIds.map((key) => this.card(published.find((e) => e.id === key)!)),
      history: [
        {
          summary: 'Started from an AI suggestion',
          actor: this.session.me!.name,
          at: new Date().toISOString(),
        },
      ],
      waiting: [],
      addedByAi: {},
    };
    this.drafts.push(detail);
    this.listVersion++;
    return route.fulfill({ status: 201, json: detail });
  }

  private carousels(
    route: Route,
    id: string | undefined,
    action: string | undefined,
    verb?: string,
  ) {
    const request = route.request();
    const json = (value: unknown) => route.fulfill({ json: value });
    if (id === 'suggestions') return this.suggested(route, action, verb);
    if (id === 'event-suggestions') {
      const body: AdminServer['matchRequests'][number] = request.postDataJSON();
      this.matchRequests.push(body);
      if (!this.aiAvailable || !this.matches.length) return route.fulfill({ status: 503 });
      const found = this.matches.filter((key) => !body.exclude.includes(key));
      return json(found.map((key) => this.match(key)));
    }
    const events = this.data.events.filter((event) => event.published);
    const pick = (event: AdminEvent) => this.card(event);
    const existing = this.drafts.find((item) => item.id === id);
    if (request.method() === 'GET') {
      if (id === 'events') {
        const asked = new URL(request.url()).searchParams;
        const q = asked.get('q')?.toLowerCase() ?? '';
        const from = asked.get('from');
        if (from?.startsWith('Z')) return route.fulfill({ status: 400 });
        return json(
          events
            .filter((e) =>
              [e.title, e.venue, e.organiser].some((field) => field.toLowerCase().includes(q)),
            )
            .map((e) => this.card(e, from)),
        );
      }
      if (id) return existing ? json(existing) : route.fulfill({ status: 404 });
      return json(this.carouselList());
    }
    if (action === 'top-ups' && existing) {
      const skipped: string[] = request.postDataJSON().eventIds;
      existing.waiting = existing.waiting.filter((match) => !skipped.includes(match.event.id));
      return json(existing);
    }
    const acted = this.carouselAction(route, id, action);
    if (acted) return acted;
    const draft: CarouselDraft = request.postDataJSON();
    const chosen = draft.eventIds.map((key) => pick(events.find((e) => e.id === key)!));
    if (id === 'preview' && draft.kind === 'collections') {
      // Each chosen collection gives every event in turn. How they combine is the server's own work.
      const names = this.collections.rows
        .filter((row) => draft.collections!.includes(row.id))
        .map((row) => row.name);
      const shown = names.length ? events.slice(0, draft.limit).map(pick) : [];
      return json({
        title: draft.title,
        note: draft.note,
        coverage: names.length
          ? 'Fictional Toronto household · ages 5 and 8 · 30 min drive.'
          : 'Choose a collection to see the carousel.',
        events: shown,
        from: Object.fromEntries(shown.map((event, n) => [event.id, names[n % names.length]])),
      });
    }
    if (id === 'preview' && (draft.kind === 'tags' || draft.kind === 'query'))
      return json(this.mixed(draft));
    if (id === 'preview')
      return json({
        title: draft.title,
        note: draft.note,
        sample: this.sample
          ? {
              count: chosen.filter((e) => !e.facts?.reason).length,
              total: chosen.length,
              checkedAt: '2026-06-13 16:15',
              outsideDates: false,
            }
          : undefined,
        coverage: draft.kind === 'personal' ? 'Sample family' : 'Upcoming events',
        events: draft.kind === 'editorial' ? chosen : events.map(pick),
      });
    if (id && !existing) return route.fulfill({ status: 404 });
    const detail = {
      id: id ?? crypto.randomUUID(),
      slug: 'local',
      status: existing?.status ?? ('draft' as const),
      draft: { ...draft, version: draft.version + 1 },
      events: chosen,
      history: [
        {
          summary: existing ? 'Title' : 'Draft created',
          actor: this.session.me!.name,
          at: new Date().toISOString(),
        },
        ...(existing?.history ?? []),
      ],
      waiting: (existing?.waiting ?? []).filter(
        (match) => !draft.eventIds.includes(match.event.id),
      ),
      addedByAi: existing?.addedByAi ?? {},
    };
    if (existing) Object.assign(existing, detail);
    else this.drafts.push(detail);
    this.listVersion++;
    return route.fulfill({ status: existing ? 200 : 201, json: detail });
  }

  private upload(route: Route, path: string) {
    const request = route.request();
    const [run, step] = path.split('/').slice(5);
    const state = this.imports;
    const reply = (status: string, extra: object = {}) =>
      route.fulfill({
        json: { id: 'r1', status, received: state.received, rows: null, note: null, ...extra },
      });
    if (!run) {
      const { requestId, length } = request.postDataJSON();
      // The same reservation resolves the same attempt, with what it has already received.
      if (requestId !== this.reserved) Object.assign(state, { received: 0, length });
      this.reserved = requestId;
      return reply('Uploading');
    }
    if (step === 'parts') {
      state.received += request.postDataBuffer()?.length ?? 0;
      return reply('Uploading');
    }
    if (step === 'cancel') {
      state.cancelled++;
      return reply('Cancelled');
    }
    return reply('Checked', { rows: state.rows, note: state.note });
  }
  private reserved = '';
  private pastUploads(route: Route) {
    if (this.imports.broken) return route.fulfill({ status: 503 });
    const query = new URL(route.request().url()).searchParams;
    const words = (query.get('q') ?? '').trim().toLowerCase();
    const states = { accepted: 'Checked', cancelled: 'Cancelled', unfinished: 'Uploading' };
    const status = states[query.get('status') as keyof typeof states];
    const found = this.imports.history.filter(
      (item) =>
        (!status || item.status === status) &&
        `${item.fileName}\n${item.by}`.toLowerCase().includes(words),
    );
    const number = Number(query.get('page') ?? 1);
    const items = found.slice(number * 6 - 6, number * 6);
    return route.fulfill({ json: { total: found.length, number, items } });
  }

  async route(route: Route) {
    const request = route.request();
    const method = request.method();
    const path = new URL(request.url()).pathname;
    this.requests.push(method + ' ' + path);
    const json = (value: unknown) => route.fulfill({ json: value });
    const live = this.data.events.find((event) => event.id === this.data.defaultId);
    if (method === 'GET' && path === '/api/home-pick') {
      const cover = live?.images.find((image) => image.id === live.coverId);
      return live && cover
        ? json({
            title: live.title,
            when: live.time,
            date: live.isoDate,
            location: live.venue,
            cost: live.cost,
            image: '/api/home-pick/photo/' + cover.id,
            alt: cover.alt,
          })
        : route.fulfill({ status: 204 });
    }
    const asset = /^\/api\/(?:admin\/photos|home-pick\/photo)\/([a-z]\d|upload\d+)$/.exec(path);
    // A generated picture is drawn from a photo of the mocks.
    const made = /^g(\d)$/.exec(asset?.[1] ?? '');
    if (method === 'GET' && made)
      return route.fulfill({ path: resolve(photos, 's' + made[1] + '.jpg') });
    if (method === 'GET' && asset) {
      const file = this.uploads.get(asset[1]);
      if (file)
        return route.fulfill({
          body: Buffer.from(await file.arrayBuffer()),
          contentType: file.type,
        });
      if (asset[1].startsWith('upload')) return this.unexpected(route);
      return route.fulfill({ path: resolve(photos, asset[1] + '.jpg') });
    }
    if (!path.startsWith('/api/admin/')) return this.unexpected(route);
    const [, , , resource, id, action, imageId, change] = path.split('/');
    if (method === 'GET' && resource === 'session') {
      // The server reports a denied address once, then clears it.
      const status = { ...this.session };
      delete this.session.deniedEmail;
      return json(status);
    }
    if (method === 'GET' && resource === 'google') {
      const denied = this.rejected.shift();
      if (denied) {
        Object.assign(this.session, { me: null, deniedEmail: denied });
        return route.fulfill({ status: 302, headers: { Location: '/sign-in?state=denied' } });
      }
      this.session.me = this.googleAccount;
      return route.fulfill({ status: 302, headers: { Location: '/events' } });
    }
    if (!this.session.me) return route.fulfill({ status: 401 });
    if (method !== 'GET' && request.headers()['x-oggio-admin'] !== '1')
      return this.unexpected(route);
    if (resource === 'tags') {
      if (method === 'GET' && !id) return json({ tags: this.tagsInUse() });
      if (method === 'GET' && id === 'items') {
        await this.tagItemsHeld;
        if (this.tagItemsFail) return route.fulfill({ status: 503 });
        return json({ items: this.taggedItems() });
      }
      if (id === 'rename' || id === 'delete' || id === 'styles') {
        const body = request.postDataJSON() as Record<string, string>;
        if (this.tagChangeFail) {
          this.tagChangeFail = false;
          return route.fulfill({ status: 500 });
        }
        const named = id === 'rename' ? body['from'] : body['tag'];
        const key = named.toLowerCase();
        const inUse = this.tagsInUse();
        if (!inUse.some((one) => one.tag.toLowerCase() === key))
          return route.fulfill({
            status: 404,
            json: { problems: [`Nobody uses “${named}” any more.`] },
          });
        this.tagChanges.push({ change: id, body });
        if (id === 'styles')
          this.tagStyles[key] = { colour: body['colour'], meaning: body['meaning'] };
        else {
          const to = id === 'rename' ? body['to'].trim() : '';
          const target = inUse.find((one) => one.tag.toLowerCase() === to.toLowerCase());
          const label = target && target.tag.toLowerCase() !== key ? target.tag : to;
          for (const [item, tags] of Object.entries(this.tags)) {
            const next = tags.flatMap((tag) =>
              tag.toLowerCase() === key ? (to ? [label] : []) : [tag],
            );
            this.tags[item] = next.filter(
              (tag, i) => next.findIndex((one) => one.toLowerCase() === tag.toLowerCase()) === i,
            );
          }
          const style = this.tagStyles[key];
          delete this.tagStyles[key];
          if (style && to && !target) this.tagStyles[to.toLowerCase()] = style;
        }
        return json({ tags: this.tagsInUse() });
      }
      const item = id + '/' + action;
      if (method === 'GET') return json({ tags: this.tags[item] ?? [] });
      if (method !== 'PUT') return this.unexpected(route);
      const sent = (request.postDataJSON() as { tags: string[] }).tags;
      if (this.tagsFail) {
        this.tagsFail = false;
        return route.fulfill({ status: 500 });
      }
      this.tagsSent.push({ item, tags: sent });
      // A tag already in use keeps the spelling first stored.
      const known = this.tagsInUse();
      this.tags[item] = sent.map(
        (tag) => known.find((one) => one.tag.toLowerCase() === tag.toLowerCase())?.tag ?? tag,
      );
      return json({ tags: this.tags[item] });
    }
    if (resource === 'restaurants' && id === 'listed') {
      const asked = new URL(request.url()).searchParams;
      const same = (a: string, b: string | null) =>
        a.trim().toLowerCase() === (b ?? '').trim().toLowerCase();
      const found = this.restaurants.find(
        (item) =>
          item.id !== asked.get('except') &&
          same(item.name, asked.get('name')) &&
          same(item.address ?? '', asked.get('address')),
      );
      return json({ restaurant: found ?? null });
    }
    if (resource === 'restaurants' && id === 'feed') {
      if (method === 'PUT') {
        const sent = request.postDataJSON() as { count: number };
        this.restaurantFeed.push(sent.count);
        return json({ count: sent.count, most: 6 });
      }
      return json({ count: this.restaurantFeed.at(-1) ?? 0, most: 6 });
    }
    if (resource === 'restaurants') {
      if (method === 'GET' && !id)
        return json({
          restaurants: this.restaurants.map((row) => ({
            ...row,
            tags: this.tags['restaurant/' + row.id] ?? [],
          })),
        });
      if (method === 'POST' && !id) {
        const sent = request.postDataJSON() as Record<string, unknown>;
        this.restaurantSent.push(sent);
        const made = {
          ...sent,
          id: 'new-' + (this.restaurants.length + 1),
          slug: 'made',
          status: 'draft',
          updatedAt: '2026-12-18T09:00:00Z',
        };
        this.restaurants.push(made as (typeof this.restaurants)[number]);
        return json(made);
      }
      const row = this.restaurants.find((item) => item.id === id);
      if (!row) return route.fulfill({ status: 404 });
      if (action === 'photos') {
        const held = this.restaurantPhotos.get(row.id) ?? [];
        const view = () => json({ ...row, photos: held });
        if (method === 'POST') {
          const made = imageId === 'generated';
          held.push({
            id: 'p' + (held.length + 1),
            src: '/api/admin/photos/p' + (held.length + 1),
            alt: '',
            cover: held.length === 0,
            generated: made,
          });
        } else if (method === 'PUT') {
          const sent = request.postDataJSON() as { alt?: string; cover?: boolean };
          this.photoChanges.push({ id: imageId, change: sent });
          for (const photo of held) {
            if (photo.id === imageId && sent.alt !== undefined) photo.alt = sent.alt;
            if (sent.cover) photo.cover = photo.id === imageId;
          }
        } else if (method === 'DELETE') {
          held.splice(
            held.findIndex((photo) => photo.id === imageId),
            1,
          );
        }
        this.restaurantPhotos.set(row.id, held);
        return view();
      }
      if (method === 'GET')
        return json({
          photos: this.restaurantPhotos.get(row.id) ?? [],
          summary: '',
          description: '',
          address: '',
          latitude: null,
          longitude: null,
          timeZone: 'America/Toronto',
          website: '',
          phone: '',
          bookingLink: '',
          familyDetails: [],
          dietaryOptions: [],
          hours: [{ weekday: 1, opens: '11:30', closes: '21:00' }],
          ...row,
        });
      if (method === 'PUT') {
        const sent = request.postDataJSON() as Record<string, unknown>;
        this.restaurantSent.push(sent);
        Object.assign(row, sent);
        return json(row);
      }
      if (method === 'POST' && action === 'publish' && !row.address)
        return route.fulfill({ status: 409, json: { missing: ['Add the address.'] } });
      if (method === 'DELETE') this.restaurants = this.restaurants.filter((item) => item !== row);
      else if (method === 'POST' && action in { publish: 1, unpublish: 1, close: 1 })
        row.status = { publish: 'published', unpublish: 'draft', close: 'closed' }[action]!;
      else return this.unexpected(route);
      return route.fulfill({ status: 204 });
    }
    if (resource === 'generated-images' && method === 'POST') {
      const asked = request.postDataJSON() as {
        kind?: string;
        prompt?: string;
        count?: number;
        instruction?: string;
      };
      this.generations.push(id ? { id, instruction: asked.instruction } : asked);
      // One picture where the page shows only one (L2-410 criterion 14).
      if (!id) return json({ options: this.generated.slice(0, asked.count ?? 2) });
      return json({ id: 'g3', src: '/api/admin/photos/g3', alt: 'Lanterns in warmer light' });
    }
    if (resource === 'carousels') return this.carousels(route, id, action, imageId);
    if (resource === 'collections')
      return this.collections.answer(route, id, action, this.session.me.name);
    if (resource === 'jobs' && id === 'imports' && method !== 'GET')
      return this.upload(route, path);
    if (resource === 'jobs' && id === 'imports' && method === 'GET') {
      const example = '[{ "title": "Rock pool rummage" }]';
      if (!action) return this.pastUploads(route);
      if (action === 'template')
        return route.fulfill({
          body: example,
          contentType: 'application/json',
          headers: { 'Content-Disposition': 'attachment; filename=oggio-events-template.json' },
        });
      return json({
        live: this.session.me.role === 'Owner',
        fields: [{ name: 'title', type: 'String', required: true, note: 'Up to 120 characters.' }],
        example,
      });
    }
    if (resource === 'jobs' && method === 'GET' && !id)
      return json({
        now: '2026-06-13T08:00:00Z',
        environment: 'Test',
        sources: [],
        runs: [],
        unavailable: [],
      });
    if (method === 'POST' && resource === 'sign-out') {
      this.session.me = null;
      return route.fulfill({ status: 204 });
    }
    if (method === 'GET' && resource === 'events' && !id) {
      // As the server does, each event's facts carry staff's tags (L2-392).
      const known = (this.data as { facts?: Record<string, object> }).facts;
      const facts = known && { ...known };
      if (facts)
        for (const [item, tags] of Object.entries(this.tags))
          if (item.startsWith('event/') && facts[item.slice(6)])
            facts[item.slice(6)] = { ...facts[item.slice(6)], tags };
      return json({ ...this.data, ...(facts ? { facts } : {}), scores: this.listed() });
    }
    if (resource === 'events' && action === 'score') {
      const score = this.scores.get(id);
      if (!score) return route.fulfill({ status: 404 });
      if (method === 'GET' && !imageId) return json(score);
      if (imageId !== 'rescore') return this.decide(route, score, imageId);
      if (method !== 'POST') return this.unexpected(route);
      const next = this.rescores.shift() ?? { outcome: 'unchanged' as const, page: score };
      this.scores.set(id, next.page);
      return json(next);
    }
    if (resource === 'events' && action === 'details' && !imageId) {
      const event = this.data.events.find((item) => item.id === id);
      if (!event) return route.fulfill({ status: 404 });
      const page = (stored: StoredDetails) => ({
        title: event.title,
        when: `${event.day} ${event.date} · ${event.time}`,
        venue: event.venue,
        address: '/e/' + event.id,
        ...stored,
      });
      const stored = this.details.get(id) ?? nothingAdded;
      if (method === 'GET') return json(page(stored));
      if (method !== 'PUT') return this.unexpected(route);
      const body: { version: string; details: Record<string, unknown> } = request.postDataJSON();
      if (this.detailProblems) {
        const errors = this.detailProblems;
        this.detailProblems = null;
        return route.fulfill({ status: 400, json: { title: 'Validation failed', errors } });
      }
      if (body.version !== stored.version) return route.fulfill({ status: 409 });
      this.detailSaves.push(body.details);
      const next: StoredDetails = {
        version: stored.version + '.',
        changedBy: this.session.me.name,
        changedAt: new Date().toISOString(),
        // An empty value removes its key.
        details: Object.fromEntries(
          Object.entries(body.details).filter(([, value]) => value !== null),
        ),
      };
      this.details.set(id, next);
      return json(page(next));
    }
    if (method === 'PUT' && resource === 'home') {
      this.data.defaultId = request.postDataJSON().eventId;
      return json(this.data);
    }
    if (resource === 'admins') {
      if (method === 'GET') return json(this.members);
      if (this.session.me.role !== 'Owner') return this.unexpected(route);
      if (method === 'DELETE') {
        const index = this.members.findIndex((member) => member.id === id);
        if (index < 1) return this.unexpected(route);
        this.members.splice(index, 1);
      } else if (method === 'POST' && !id) {
        const { email, role } = request.postDataJSON();
        this.members.push({
          id: 'new',
          email,
          name: email.split('@')[0],
          role,
          initials: 'N',
          lastSeen: 'Now',
          pending: true,
        });
      } else if (method !== 'POST' || action !== 'resend') return this.unexpected(route);
      return json(this.members);
    }
    const event = this.data.events.find((item) => item.id === id);
    if (resource !== 'events' || action !== 'images' || !event) return this.unexpected(route);
    const image = event.images.find((item) => item.id === imageId);
    if (method === 'POST' && imageId === 'generated') {
      const sent = request.postDataJSON() as { imageId: string; cover?: boolean };
      const key = sent.imageId;
      const option = [...this.generated, { id: 'g3', alt: 'Lanterns in warmer light' }].find(
        (item) => item.id === key,
      );
      if (!option) return this.unexpected(route);
      const asked = [...this.generations].reverse().find((item) => item.prompt);
      // A cover with no sentence of its own is described by the event's title (L2-410 criterion 4).
      const alt = option.alt || (sent.cover ? 'Illustration for ' + event.title : '');
      event.images = [
        ...event.images.filter((item) => item.id !== key),
        {
          ...photo(key, alt),
          origin: 'generated',
          model: 'gemini-2.5-flash-image',
          prompt: asked?.prompt,
        },
      ];
      if (sent.cover) event.coverId = key;
      else if (option.alt) event.coverId ??= key;
    } else if (
      method === 'POST' &&
      !imageId &&
      request.headers()['content-type']?.startsWith('multipart/form-data')
    ) {
      const data = request.postDataBuffer();
      if (!data) return this.unexpected(route);
      const body = new Response(new Uint8Array(data), {
        headers: { 'content-type': request.headers()['content-type'] },
      });
      const file = (await body.formData()).get('file');
      if (!file || typeof file === 'string' || !file.size) return this.unexpected(route);
      const key = 'upload' + this.uploads.size;
      this.uploads.set(key, file);
      event.images = [...event.images, photo(key)];
    } else if (method === 'PUT' && change === 'alt' && image) {
      image.alt = request.postDataJSON().alt;
      event.coverId ??= imageId;
    } else if (method === 'PUT' && change === 'cover' && image?.alt) {
      event.coverId = imageId;
    } else if (method === 'DELETE' && image) {
      this.previous = structuredClone(event);
      event.images = event.images.filter((item) => item.id !== imageId);
      if (event.coverId === imageId)
        event.coverId = event.images.find((item) => item.alt)?.id ?? null;
    } else if (
      method === 'POST' &&
      change === 'restore' &&
      this.previous?.images.some((item) => item.id === imageId)
    ) {
      Object.assign(event, this.previous);
      this.previous = undefined;
    } else return this.unexpected(route);
    return json(event);
  }

  /** Override, revert and accept, as the API applies them. A stale version is refused. */
  private decide(route: Route, score: ScorePage, decision: string) {
    const body = route.request().postDataJSON();
    if (body.version !== score.version) return route.fulfill({ status: 409 });
    this.decisions.push({ decision, ...body });
    const next: ScorePage = {
      ...score,
      proposed: null,
      cause: null,
      version: score.version + '.',
    };
    if (decision === 'override')
      Object.assign(next, {
        number: body.number,
        overridden: true,
        note: { name: this.session.me!.name, at: new Date().toISOString(), reason: body.reason },
      });
    else if (decision === 'revert')
      Object.assign(next, { number: score.engineNumber, overridden: false, note: null });
    else if (decision === 'accept')
      Object.assign(next, { number: score.proposed, engineNumber: score.proposed });
    else return this.unexpected(route);
    this.scores.set(score.event.id, next);
    return route.fulfill({ json: next });
  }

  private listed() {
    return Object.fromEntries(
      Array.from(this.scores, ([id, { number, overridden, proposed }]) => {
        const score: ListedScore = { number, overridden, proposed };
        return [id, score];
      }),
    );
  }

  private unexpected(route: Route) {
    this.errors.push(route.request().method() + ' ' + route.request().url());
    return route.fulfill({ status: 404 });
  }
}
