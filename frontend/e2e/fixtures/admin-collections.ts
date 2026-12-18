import type { Route } from '@playwright/test';
import type { CollectionDraftView } from '../../projects/api/src/lib/collection';
import type {
  CollectionDetail,
  CollectionEmails,
  CollectionEvent,
  CollectionRestaurant,
  CollectionRow,
  CollectionSave,
  CollectionSection,
  EmailSummary,
  RuleMatch,
} from '../../projects/admin/src/app/collections-api';

const id = (n: number) => `00000000-0000-4000-8000-00000000000${n}`;

/** The five collections of the mocks, newest edit first. */
export function sampleCollections(now = Date.now()): CollectionRow[] {
  const ago = (minutes: number) => new Date(now - minutes * 60_000).toISOString();
  const day = 24 * 60;
  const row = (n: number, rest: Partial<CollectionRow>): CollectionRow => ({
    id: id(n),
    slug: 'summer-by-the-water',
    name: 'Summer by the Water',
    tagline: 'Beaches, splash pads and paddling around Ottawa',
    status: 'published',
    goesLiveAt: null,
    hero: { src: '/api/admin/photos/s1', focus: 'bottom' },
    events: 18,
    mode: 'rule',
    subscribers: 1284,
    editedAt: ago(30),
    editedBy: 'Priya Shah',
    ...rest,
  });
  return [
    row(1, {}),
    row(2, {
      slug: 'ete-en-famille',
      name: 'Été en famille',
      tagline: 'Gentle outings for babies, toddlers and preschoolers',
      status: 'scheduled',
      goesLiveAt: '2027-06-14T11:00:00Z',
      hero: { src: '/api/admin/photos/p1', focus: 'middle' },
      events: 6,
      mode: 'picked',
      subscribers: 0,
      editedAt: ago(3 * 60),
      editedBy: 'Ellie Marsh',
    }),
    row(3, {
      slug: 'dinosaur-days',
      name: 'Dinosaur Days',
      tagline: '',
      status: 'draft',
      hero: null,
      events: 1,
      mode: 'picked',
      subscribers: null,
      editedAt: ago(40 * day),
      editedBy: 'Tom Okafor',
    }),
  ];
}

/** Events an admin can pick, soonest first. */
export const pickable: CollectionEvent[] = [
  ['Toddler soft play', 'Mon 15 Jun', 'Jack Purcell Community Centre', 'Play'],
  ['Baby rhyme time', 'Tue 16 Jun', 'Rosemount branch, Ottawa Public Library', 'Books'],
  ['Parent and tot swim', 'Wed 17 Jun', 'Champagne Bath', 'Swimming'],
  ['Animal tales storytime', 'Sat 20 Jun', 'Rockcliffe Park branch', 'Books'],
  ['Storytime in the garden', 'Sun 21 Jun', 'Rockcliffe Park pavilion', 'Books'],
  ['Bilingual story time', 'Mon 22 Jun', 'Main branch', 'Books'],
].map(([title, day, venue, activity], n) => ({
  id: 'e' + n,
  title,
  day,
  venue,
  activity,
  photo: '/api/admin/photos/' + ['p1', 'p2', 's2', 'c1', 'd1', 'd2'][n],
}));

/** A section as the server sends it, with every member. */
const section = (
  kind: CollectionSection['kind'],
  rest: Partial<CollectionSection>,
): CollectionSection => ({
  kind,
  title: '',
  source: 'self',
  query: '',
  limit: 12,
  heading: '',
  text: '',
  eventId: '',
  why: '',
  ...rest,
});
/** The sections of Summer by the Water: one of each kind, and a carousel of another collection. */
export const sampleSections = [
  section('featured', { eventId: 'e0', why: 'Our favourite way to start the summer.' }),
  section('carousel', { title: 'Everything in this collection', limit: 30 }),
  section('text', { heading: 'Before you go', text: 'Pack sunscreen.\n\nAnd a hat.' }),
  section('carousel', { title: 'For little ones', source: id(2) }),
  section('signup', { heading: 'New dates every week', text: 'Get the latest each Thursday.' }),
];

/** The most a page holds: 200 events under 12 sections (L2-342 criterion 5). */
export function largeCollection(server: CollectionServer) {
  server.opensWith = Array.from({ length: 200 }, (_, index) => ({
    ...pickable[index % pickable.length],
    id: `large-${index}`,
    title: `Event ${index}`,
  }));
  server.opensWithSections = Array.from({ length: 12 }, (_, index) =>
    section('carousel', { title: `Row ${index + 1}`, limit: 30 }),
  );
}

