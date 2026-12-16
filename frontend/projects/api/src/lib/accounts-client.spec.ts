// Acceptance Test
// Traces to: L2-155, L2-157, L2-161, L2-171, L2-172, L2-174, L2-175, L2-176, L2-180
// Description: Ask who is signed in at most once and never for an anonymous browser, start and finish a Google sign-in, and forget the account on sign-out.
import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AccountsClient } from './accounts-client';

const maya = {
  name: 'Maya Rossi',
  email: 'maya.rossi@gmail.com',
  pictureUrl: null,
  createdAt: '2026-06-02T12:00:00Z',
};

/** A page whose cookies are these. Writes are kept so a test can read what the client set. */
function setup(cookie = '') {
  const page = { cookie, written: [] as string[] };
  const document = {
    get cookie() {
      return page.cookie;
    },
    set cookie(value: string) {
      page.written.push(value);
      if (value.includes('Max-Age=0')) page.cookie = '';
    },
  };
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: DOCUMENT, useValue: document },
    ],
  });
  return {
    api: TestBed.inject(AccountsClient),
    http: TestBed.inject(HttpTestingController),
    page,
  };
}

const signedIn = 'oggio.appearance=dark; __Host-oggio-account=1';
const pendingVersion = 'A'.repeat(64);

it('asks nothing for a browser that never signed in', async () => {
  const { api, http } = setup('oggio.appearance=dark');
  expect(api.account()).toBeUndefined();
  expect(await api.identify()).toBeNull();
  expect(api.account()).toBeNull();
  http.verify();
});

it('reads who is signed in once per page load', async () => {
  const { api, http } = setup(signedIn);
  const first = api.identify();
  const second = api.identify();
  http.expectOne({ method: 'GET', url: '/api/account' }).flush(maya);
  expect(await first).toEqual(maya);
  expect(await second).toEqual(maya);
  api.clearFailedRead();
  expect(await api.identify()).toEqual(maya);
  expect(api.account()).toEqual(maya);
  http.verify();
});

it('forgets the cached profile without a request when another tab removes the hint', async () => {
  const { api, http, page } = setup(signedIn);
  const first = api.identify();
  http.expectOne('/api/account').flush(maya);
  await first;
  page.cookie = '';
  expect(await api.identify()).toBeNull();
  expect(api.account()).toBeNull();
  http.verify();
});

for (const status of [200, 401]) {
  it(
    'ignores a late ' + status + ' from the previous session after another account opens',
    async () => {
      const { api, http, page } = setup(signedIn);
      const previous = api.identify();
      const pending = http.expectOne('/api/account');
      api.invalidate();
      const robin = { ...maya, name: 'Robin Chen', email: 'robin@example.com' };
      const fresh = api.identify();
      http.expectOne('/api/account').flush(robin);
      await fresh;
      if (status === 200) pending.flush(maya);
      else pending.flush(null, { status, statusText: 'Unauthorized' });
      await previous;
      expect(api.account()).toEqual(robin);
      expect(page.written).toEqual([]);
      http.verify();
    },
  );
}

it('treats an ended session as an anonymous browser and stops asking', async () => {
  const { api, http, page } = setup(signedIn);
  const read = api.identify();
  http.expectOne('/api/account').flush(null, { status: 401, statusText: 'Unauthorized' });
  expect(await read).toBeNull();
  expect(api.account()).toBeNull();
  expect(page.written).toEqual(['__Host-oggio-account=; Max-Age=0; Path=/; Secure; SameSite=Lax']);
  expect(await api.identify()).toBeNull();
  http.verify();
});

it('reports a failed read and reads again when asked', async () => {
  const { api, http } = setup(signedIn);
  const failed = api.identify();
  http.expectOne('/api/account').flush(null, { status: 503, statusText: 'Unavailable' });
  await expect(failed).rejects.toMatchObject({ status: 503 });
  expect(api.account()).toBeUndefined();
  await expect(api.identify()).rejects.toMatchObject({ status: 503 });
  http.verify();
  const again = api.identify(true);
  http.expectOne('/api/account').flush(maya);
  expect(await again).toEqual(maya);
});

it('shares a temporary failure on one page and allows one fresh read on the next', async () => {
  const { api, http } = setup(signedIn);
  const read = api.identify();
  http.expectOne('/api/account').flush(null, { status: 500, statusText: 'Server error' });
  await expect(read).rejects.toMatchObject({ status: 500 });
  expect(api.identify()).toBe(read);
  api.clearFailedRead();
  const next = api.identify();
  expect(api.identify()).toBe(next);
  http.expectOne('/api/account').flush(maya);
  expect(await next).toEqual(maya);
  http.verify();
});

