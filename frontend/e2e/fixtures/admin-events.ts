import { test as base } from './admin';
import type { AdminServer } from './admin-api';
import { AdminEventsPage } from '../pages/admin-events';
import { AdminHomePage } from '../pages/admin-home';

export const test = base.extend<{ events: AdminEventsPage; home: AdminHomePage }>({
  home: async ({ page }, use) => use(new AdminHomePage(page)),
  events: async ({ page }, use) => use(new AdminEventsPage(page)),
});
export { expect } from './admin';

export function includeConcert(api: AdminServer) {
  const image = {
    ...api.data.events[0].images[0],
    id: 'original',
    src: '/images/charlie-brown-christmas.jpg',
    alt: 'Jazz trio at Hugh’s Room Live',
  };
  api.data.events.unshift({
    id: 'original',
    title: 'Charlie Brown Christmas',
    venue: 'Hugh’s Room Live, Toronto',
    organiser: 'Hugh’s Room Live',
    day: 'Sat',
    date: '19 Dec',
    isoDate: '2026-12-19',
    time: '2:00 PM – 3:30 PM',
    cost: 'From $16.37',
    published: true,
    coverId: image.id,
    images: [image],
  });
}
export function homeWrites(api: AdminServer) {
  return api.requests.filter((request) => request === 'PUT /api/admin/home');
}
