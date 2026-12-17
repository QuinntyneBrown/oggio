// Acceptance Test
// Traces to: L2-110, L2-111, L2-283, L2-284
// Description: Words, dates, prices and occasions find and order the same events however far ahead they reach.
import { EventIndex, type SearchEvent } from './event-index';
import { emptyFilters, parseIntent, type Refinement, type SearchFilters } from './intent';
import { occasionScore } from './occasion';
import { SearchEngine } from './search-engine';
import { fold } from './topics';

const monday = '2026-07-06';
const now = Date.parse(monday + 'T10:00:00-04:00');
function outing(title: string, start: string, rest: Partial<SearchEvent> = {}): SearchEvent {
  return {
    title,
    start: start + ':00-04:00',
    end: null,
    category: null,
    venue: 'Riverside hall',
    minutes: 10,
    price: null,
    interests: [],
    audience: null,
    minAge: 18,
    maxAge: 120,
    provider: null,
    url: 'https://example.com/show',
    verifiedToday: false,
    ...rest,
  };
}
const events = [
  outing('City swim', '2026-07-06T11:00', { price: 0, minutes: 15, minAge: 12 }),
  outing('City swim', '2026-07-07T17:00', { price: 0 }),
  outing('Yoga', '2026-07-06T20:00', { venue: 'City pool', price: 10, minutes: 18 }),
  outing('Watercolour painting', '2026-07-07T15:00', {
    venue: 'L’École',
    price: 9.99,
    minutes: 14,
  }),
  outing('Pottery', '2026-07-07T15:30', { venue: 'Market' }),
  outing('Start a choir', '2026-07-11T19:00', {
    venue: 'North York Library',
    price: 0,
    minutes: 25,
  }),
  outing('Jazz performance', '2026-07-12T16:00', { price: 20, minutes: 20 }),
  outing('Adult Storytime', '2026-07-12T13:00', { category: 'Book clubs' }),
  outing('Sing-along', '2026-07-12T13:00', { audience: 'Ages 4–12', minAge: 4, maxAge: 12 }),
  outing('Already too far', '2026-07-06T10:05', { minutes: 6 }),
];
const index = new EventIndex(events, monday);
const search = (query: string, filters: Partial<SearchFilters> = {}, refinement?: Refinement) =>
  index.search({ filters: { ...emptyFilters(), query, ...filters }, refinement, now });

it('uses the calendar date, leave time and each local start, not the browser zone', () => {
  expect(search('today').ids).toEqual([0, 2]);
  expect(search('tonight after 6pm').ids).toEqual([2]);
  expect(search('tomorrow after 3 pm before 4:00pm').ids).toEqual([4]);
  expect(search('tuesday afternoon from 15:00').ids).toEqual([3, 4]);
  expect(search('2026-07-12 before 2 pm').ids).toEqual([7, 8]);
  expect(search('tomorrow', { day: monday }).ids).toEqual([]);
  expect(search('Saturday or Sunday except evenings').ids).toEqual([6, 7, 8]);
  expect([...parseIntent('this weekend', '2026-07-12').dates]).toEqual(['2026-07-12']);
  expect([...parseIntent('next weekend', '2026-07-12').dates]).toEqual([
    '2026-07-18',
    '2026-07-19',
  ]);
  expect([...parseIntent('next weekend', '2026-07-11', 7).dates]).toEqual([
    '2026-07-18',
    '2026-07-19',
  ]);
});

