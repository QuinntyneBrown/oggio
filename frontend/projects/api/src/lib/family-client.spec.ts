// Acceptance Test
// Traces to: L2-001, L2-002, L2-005, L2-065
// Description: Publish confirmed household changes and distinguish edits from ordinary setup.
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { FamilyClient } from './family-client';
it('checks for a saved household without creating one on a first visit', async () => {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const api = TestBed.inject(FamilyClient);
  const http = TestBed.inject(HttpTestingController);
  const first = api.restore();
  const get = { method: 'GET', url: '/api/household' };
  http.expectOne(get).flush(null, { status: 401, statusText: 'Unauthorized' });
  expect(await first).toBeUndefined();
  expect(api.state()).toBeUndefined();

  const again = api.restore();
  const saved = { next: 'faith', steps: [] };
  http.expectOne(get).flush(saved);
  expect(await again).toEqual(saved);
  expect(api.state()).toEqual(saved);
  expect(await api.restore()).toEqual(saved);
  http.verify();
});
it('resumes and then follows the saved server step', async () => {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const api = TestBed.inject(FamilyClient);
  const http = TestBed.inject(HttpTestingController);
  const start = api.open();
  http.expectOne('/api/household').flush({ next: 'name', steps: [] });
  await start;
  expect(api.state()?.next).toBe('name');
  const save = api.save('name', ['Ada']);
  const request = http.expectOne('/api/steps/name');
  expect(request.request.body).toEqual(['Ada']);
  request.flush({ next: 'home', steps: [] });
  await save;
  expect(api.state()?.next).toBe('home');
});
it('signals a household edit without sending the answer in the URL', async () => {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const api = TestBed.inject(FamilyClient);
  const http = TestBed.inject(HttpTestingController);
  const save = api.save('faith', ['Catholic'], true);
  const request = http.expectOne('/api/steps/faith?returnToHousehold=true');
  expect(request.request.method).toBe('PUT');
  expect(request.request.body).toEqual(['Catholic']);
  const edited = { next: null, steps: [], placeName: 'Ottawa' };
  request.flush(edited);
  expect(await save).toEqual(edited);
  expect(await api.open()).toEqual(edited);
  http.verify();
});

it('publishes all the changes together only when a household group has been saved', async () => {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const api = TestBed.inject(FamilyClient);
  const http = TestBed.inject(HttpTestingController);
  const open = api.open();
  const before = { next: null, steps: [], travelLimit: 25 };
  http.expectOne('/api/household').flush(before);
  await open;
  const driving = { cars: 0, minutes: 15 };
  const save = api.save('driving', driving, true);
  const request = http.expectOne('/api/steps/driving?returnToHousehold=true');
  expect(request.request.body).toEqual(driving);
  expect(api.state()).toEqual(before);
  request.flush({ ...before, travelLimit: 15 });
  await save;
  expect(api.state()?.travelLimit).toBe(15);
  http.verify();
});
