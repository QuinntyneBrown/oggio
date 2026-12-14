// Acceptance Test
// Traces to: L2-039, L2-061
// Description: Open only listing URLs and apply attribution from the actual publisher host.
import { TestBed } from '@angular/core/testing';
import type { Pick } from '@oggio/api';
import { EventCard } from './event-card';

it('credits public data for the displayed pick and switches credit with the source', async () => {
  const fixture = TestBed.createComponent(EventCard);
  const host: HTMLElement = fixture.nativeElement;
  const pick: Pick = {
    title: 'Leisure Swim',
    venue: 'Park Centre',
    when: '10:15 AM – 11:55 AM',
    minutes: 10,
    travel: 'drive',
    price: 'Check price',
    verifiedToday: true,
    reason: 'Mia loves swimming.',
    confidence: 'Verified',
    url: 'https://www.toronto.ca/explore-enjoy/parks-recreation/places-spaces/parks-and-recreation-facilities/location/?id=12',
  };
  fixture.componentRef.setInput('pick', pick);
  await fixture.whenStable();
  expect(host.textContent).toContain('Open Government Licence – Toronto');
  expect(host.querySelector('a[href="https://open.toronto.ca/open-data-licence/"]')).toBeTruthy();
  fixture.componentRef.setInput('pick', {
    ...pick,
    url: 'https://booking.biblioottawalibrary.ca/en/program',
  });
  await fixture.whenStable();
  expect(host.textContent).toContain('Open Government Licence – City of Ottawa');
  expect(host.textContent).not.toContain('Open Government Licence – Toronto');
  expect(
    host.querySelector('a[href="https://www.openstreetmap.org/copyright"]')?.textContent,
  ).toContain('OpenStreetMap contributors');
});

it.each([
  ['http://toronto.ca/drop-in', 'Toronto'],
  ['https://OPEN.Toronto.ca:443/event', 'Toronto'],
  ['http://booking.biblioottawalibrary.ca/en/event', 'City of Ottawa'],
  ['https://biblioottawalibrary.ca', 'City of Ottawa'],
  ['https://nottoronto.ca/event', null],
  ['https://www.toronto.ca.example.org/', null],
  ['https://example.org/booking.biblioottawalibrary.ca/', null],
] as const)('uses only the publisher host to credit %s', async (url, credit) => {
  const fixture = TestBed.createComponent(EventCard);
  fixture.componentRef.setInput('pick', { title: 'Storytime', url });
  await fixture.whenStable();
  const host: HTMLElement = fixture.nativeElement;
  const link = host.querySelector<HTMLAnchorElement>('a.pill');
  expect(link?.getAttribute('href')).toBe(url);
  expect(link?.target).toBe('_blank');
  expect(link?.rel).toBe('noopener noreferrer');
  expect(link?.textContent).toContain('Storytime');
  const licence = host.querySelector('small a');
  if (credit) expect(licence?.textContent).toBe('Open Government Licence – ' + credit);
  else expect(licence).toBeNull();
});

it.each(['https://', 'javascript:alert(0)', 'https://toronto.ca@example.org/'])(
  'omits unusable listing links and their credits for %s',
  async (url) => {
    const fixture = TestBed.createComponent(EventCard);
    fixture.componentRef.setInput('pick', { title: 'Storytime', url });
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('a')).toBeNull();
  },
);
