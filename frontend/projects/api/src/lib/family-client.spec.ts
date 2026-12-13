import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { FamilyClient } from './family-client';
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
  request.flush({ next: 'partner', steps: [] });
  await save;
  expect(api.state()?.next).toBe('partner');
});
