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
    sample: false,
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
});
