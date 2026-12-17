/** One event's public answer (L2-293), as `GET /api/events/{id}` sends it. The mock day is Saturday 11 July 2026. */
export const eventId = '3f9a1c2b4d5e6f70';
export const eventSlug = 'animal-tales-storytime-rockcliffe-park-branch-' + eventId;
export const listing = 'https://biblioottawalibrary.ca/en/event/animal-tales-storytime';
export const photo = '/images/charlie-brown-christmas.jpg';

/** What every event has, and nothing Oggio may lack (L2-294 criterion 11). */
export const bareEvent = {
  id: eventId,
  slug: eventSlug,
  title: 'Animal tales storytime',
  start: '2026-07-18T11:00:00-04:00',
  end: '2026-07-18T11:45:00-04:00',
  timeZone: 'America/Toronto',
  venue: 'Rockcliffe Park branch',
  position: { latitude: 45.4513, longitude: -75.6767 },
  checkedAt: '2026-07-11T07:10:00-04:00',
};

export const fullEvent = {
  ...bareEvent,
  price: 0,
  url: listing,
  category: 'Stories',
  area: 'Rockcliffe Park',
  provider: 'Ottawa Public Library',
  ages: { min: 3, max: 8 },
  photos: [
    { src: photo, alt: 'A low table set with an open picture book' },
    { src: photo + '?2', alt: 'A soft play corner with a slide' },
    { src: photo + '?3', alt: 'A small stage with a guitar on a stool' },
  ],
  score: { number: 88, sources: 31 },
  details: {
    summary: 'Stories, songs and puppets about animals big and small.',
    about: ['Each Saturday a librarian reads three or four picture books.', 'The room is small.'],
    goodToKnow: ['Drop in. No registration.', 'A grown-up stays with each child.'],
    ages: 'Ages 3–8, with a grown-up',
    priceNote: 'No registration. Just drop in.',
    address: '380 Springfield Road, Ottawa',
    organiser: 'Ottawa Public Library',
    gettingThere: {
      car: 'Free parking beside the branch.',
      transit: 'OC Transpo route 7 stops nearby.',
      bike: 'Bike racks at the front door.',
    },
  },
  otherDates: [
    {
      slug: 'animal-tales-storytime-rockcliffe-park-branch-aaaaaaaaaaaaaaa1',
      start: '2026-07-25T11:00:00-04:00',
    },
    {
      slug: 'animal-tales-storytime-rockcliffe-park-branch-aaaaaaaaaaaaaaa2',
      start: '2026-08-01T11:00:00-04:00',
    },
  ],
  related: [
    {
      slug: 'pyjama-storytime-rockcliffe-park-branch-bbbbbbbbbbbbbbb1',
      title: 'Pyjama storytime',
      start: '2026-07-15T18:30:00-04:00',
      area: 'Rockcliffe Park',
      price: 0,
      photo,
    },
    {
      slug: 'puppet-tales-in-the-park-ccccccccccccccc1',
      title: 'Puppet tales in the park',
      start: '2026-07-18T14:00:00-04:00',
      area: 'New Edinburgh',
      price: 6,
    },
  ],
};
export type EventAnswer = typeof bareEvent &
  Partial<Omit<typeof fullEvent, keyof typeof bareEvent>> & { status?: string };