it('uses the calendar year for named dates, inclusive ranges, exclusions and rolling windows', () => {
  expect(search('Saturday, July 11th music').ids).toEqual([5]);
  expect(search('Jul. 11–12, 2026 except Sunday').ids).toEqual([5]);
  expect(search('July 7 through July 11 after 3 pm').ids).toEqual([1, 4, 5]);
  expect(search('2026-07-07 to 2026-07-11 except July 7').ids).toEqual([5]);
  expect(search('in the next 2 days except July 6').ids).toEqual([1, 3, 4]);
  expect(search('this month except Jul 7-12').ids).toEqual([0, 2]);
  expect(search('next month').ids).toEqual([]);
  expect([...parseIntent('next month', '2026-12-16', 800).dates]).toEqual(
    Array.from({ length: 31 }, (_, i) => '2027-01-' + String(i + 1).padStart(2, '0')),
  );
  expect(search('July 33rd', {}, { topics: ['Music'] }).ids).toEqual([]);
  expect(search('February 29, 2027').ids).toEqual([]);
  expect(search('next 0 days').ids).toEqual([]);
  expect([...parseIntent('Dec 30 through Jan 2', '2026-12-14').dates]).toEqual([
    '2026-12-30',
    '2026-12-31',
    '2027-01-01',
    '2027-01-02',
  ]);
  expect([...parseIntent('Jan 1', '2026-12-14').dates]).toEqual(['2027-01-01']);
  expect([...parseIntent('January 2, 2026', '2026-12-14').dates]).toEqual(['No matching date']);
  expect(parseIntent('over the next 90 days', monday).dates.size).toBe(30);
  expect(parseIntent('over the next 30 days', monday, 7).dates.size).toBe(7);
  const holidays = parseIntent('Dec 22 to New Year’s Day except Christmas Eve', '2026-12-14');
  expect(holidays.dates.size).toBe(11);
  expect(holidays.skipDates.has('2026-12-24')).toBe(true);
  expect(parseIntent('Christmas markets', '2026-12-14').dates.size).toBe(0);
});

it('reaches months and passed dates when the events run for years', () => {
  const ask = (text: string) => [...parseIntent(text, '2026-12-16', 800).dates];
  const month = (text: string) => [ask(text).at(0), ask(text).at(-1)];
  expect(month('music in March')).toEqual(['2027-03-01', '2027-03-31']);
  expect(month('february 2028')).toEqual(['2028-02-01', '2028-02-29']);
  expect(month('concerts in Sept.')).toEqual(['2027-09-01', '2027-09-30']);
  // This month still has days to come. An earlier month means next year's.
  expect(month('in december')).toEqual(['2026-12-16', '2026-12-31']);
  expect(month('in november')).toEqual(['2027-11-01', '2027-11-30']);
  // A day that has gone by means next year's. A range still under way does not.
  expect(ask('December 10')).toEqual(['2027-12-10']);
  expect(ask('December 16')).toEqual(['2026-12-16']);
  expect(month('Dec 10 to 20')).toEqual(['2026-12-16', '2026-12-20']);
  expect(ask('December 10, 2026')).toEqual(['No matching date']);
  expect(ask('weekends')).toHaveLength(228);
  // These words are more than a month.
  for (const text of ['march break camp', 'may day', 'a march', 'august wilson'])
    expect([text, ask(text)]).toEqual([text, []]);
  expect(parseIntent('in march', '2026-12-16', 30).dates).toEqual(new Set(['No matching date']));
});

it('keeps an event with no trip to plan until it ends', () => {
  const at = (time: string) => Date.parse('2026-07-06T' + time + ':00-04:00');
  const stored = (title: string, start: string, end: string | null) =>
    outing(title, start, {
      minutes: undefined,
      end: end && '2026-07-06T' + end + ':00-04:00',
    });
  const open = new EventIndex(
    [
      stored('Exhibition', '2026-07-06T09:00', '17:00'),
      stored('Open mic', '2026-07-06T19:00', null),
      { ...stored('Street fair', '2026-07-06T09:00', null), start: monday },
      outing('From home', '2026-07-06T09:00', { end: '2026-07-06T17:00:00-04:00' }),
    ],
    monday,
    800,
  );
  const left = (time: string, filters: Partial<SearchFilters> = {}) =>
    open.search({ filters: { ...emptyFilters(), ...filters }, now: at(time) }).ids;
  expect(left('08:00')).toEqual([0, 1, 2, 3]);
  expect(left('16:59')).toEqual([0, 1, 2]);
  expect(left('17:00')).toEqual([1, 2]);
  expect(open.search({ filters: emptyFilters(), now: at('12:00') }).validUntil).toBe(at('17:00'));
  // With no end, the day is all anyone can say. With no time, only the next day's events say more.
  expect(left('23:59')).toEqual([1, 2]);
  expect(open.search({ filters: emptyFilters(), now: at('23:59') + 60_000 }).ids).toEqual([2]);
  expect(left('08:00', { period: 'morning' })).toEqual([0, 3]);
});