/** Answers `/api/admin/collections` from `rows`, as the server does. */
export class CollectionServer {
  rows: CollectionRow[] = [];
  readonly created: string[] = [];
  readonly saved: Omit<CollectionSave, 'restaurantIds'>[] = [];
  /** The restaurant ids each save carried, and the restaurants the collection holds now (L2-383). */
  readonly restaurantsSent: string[][] = [];
  restaurantsHeld: CollectionRestaurant[] = [];
  /** What a restaurant is called, by id, for the answer. */
  readonly restaurantNames = new Map<string, CollectionRestaurant>();
  readonly published: (Omit<CollectionSave, 'restaurantIds'> & { goesLiveAt: string | null })[] =
    [];
  readonly unscheduled: number[] = [];
  readonly unpublished: number[] = [];
  readonly deleted: { id: string; version: number }[] = [];
  /** Answers the next saves in place of the server, oldest first. */
  readonly refusals: { status: number; json?: object }[] = [];
  readonly library = [
    { photoId: 's1', alt: 'Children with buckets at the water’s edge' },
    { photoId: 'p1', alt: 'Toddlers stacking blocks' },
    { photoId: 'd1', alt: 'A dinosaur skeleton in a museum hall' },
  ];
  /** What each search asked for. */
  readonly searches: { q: string; except: string[] }[] = [];
  /** The events a collection opens with: the first three. */
  opensWith = pickable.slice(0, 3);
  opensWithSections = sampleSections;
  /** The rule a published collection opens with. None while its events are hand-picked. */
  opensWithRule: string | null = null;
  /** What any rule chooses. */
  matches: RuleMatch = { count: 3, events: pickable.slice(0, 3), noPicture: 0 };
  /** The rules the server was asked to work out, oldest first. */
  readonly rules: string[] = [];
  /** What a collection's emails open with, and whether the server can send any. */
  opensWithEmails: CollectionEmails = { on: true, every: 'weekly', headline: '', intro: '' };
  emailsReady = true;
  /** The collections a test email was asked for. */
  readonly tests: string[] = [];
  /** The counts and the next times. The events are the saved ones. */
  emailFacts: Omit<EmailSummary, 'new' | 'events' | 'subscribers'> = {
    thisWeek: 46,
    lastSent: '2026-06-11T21:00:00Z',
    weekly: '2026-06-18T21:00:00Z',
    monthly: '2026-07-06T12:00:00Z',
  };
  /** Events that have ended or lost their picture. */
  readonly ended: string[] = [];
  private readonly more = new Map<
    string,
    Pick<
      CollectionDetail,
      'draft' | 'events' | 'rule' | 'sections' | 'emails' | 'unpublished' | 'version' | 'history'
    > & { mode: CollectionRow['mode'] }
  >();

  detail(row: CollectionRow): CollectionDetail {
    if (!this.more.has(row.id))
      this.more.set(row.id, {
        draft: {
          name: row.name,
          tagline: row.tagline,
          intro:
            row.status === 'published' ? 'Ottawa is a river city.\n\nNew dates every week.' : '',
          slug: row.slug,
          hero: row.hero && {
            photoId: row.hero.src.split('/').at(-1)!,
            alt: 'Children with buckets at the water’s edge',
            focus: row.hero.focus,
          },
        },
        mode: row.hero && this.opensWithRule !== null ? 'rule' : 'picked',
        rule: this.opensWithRule ?? '',
        events: row.hero ? this.opensWith : [],
        sections: this.opensWithSections,
        emails:
          row.subscribers === null ? { ...this.opensWithEmails, on: false } : this.opensWithEmails,
        unpublished: false,
        version: 1,
        history: [{ summary: 'created it', actor: row.editedBy, at: row.editedAt }],
      });
    const { mode, ...more } = this.more.get(row.id)!;
    const match = mode === 'rule' && more.rule ? this.matches : null;
    const featured = more.sections.map((item) => item.eventId);
    return {
      row: { ...row, mode, events: match?.count ?? row.events },
      ...more,
      restaurants: this.restaurantsHeld,
      events: mode === 'rule' ? (match?.events ?? []) : more.events,
      noPicture: match?.noPicture ?? 0,
      emailsReady: this.emailsReady,
      featured: pickable.filter((x) => featured.includes(x.id) && !this.ended.includes(x.id)),
      others: this.rows
        .filter((other) => other.id !== row.id && other.status !== 'draft')
        .map(({ id, name, events }) => ({
          id,
          name,
          events,
          photos: pickable.slice(0, Math.min(events, 5)).map((event) => event.photo),
        })),
    };
  }

