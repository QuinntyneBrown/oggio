import type { Page, Route } from '@playwright/test';

export const today = '2026-12-14T16:00:00Z';
const title =
  'Community theatre: a winter story for children, grandparents and everyone in between';
const open = { 'access-control-allow-origin': '*' };

const answers = {
  'data.calgary.ca': (events: number) =>
    Array.from({ length: events }, (_, i) => ({
      title: 'Learn to skate ' + i,
      address: 'Central Square, 1234 Long Avenue Northwest',
      more_info_url: 'https://venue.example/learn/' + i,
      all_dates: 'Dec 15 2026 6 - 8 p.m.',
    })),
  'query.artsdata.ca': (events: number) => ({
    results: {
      bindings: Array.from({ length: events }, (_, i) => ({
        name: { value: title + ' ' + i },
        url: { value: 'https://venue.example/concert/' + i },
        venue: { value: 'West Hall' },
        city: { value: 'Calgary' },
        start: { value: '2026-12-16T19:15:00-07:00' },
      })),
    },
  }),
  'data.ottrec.ca': (events: number) => {
    const url = 'https://ottawa.ca/en/recreation-and-parks/facilities/place-listing/test-hall';
    return {
      activity: Array.from({ length: events }, (_, i) => ({
        name: 'badminton - family',
        rawActivity: 'Family badminton ' + i,
        facilityUrl: url,
        startDate: '2026-11-30',
        endDate: '2026-12-28',
        weekday: 'tuesday',
        startTime: '09:00',
        endTime: '10:30',
        reservationRequired: true,
        exceptionsHtmlId: 0,
      })),
      facility: [
        {
          name: 'Test Hall',
          url,
          scrapedAt: '2026-12-14',
          specialHoursHtmlId: 0,
          notificationsHtmlId: 0,
        },
      ],
      error: [],
      html: [{ id: 0, html: '' }],
      attribution: [
        { text: 'Compiled data © Patrick Gaskin. https://github.com/ottrec/scraper' },
        {
          text: 'Facility information and schedules © City of Ottawa. https://ottawa.ca/en/recreation-and-parks/facilities/place-listing',
        },
        { text: 'Address data © Patrick Gaskin.' },
      ],
    };
  },
};
export type Publisher = keyof typeof answers;

/**
 * Stand in for the publishers a browser contacts itself. Each one answers with this many events,
 * or fails. Any other outside site is unreachable. Later calls replace earlier answers.
 */
export async function publishers(page: Page, events: Partial<Record<Publisher, number>>) {
  await page.route(
    (url) => url.hostname !== '127.0.0.1',
    (route: Route) => {
      const host = new URL(route.request().url()).hostname as Publisher;
      const count = events[host];
      return count === undefined
        ? route.fulfill({ status: 503, headers: open })
        : route.fulfill({ headers: open, json: answers[host](count) });
    },
  );
}

/** A saved event file with one event that the search can show. */
export const savedEvent = JSON.stringify({
  '@type': 'Event',
  name: 'Pottery class',
  startDate: '2026-12-16T19:00:00Z',
  location: { name: 'Clay studio' },
  url: 'https://example.org/class',
});