it('answers any search of 25,000 events over two years within 100 ms', () => {
  const titles = ['Leisure swim', 'Family storytime', 'Winter festival concert', 'Pottery'];
  const many = Array.from({ length: 25_000 }, (_, i) => {
    const date = new Date(Date.UTC(2026, 6, 6 + (i % 732))).toISOString().slice(0, 10);
    return outing(titles[i % 4] + ' ' + (i % 3000), date + 'T18:00', {
      minutes: undefined,
      price: i % 3 ? null : i % 40,
      minAge: i % 14,
      maxAge: 120,
    });
  });
  const all = new EventIndex(many, monday, 732);
  for (const filters of [
    {},
    { sort: 'daily' },
    { sort: 'memorable' },
    { sort: 'price-high', free: true },
    { query: 'one thing each day' },
    { query: 'free swimming next month except weekends for ages 4 and 8' },
  ]) {
    // The fastest of a few runs, so a busy machine does not decide the result.
    const times = Array.from({ length: 5 }, () => {
      const start = performance.now();
      all.search({ filters: { ...emptyFilters(), ...filters }, now });
      return performance.now() - start;
    });
    expect(Math.min(...times), JSON.stringify(filters)).toBeLessThan(100);
  }
});

it('understands alternatives, exclusions, topics, venues and family ages without promoting the venue to an activity', () => {
  expect(search('show me painting or pottery').ids).toEqual([3, 4]);
  expect(search('swimming').ids).toEqual([0, 1]);
  expect(search('yoga at city pool').ids).toEqual([2]);
  expect(search('anything but swimming today').ids).toEqual([2]);
  expect(search('free music this weekend').ids).toEqual([5]);
  expect(search('kids').ids).toEqual([0, 8]);
  expect(search('kid friendly').ids).toEqual([0, 8]);
  expect(search('story time').ids).toEqual([7]);
  expect(search('l école').ids).toEqual([3]);
  expect(search('libraries', { topic: 'Music' }).ids).toEqual([5]);
  expect(search('start', { topic: 'Arts & crafts' }).ids).toEqual([]);
});

it('keeps every stated age and group as a constraint across related searches', () => {
  expect(search('for my 4-year-old and 8 year old').ids).toEqual([8]);
  expect(search('for my 4 & 14 year olds', {}, { topics: ['Family'] }).ids).toEqual([]);
  expect(search('ages 4 and 13').ids).toEqual([]);
  expect(search('my 9yo this weekend').ids).toEqual([8]);
  expect(search('something for ages 4–8 this week').ids).toEqual([8]);
  expect(search('ages 5 and 6', {}, { keywords: ['sing'] }).ids).toEqual([8]);
  expect(search('teens', {}, { keywords: ['sing'] }).ids).toEqual([]);
  expect(search('something for toddlers', {}, { topics: ['Music', 'Sports'] }).ids).toEqual([]);
  expect(search('weekdays', { topic: 'Music' }).ids).toEqual([]);
  expect(search('Saturdays').ids).toEqual([5]);
  expect(search('next Monday').ids).toEqual([]);
  expect(search('next week').ids).toEqual([]);
});