  /** The saved draft as families would see it, in the shape of the public answer. */
  private page(key: string) {
    const row = this.rows.find((item) => item.id === key);
    if (!row) return { status: 404 };
    const { draft, sections } = this.detail(row);
    const card = ({ id, title, venue, photo }: CollectionEvent) => ({
      id,
      slug: 'event-' + id,
      title,
      start: '2026-06-15T10:00:00-04:00',
      venue,
      price: 0,
      photo: { src: photo, alt: '' },
      url: 'https://example.org/' + id,
    });
    const view: CollectionDraftView = {
      ...draft,
      intro: draft.intro.split('\n\n').filter(Boolean),
      count: row.events,
      updatedOn: '2026-06-13',
      hero: draft.hero
        ? {
            images: [{ src: '/api/admin/photos/' + draft.hero.photoId, width: 2400 }],
            alt: draft.hero.alt,
            focus: draft.hero.focus,
          }
        : undefined,
      sections: sections.flatMap((item): CollectionDraftView['sections'] => {
        if (item.kind === 'carousel')
          return [{ kind: 'carousel', title: item.title, events: pickable.map(card) }];
        if (item.kind === 'text')
          return [{ kind: 'text', heading: item.heading, paragraphs: item.text.split('\n\n') }];
        if (item.kind === 'signup')
          return [{ kind: 'signup', heading: item.heading, text: item.text, every: 'weekly' }];
        return item.kind === 'featured'
          ? [{ kind: 'featured', why: item.why, event: card(pickable[0]) }]
          : [];
      }),
    };
    return { json: view };
  }

  /** The slug chosen to lead the Collections page, and every choice sent (L2-384). */
  featured: string | null = null;
  readonly featuredSent: (string | null)[] = [];
  /** The order of the others after the lead, and every order sent. */
  featuredOrder: string[] = [];
  readonly orderSent: string[][] = [];

