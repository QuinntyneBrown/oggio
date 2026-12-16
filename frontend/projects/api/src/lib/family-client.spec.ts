// Acceptance Test
// Traces to: L2-001, L2-002, L2-005, L2-065, L2-230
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
  http.expectOne('/api/household').flush({ next: 'about', steps: [] });
  await start;
  expect(api.state()?.next).toBe('about');
  const save = api.save('about', { name: 'Ada', home: 'solo' });
  const request = http.expectOne('/api/steps/about');
  expect(request.request.body).toEqual({ name: 'Ada', home: 'solo' });
  request.flush({ next: 'faith' });
  await Promise.resolve();
  expect(api.state()?.next).toBe('about');
  http.expectOne('/api/household').flush({ next: 'faith', steps: [] });
  await save;
  expect(api.state()?.next).toBe('faith');
});
it('signals a household edit without sending the answer in the URL', async () => {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const api = TestBed.inject(FamilyClient);
  const http = TestBed.inject(HttpTestingController);
  const save = api.save('faith', { faith: 'Catholic' }, true);
  const request = http.expectOne('/api/steps/faith?returnToHousehold=true');
  expect(request.request.method).toBe('PUT');
  expect(request.request.body).toEqual({ faith: 'Catholic' });
  const edited = { next: null, steps: [], placeName: 'Ottawa' };
  request.flush({ next: null });
  await Promise.resolve();
  http.expectOne('/api/household').flush(edited);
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
  request.flush({ next: null });
  await Promise.resolve();
  expect(api.state()).toEqual(before);
  http.expectOne('/api/household').flush({ ...before, travelLimit: 15 });
  await save;
  expect(api.state()?.travelLimit).toBe(15);
  http.verify();
});