it('starts an attempt with the mode and return address, and returns the address at Google', async () => {
  const { api, http } = setup();
  const started = api.start('sign-in', '/account');
  const request = http.expectOne({ method: 'POST', url: '/api/auth/google/start' });
  expect(request.request.body).toEqual({ mode: 'sign-in', returnTo: '/account', another: false });
  request.flush({ url: 'https://accounts.google.com/o/oauth2/v2/auth?state=abc' });
  expect(await started).toBe('https://accounts.google.com/o/oauth2/v2/auth?state=abc');

  const another = api.start('sign-in', undefined, pendingVersion);
  const second = http.expectOne('/api/auth/google/start');
  expect(second.request.body).toEqual({
    mode: 'sign-in',
    returnTo: null,
    another: true,
    pendingVersion,
  });
  second.flush({ url: 'https://accounts.google.com/o/oauth2/v2/auth?prompt=select_account' });
  await another;
  http.verify();
});

it('reads whether sign-in is on and the email that is waiting for a choice', async () => {
  const { api, http } = setup();
  const state = api.signInState();
  http.expectOne({ method: 'GET', url: '/api/auth/state' }).flush({
    configured: true,
    pendingEmail: maya.email,
    pendingExpiresInMs: 45_000,
    pendingVersion,
  });
  expect(await state).toEqual({
    configured: true,
    pendingEmail: maya.email,
    pendingExpiresInMs: 45_000,
    pendingVersion,
  });
});

it('makes the account from the waiting identity and then reads who signed in', async () => {
  const { api, http, page } = setup();
  expect(await api.identify()).toBeNull();
  const accepted = api.accept(pendingVersion);
  const request = http.expectOne({ method: 'POST', url: '/api/auth/pending/accept' });
  expect(request.request.body).toEqual({ pendingVersion });
  page.cookie = signedIn;
  request.flush({ next: '/setup/name' });
  expect(await accepted).toBe('/setup/name');
  const read = api.identify();
  http.expectOne('/api/account').flush(maya);
  expect(await read).toEqual(maya);
});

it('forgets a waiting identity with a beacon, which outlives the page', () => {
  const { api, http } = setup();
  const sent: [string, string][] = [];
  const document = TestBed.inject(DOCUMENT) as unknown as { defaultView: unknown };
  document.defaultView = {
    navigator: { sendBeacon: (url: string, body: Blob) => sent.push([url, body.type]) },
  };
  api.discard(pendingVersion);
  expect(sent).toEqual([['/api/auth/pending/discard', 'application/json']]);
  // Nothing is asked through the app's own client, so nothing waits for an answer.
  http.verify();
});

it('signs out with an empty POST and forgets the account', async () => {
  const { api, http, page } = setup(signedIn);
  const read = api.identify();
  http.expectOne('/api/account').flush(maya);
  await read;
  const signedOut = api.signOut();
  const request = http.expectOne({ method: 'POST', url: '/api/auth/sign-out' });
  expect(request.request.body).toBeNull();
  request.flush(null, { status: 204, statusText: 'No Content' });
  await signedOut;
  expect(api.account()).toBeNull();
  expect(page.cookie).toBe('');
  expect(await api.identify()).toBeNull();
  http.verify();
});

it('counts a session that had already ended as signed out', async () => {
  const { api, http } = setup(signedIn);
  const signedOut = api.signOut();
  http.expectOne('/api/auth/sign-out').flush(null, { status: 401, statusText: 'Unauthorized' });
  await signedOut;
  expect(api.account()).toBeNull();
});

it('stays signed in when signing out fails or takes over ten seconds', async () => {
  const { api, http } = setup(signedIn);
  const read = api.identify();
  http.expectOne('/api/account').flush(maya);
  await read;
  const failed = api.signOut();
  http.expectOne('/api/auth/sign-out').flush(null, { status: 503, statusText: 'Unavailable' });
  await expect(failed).rejects.toMatchObject({ status: 503 });
  expect(api.account()).toEqual(maya);

  vi.useFakeTimers();
  try {
    const slow = api.signOut();
    const waiting = expect(slow).rejects.toMatchObject({ name: 'TimeoutError' });
    http.expectOne('/api/auth/sign-out');
    await vi.advanceTimersByTimeAsync(10_000);
    await waiting;
    expect(api.account()).toEqual(maya);
  } finally {
    vi.useRealTimers();
  }
});

it('gives up on starting or finishing a sign-in after fifteen seconds', async () => {
  const { api, http } = setup();
  vi.useFakeTimers();
  try {
    const started = expect(api.start('sign-in')).rejects.toMatchObject({ name: 'TimeoutError' });
    http.expectOne('/api/auth/google/start');
    await vi.advanceTimersByTimeAsync(15_000);
    await started;

    const accepted = expect(api.accept(pendingVersion)).rejects.toMatchObject({
      name: 'TimeoutError',
    });
    http.expectOne('/api/auth/pending/accept');
    await vi.advanceTimersByTimeAsync(14_999);
    await vi.advanceTimersByTimeAsync(1);
    await accepted;
  } finally {
    vi.useRealTimers();
  }
});