it('keeps unknown prices and missing travel out of constrained searches', () => {
  expect(search('free within 15 min').ids).toEqual([0, 1]);
  expect(search('under $10 tomorrow').ids).toEqual([1, 3]);
  expect(search('not free under $10').ids).toEqual([3]);
  expect(search('yoga under $10').ids).toEqual([]);
  expect(search('up to $10', { period: 'evening' }).ids).toEqual([1, 2, 5]);
  expect(search('under 15 minutes').ids).toEqual([1, 3, 4, 7, 8]);
  const remote = new EventIndex(
    [outing('Games', '2026-07-06T12:00', { minutes: undefined })],
    monday,
  );
  expect(remote.search({ filters: { ...emptyFilters(), near: true }, now }).ids).toEqual([]);
});

// Acceptance Test
// Traces to: L2-110
// Description: Price orders put paid outings first when highest and free first when lowest;
// an unknown price follows every paid outing and never counts as free; ties go by start.
it('orders by price with unknown prices after paid ones and never among the free', () => {
  expect(search('', { sort: 'price-high' }).ids).toEqual([6, 2, 3, 4, 7, 8, 0, 1, 5]);
  expect(search('', { sort: 'price-low' }).ids).toEqual([0, 1, 5, 3, 2, 6, 4, 7, 8]);
  expect(search('tomorrow', { sort: 'price-high' }).ids).toEqual([3, 4, 1]);
  // A daily request in the text only shapes the default order.
  const daily = search('one each day', { sort: 'price-low' });
  expect(daily.ids).toHaveLength(9);
  expect(daily.constraints).toEqual([]);
});

// Acceptance Test
// Traces to: L2-111
// Description: Occasion orders rank rare, ticketed events above everyday drop-ins.
it('orders from memorable to casual and back by fixed rules', () => {
  expect(search('', { sort: 'memorable' }).ids).toEqual([6, 5, 2, 3, 4, 8, 0, 1, 7]);
  expect(search('', { sort: 'casual' }).ids).toEqual([7, 0, 1, 4, 8, 2, 3, 5, 6]);
  // The swim keeps the rarity of its two sessions when a filter leaves one.
  expect(search('tomorrow', { sort: 'casual' }).ids).toEqual([1, 4, 3]);

  expect(occasionScore('winter festival concert', ['Music', 'Community'], 25, 1)).toBe(9);
  expect(occasionScore('leisure swim', ['Sports'], 0, 12)).toBe(-3);
  expect(occasionScore(fold('FÊTE du quartier'), [], null, 5)).toBe(4);
  expect(occasionScore('classical guitar', [], null, 2)).toBe(2);
  expect(occasionScore('drop in basketball', ['Sports'], 4, 8)).toBe(-2);

  const swims = Array.from({ length: 12 }, (_, day) =>
    outing('Leisure swim - 25m pool', '2026-07-' + String(day + 6).padStart(2, '0') + 'T12:00'),
  );
  const mixed = new EventIndex(
    [...swims, outing('Winter festival concert', '2026-07-17T19:00', { price: 25 })],
    monday,
  );
  const ordered = mixed.search({ filters: { ...emptyFilters(), sort: 'memorable' }, now }).ids;
  expect(ordered).toEqual([12, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11]);
});

it('offers different titles first and keeps every repeat available by time or distance', () => {
  expect(search('').ids).toEqual([0, 2, 3, 4, 5, 6, 7, 8, 1]);
  expect(search('', { sort: 'time' }).ids).toEqual([0, 2, 3, 4, 1, 5, 7, 8, 6]);
  expect(search('', { sort: 'near' }).ids.slice(0, 3)).toEqual([4, 1, 7]);
  expect(search('tomorrow', { topic: 'Sports' }).counts).toContainEqual({
    name: 'Arts & crafts',
    count: 2,
  });
});

it('keeps explicit constraints and exclusions when the model proposes related topics', () => {
  const plan: Refinement = { topics: ['Music', 'Sports'], keywords: ['painting'] };
  expect(search('free no swimming', {}, plan).ids).toEqual([5]);
  expect(search('something melodic this weekend', { near: true }, plan).ids).toEqual([]);
  expect(search('tomorrow after 3 pm', { free: true }, plan).ids).toEqual([1]);
  expect(search('tomorrow', { period: 'morning' }, plan).ids).toEqual([]);
});

