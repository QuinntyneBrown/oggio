import { photo } from './event';

/** One published collection, as `GET /api/collections/{slug}` sends it (L2-342). */
export const collectionSlug = 'summer-by-the-water';

const card = (n: number, event: object = {}) => ({
  id: n.toString(16).padStart(16, '0'),
  slug: `splash-${n}-brewer-park-${n.toString(16).padStart(16, '0')}`,
  title: 'Splash ' + n,
  start: '2026-07-18T10:00:00-04:00',
  venue: 'Brewer Park',
  price: 0,
  photo: { src: photo, alt: '' },
  url: 'https://example.org/splash-' + n,
  ...event,
});
export type CollectionCard = ReturnType<typeof card>;

export const canoe = card(1, {
  title: 'Paddle a canoe: first try',
  slug: 'paddle-a-canoe-mooneys-bay-beach-0000000000000001',
  start: '2026-07-18T15:30:00-04:00',
  venue: 'Mooney’s Bay Beach',
  price: 10,
  ages: { min: 6, max: 99 },
});
export const boats = card(2, {
  title: 'Paper boat regatta',
  price: 12.5,
  ages: { min: 4, max: 10 },
  url: undefined,
  photo: undefined,
});
const unpriced = card(3, { title: 'Turtle talk at the pond', price: undefined });

export const sections = {
  featured: {
    kind: 'featured',
    event: canoe,
    why: 'Our favourite way to start the summer: calm water and patient instructors.',
  },
  carousel: {
    kind: 'carousel',
    title: 'Everything in this collection',
    events: [canoe, boats, unpriced, ...[4, 5, 6, 7, 8].map((n) => card(n))],
  },
  text: {
    kind: 'text',
    heading: 'Before you go',
    paragraphs: [
      'Pack sunscreen, water and a change of clothes.',
      'Check the <b>swim</b> advisory.',
    ],
  },
  signup: { kind: 'signup', heading: 'Get updates', text: 'We’ll email you.', every: 'weekly' },
} as const;

export const collection = {
  slug: collectionSlug,
  name: 'Summer by the Water',
  tagline: 'Beaches, splash pads and paddling around Ottawa',
  intro: [
    'Ottawa is a river city, and summer is when it shows.',
    'New dates are added every week.',
  ],
  count: 8,
  updatedOn: '2026-07-10',
  hero: {
    images: [640, 1280, 2400].map((width) => ({ src: `${photo}?w=${width}`, width })),
    alt: 'Children with buckets running along the water’s edge at sunset',
    focus: 'bottom',
  },
  share: { photo: photo + '?share' },
  sections: [sections.featured, sections.carousel, sections.text] as object[],
};
export type CollectionAnswer = typeof collection;
