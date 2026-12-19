import type { CarouselDay, CarouselEvent, CarouselPage, TodayCarousel } from '@oggio/api';

/** Fictional rows. The mock day is Saturday 11 July 2026. */
const event = (id: string, change: Partial<CarouselEvent> = {}): CarouselEvent => ({
  id,
  title: 'Outing ' + id,
  venue: 'Main Library',
  start: '2026-07-11T13:30:00-04:00',
  minutes: 12,
  mode: 'drive',
  price: 0,
  imagePath: null,
  url: 'https://example.org/' + id,
  score: null,
  ...change,
});

const row = (
  slug: string,
  title: string,
  count: number,
  events: CarouselEvent[],
  change: Partial<TodayCarousel> = {},
): TodayCarousel => ({ slug, title, note: '', size: 'standard', count, events, ...change });

const ten = (prefix: string) =>
  Array.from({ length: 10 }, (_, i) => event(prefix + i, { score: 70 + i }));

export const carouselDay: CarouselDay = {
  total: 64,
  carousels: [
    row(
      'this-afternoon',
      'This afternoon',
      36,
      [
        event('picnic', {
          title: 'Storytelling picnic in the park with the Ottawa Public Library',
          price: 6,
          start: '2026-07-11T16:00:00-04:00',
          imagePath: '/images/charlie-brown-christmas.jpg',
          score: 90,
          provider: '613cal',
        }),
        event('market', { price: null, mode: 'walk', imagePath: '/images/missing.jpg' }),
        event('later', { start: '2026-07-12T09:00:00-04:00', price: 35 }),
        ...ten('a').slice(0, 7),
      ],
      { size: 'wide', note: 'Starts between noon and 5' },
    ),
    row('swimming', 'Because Leo loves swimming', 3, ten('s').slice(0, 3)),
    row('free-today', 'Free today', 22, ten('f')),
  ],
};

export const manyRows: CarouselDay = {
  total: 1,
  carousels: Array.from({ length: 15 }, (_, i) =>
    row('row-' + i, 'A carousel with quite a long title, number ' + i, 12, ten('m' + i + '-')),
  ),
};

/** The "Free today" row as its own page. */
export const freeToday: CarouselPage = {
  ...carouselDay.carousels[2],
  note: 'Nothing to pay at the door',
  count: 22,
  events: Array.from({ length: 22 }, (_, i) => event('p' + i, { score: 60 + i })),
  date: '2026-07-11',
};

/** A "From tags" row that holds events, a film and places to eat (L2-414). */
export const dateNight: TodayCarousel = {
  ...row('date-night', 'Date night', 6, [event('e1'), event('e2'), event('e3')]),
  films: [
    {
      id: 101,
      title: 'Winter Lights',
      certificate: 'PG',
      runtime: 112,
      release: '2026-12-25',
      poster: '',
      genres: 'Family, Animation',
      overview: 'Two sisters light up their street.',
    },
  ],
  restaurants: [
    {
      slug: 'luigis-trattoria',
      name: 'Luigi’s Trattoria',
      cuisine: 'Italian',
      summary: 'Handmade pasta and a kids’ menu.',
      area: 'Little Italy',
      priceRange: 2,
      openNow: true,
    },
    {
      slug: 'bangkok-garden',
      name: 'Bangkok Garden',
      cuisine: 'Thai',
      summary: 'Curries and noodles.',
      area: 'Centretown',
      priceRange: 0,
      openNow: false,
    },
  ],
};

/** The same row as its own page. */
export const dateNightPage: CarouselPage = { ...dateNight, date: '2026-07-11' };