it('replays pending requests if workers are disabled or fail, then tears down', async () => {
  const terminate = vi.fn();
  let fail = () => {};
  vi.stubGlobal(
    'Worker',
    class {
      onerror?: (event: ErrorEvent) => void;
      constructor() {
        fail = () => this.onerror?.(new ErrorEvent('error'));
      }
      terminate = terminate;
      postMessage() {}
    },
  );
  try {
    const engine = new SearchEngine(events, monday);
    const request = { filters: { ...emptyFilters(), query: 'games' }, now };
    const controller = new AbortController();
    const cancelled = engine.search(request, controller.signal);
    controller.abort();
    await expect(cancelled).rejects.toMatchObject({ name: 'AbortError' });
    const waiting = engine.search(request, new AbortController().signal);
    fail();
    expect(await waiting).toEqual(search('games'));
    expect(terminate).toHaveBeenCalledOnce();
    engine.close();
    await expect(engine.search(request, new AbortController().signal)).rejects.toMatchObject({
      name: 'AbortError',
    });
  } finally {
    vi.unstubAllGlobals();
  }
});

it('reserves the only option on a constrained day and maximizes distinct activities', () => {
  const sample = new EventIndex(
    [
      outing('Leisure Swim: A', '2026-07-06T11:00', { price: 0 }),
      outing('Jazz', '2026-07-06T14:00', { price: 0 }),
      outing('Leisure Swim: B', '2026-07-07T15:00', { price: 0 }),
      outing('Drama', '2026-07-08T17:00', { price: 5 }),
      outing('Jazz', '2026-07-08T19:00', { price: 0 }),
      outing('Expired', '2026-07-06T09:00', { price: 0 }),
    ],
    monday,
  );
  const find = (query: string, sort = 'variety') =>
    sample.search({ filters: { ...emptyFilters(), query, sort }, now });
  expect(find('', 'daily').ids).toEqual([1, 2, 3]);
  expect(find('something different each day').ids).toEqual([1, 2, 3]);
  expect(find('one per day free').ids).toEqual([1, 2, 4]);
  expect(find('one outing a day except swimming').ids).toEqual([1, 3]);
  expect(find('one activity per day').constraints).toContain('One per day from 5 matches');
  expect(find('daily', 'time').ids).toEqual([0, 1, 2, 3, 4]);
});

it('names the dates it searched as the cards do, with the year unless it is this year', () => {
  const winter = new EventIndex(
    [outing('Skating', '2026-12-31T11:00'), outing('Skating', '2027-01-01T11:00')],
    '2026-12-30',
  );
  const told = (query: string) =>
    winter.search({
      filters: { ...emptyFilters(), query },
      now: Date.parse('2026-12-30T10:00:00-05:00'),
    }).constraints;
  expect(told('skating Dec 31')).toEqual(['Thu, Dec 31']);
  expect(told('skating Jan 1')).toEqual(['Fri, Jan 1, 2027']);
  expect(told('skating except Jan 1')).toEqual(['Except Fri, Jan 1, 2027']);
  expect(told('skating January 2, 2026')).toEqual(['No matching date']);
});

it('can rearrange a chain of choices across days and preserves explicit filters', () => {
  const schedule = new EventIndex(
    [
      outing('Jazz', '2026-07-06T12:00'),
      outing('Art', '2026-07-06T17:00'),
      outing('Swim', '2026-07-07T11:00'),
      outing('Jazz', '2026-07-07T14:00'),
      outing('Swim', '2026-07-08T15:00'),
    ],
    monday,
  );
  expect(
    schedule.search({ filters: emptyFilters(), refinement: { onePerDay: true }, now }).ids,
  ).toEqual([1, 3, 4]);
  expect(
    schedule.search({
      filters: { ...emptyFilters(), period: 'afternoon' },
      refinement: { onePerDay: true },
      now,
    }).ids,
  ).toEqual([0, 3, 4]);
});