  answer(route: Route, key: string | undefined, action: string | undefined, me: string) {
    const request = route.request();
    if (key === 'featured') {
      if (request.method() === 'PUT') {
        const sent = request.postDataJSON() as { slug: string | null; order?: string[] };
        this.featured = sent.slug;
        if (sent.order) {
          this.featuredOrder = sent.order;
          this.orderSent.push(sent.order);
        } else this.featuredSent.push(this.featured);
      }
      return route.fulfill({ json: { slug: this.featured, order: this.featuredOrder } });
    }
    if (key === 'heroes' && action === 'generated') {
      const { imageId } = request.postDataJSON() as { imageId: string };
      return route.fulfill(
        this.refusals.shift() ?? {
          json: { photoId: imageId, alt: 'A wide beach at low tide', generated: true },
        },
      );
    }
    if (key === 'heroes') {
      if (request.method() === 'GET') return route.fulfill({ json: this.library });
      const refused = this.refusals.shift();
      return route.fulfill(refused ?? { json: { photoId: 'c1', alt: '' } });
    }
    if (key === 'events' && action === 'match') {
      this.rules.push((request.postDataJSON() as { rule: string }).rule);
      return route.fulfill(this.refusals.shift() ?? { json: this.matches });
    }
    if (key === 'events') {
      const search = request.postDataJSON() as { q: string; except: string[] };
      this.searches.push(search);
      const found = pickable.filter(
        (event) =>
          event.title.toLowerCase().includes(search.q.toLowerCase()) &&
          !search.except.includes(event.id),
      );
      return route.fulfill({ json: found });
    }
    if (action === 'email' && request.method() === 'POST') {
      this.tests.push(key!);
      return route.fulfill(this.refusals.shift() ?? { status: 202 });
    }
    if (action === 'email') {
      const row = this.rows.find((item) => item.id === key)!;
      const { events } = this.detail(row);
      const json: EmailSummary = {
        subscribers: row.subscribers ?? 0,
        ...this.emailFacts,
        new: events.length,
        events: events.slice(0, 6),
      };
      return route.fulfill(this.refusals.shift() ?? { json });
    }
    if (action === 'page') return route.fulfill(this.refusals.shift() ?? this.page(key!));
    if (request.method() === 'DELETE') {
      const version = Number(new URL(request.url()).searchParams.get('version'));
      this.deleted.push({ id: key!, version });
      const refused = this.refusals.shift();
      if (refused) return route.fulfill(refused);
      this.rows = this.rows.filter((row) => row.id !== key);
      return route.fulfill({ status: 204 });
    }
    if (action === 'unschedule' || action === 'unpublish') {
      const { version } = request.postDataJSON() as { version: number };
      (action === 'unpublish' ? this.unpublished : this.unscheduled).push(version);
      const refused = this.refusals.shift();
      if (refused) return route.fulfill(refused);
      const index = this.rows.findIndex((row) => row.id === key);
      const { row, ...before } = this.detail(this.rows[index]);
      const status = action === 'unpublish' || row.status === 'scheduled' ? 'draft' : row.status;
      this.rows[index] = { ...row, status, goesLiveAt: null };
      this.more.set(key!, {
        ...before,
        mode: row.mode,
        version: before.version + 1,
        history: [
          {
            summary: action === 'unpublish' ? 'unpublished it' : 'cancelled the schedule',
            actor: me,
            at: new Date().toISOString(),
          },
          ...before.history,
        ],
      });
      return route.fulfill({ json: this.detail(this.rows[index]) });
    }
    const publish = request.method() === 'POST' && action === 'publish';
    if (request.method() === 'PUT' || publish) {
      const index = this.rows.findIndex((row) => row.id === key);
      const before = this.detail(this.rows[index]);
      const {
        version,
        eventIds,
        restaurantIds = [],
        mode,
        rule,
        sections,
        emails,
        goesLiveAt = null,
        ...draft
      } = request.postDataJSON() as CollectionSave & { goesLiveAt?: string | null };
      this.restaurantsSent.push(restaurantIds);
      this.restaurantsHeld = restaurantIds.map(
        (id) =>
          this.restaurantNames.get(id) ?? {
            id,
            slug: id,
            name: id,
            cuisine: '',
            status: 'published',
          },
      );
      const details = { version, ...draft, eventIds, mode, rule, sections, emails };
      if (publish) this.published.push({ ...details, goesLiveAt });
      else this.saved.push(details);
      const refused = this.refusals.shift();
      if (refused) return route.fulfill(refused);
      const at = new Date().toISOString();
      this.rows[index] = {
        ...before.row,
        ...(publish &&
          (goesLiveAt
            ? {
                status: before.row.status === 'published' ? 'published' : 'scheduled',
                // The tests schedule in winter, when Toronto is five hours behind.
                goesLiveAt: new Date(goesLiveAt + ':00-05:00').toISOString(),
              }
            : { status: 'published', goesLiveAt: null, slug: draft.slug })),
        name: draft.name,
        tagline: draft.tagline,
        hero: draft.hero && {
          src: '/api/admin/photos/' + draft.hero.photoId,
          focus: draft.hero.focus,
        },
        editedAt: at,
        editedBy: me,
      };
      this.more.set(key!, {
        draft,
        mode,
        rule,
        events: eventIds.map((id) => [...this.opensWith, ...pickable].find((x) => x.id === id)!),
        sections,
        emails,
        unpublished: (!publish || !!goesLiveAt) && before.row.status === 'published',
        version: version + 1,
        history: [
          {
            summary: !publish
              ? 'changed the tagline'
              : goesLiveAt
                ? 'scheduled it'
                : 'published it',
            actor: me,
            at,
          },
          ...before.history,
        ],
      });
      return route.fulfill({ json: this.detail(this.rows[index]) });
    }
    if (request.method() === 'POST') {
      const { name } = request.postDataJSON() as { name: string };
      this.created.push(name);
      const slug = name.toLowerCase().replaceAll(' ', '-');
      if (this.rows.some((row) => row.slug === slug))
        return route.fulfill({
          status: 409,
          json: { detail: `oggio.ca/c/${slug} is taken. Choose another name.` },
        });
      const made: CollectionRow = {
        id: id(9),
        slug,
        name,
        tagline: '',
        status: 'draft',
        goesLiveAt: null,
        hero: null,
        events: 0,
        mode: 'picked',
        subscribers: null,
        editedAt: new Date().toISOString(),
        editedBy: me,
      };
      this.rows.unshift(made);
      return route.fulfill({ status: 201, json: made });
    }
    if (!key) return route.fulfill({ json: { rows: this.rows } });
    const found = this.rows.find((row) => row.id === key);
    return found ? route.fulfill({ json: this.detail(found) }) : route.fulfill({ status: 404 });
  }
}
