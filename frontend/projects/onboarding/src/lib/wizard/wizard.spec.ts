// Acceptance Test
// Traces to: L2-005, L2-092, L2-007, L2-008, L2-010, L2-017, L2-020, L2-023, L2-230
// Description: Keep answers local to each question until a successful save.
import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideRouter, Router } from '@angular/router';
import { FAMILY, setupGroupKey, setupProgress, setupRoute, type Step } from '@oggio/api';
import { Wizard } from './wizard';

const first: Step = {
  key: 'faith',
  kind: 'choice',
  question: 'Faith?',
  options: ['Catholic', 'Buddhist'],
  optional: true,
  values: [],
  percent: 6,
};
const next: Step = {
  ...first,
  key: 'location',
  kind: 'location',
  options: null,
  optional: false,
  question: 'Where?',
  values: null,
};
async function start(step: Step) {
  const save = vi.fn().mockResolvedValue({ next: 'driving', steps: [first, next] });
  const previewLocation = vi.fn().mockResolvedValue('Toronto');
  TestBed.configureTestingModule({
    providers: [
      provideRouter([
        { path: 'setup/:key', component: Wizard },
        { path: '', pathMatch: 'full', children: [] },
      ]),
      {
        provide: FAMILY,
        useValue: {
          save,
          previewLocation,
          state: () => ({ next: step.key, steps: step.key === first.key ? [step] : [first, step] }),
        },
      },
    ],
  });
  const harness = await RouterTestingHarness.create('/setup/' + step.key);
  return { save, previewLocation, harness, host: harness.routeNativeElement! };
}
function button(host: HTMLElement, name: string) {
  const match = [...host.querySelectorAll('button')].find(
    (item) => (item.getAttribute('aria-label') ?? item.textContent).trim() === name,
  );
  if (!match) throw new Error('Missing button ' + name);
  return match;
}
afterEach(() => {
  sessionStorage.clear();
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});
it('resolves individual field cursors without exposing an individual route', () => {
  for (const key of ['name', 'home']) expect(setupGroupKey(key)).toBe('about');
  for (const key of ['cars', 'travel', 'drive']) expect(setupGroupKey(key)).toBe('driving');
  expect(setupGroupKey('child10-name')).toBe('children');
  expect(setupGroupKey('partner-age')).toBe('partner');
  expect(setupGroupKey('not-a-question')).toBeNull();
  expect(setupRoute({ next: 'partner-age', steps: [], returnToHousehold: true })).toEqual([
    '/household/edit',
    'partner',
  ]);
  expect(setupRoute({ next: null, steps: [] })).toEqual(['/today']);
  expect(setupProgress({ next: 'driving', steps: [] }, 'travel')).toMatchObject({
    number: 4,
    total: 5,
    previous: 'location',
  });
});
it('sends only rounded device coordinates and a zone', async () => {
  const locate = vi.fn();
  vi.stubGlobal('navigator', { geolocation: { getCurrentPosition: locate } });
  const { save, previewLocation, host, harness } = await start(next);
  button(host, 'Use my location').click();
  expect(locate.mock.calls[0][2]).toMatchObject({ timeout: 10000 });
  await locate.mock.calls[0][0]({ coords: { latitude: 43.65432, longitude: -79.38123 } });
  harness.detectChanges();
  expect(previewLocation).toHaveBeenCalledWith([
    '43.65',
    '-79.38',
    Intl.DateTimeFormat().resolvedOptions().timeZone,
  ]);
  expect(host.textContent).toContain('Found you near Toronto');
  expect(save).not.toHaveBeenCalled();
  host.querySelector('form')!.requestSubmit();
  expect(save).toHaveBeenCalledWith('location', {
    point: ['43.65', '-79.38', Intl.DateTimeFormat().resolvedOptions().timeZone],
  });
});
it('times out both a silent browser and a stalled preview without disrupting the next attempt', async () => {
  const locate = vi.fn();
  vi.stubGlobal('navigator', { geolocation: { getCurrentPosition: locate } });
  const { host, previewLocation, harness } = await start(next);
  const first = new AbortController();
  const second = new AbortController();
  const timeout = vi
    .spyOn(AbortSignal, 'timeout')
    .mockReturnValueOnce(first.signal)
    .mockReturnValueOnce(second.signal);
  const device = button(host, 'Use my location');
  const position = { coords: { latitude: 43.65, longitude: -79.38 } };
  device.click();
  expect(timeout).toHaveBeenCalledWith(10000);
  first.abort();
  harness.detectChanges();
  expect(host.textContent).toContain('Type your city instead');
  expect(host.querySelector<HTMLInputElement>('main input')!.disabled).toBe(false);
  device.click();
  await locate.mock.calls[0][0](position);
  expect(previewLocation).not.toHaveBeenCalled();
  let reply!: (place: string) => void;
  previewLocation.mockReturnValueOnce(new Promise<string>((resolve) => (reply = resolve)));
  const pending = locate.mock.calls[1][0](position);
  second.abort();
  harness.detectChanges();
  expect(device.disabled).toBe(false);
  const field = host.querySelector<HTMLInputElement>('main input')!;
  field.value = 'Ottawa';
  field.dispatchEvent(new Event('input'));
  reply('Toronto');
  await pending;
  harness.detectChanges();
  expect(field.value).toBe('Ottawa');
  expect(sessionStorage.getItem('draft.location')).toBe('["Ottawa"]');
  expect(host.textContent).not.toContain('Found you near');
});
it('ignores a delayed device position after going back', async () => {
  const locate = vi.fn();
  vi.stubGlobal('navigator', { geolocation: { getCurrentPosition: locate } });
  const { save, previewLocation, harness, host } = await start(next);
  button(host, 'Use my location').click();
  button(host, 'Back to the previous question').click();
  await harness.fixture.whenStable();
  expect(TestBed.inject(Router).url).toBe('/setup/faith');
  locate.mock.calls[0][0]({ coords: { latitude: 43.65432, longitude: -79.38123 } });
  expect(previewLocation).not.toHaveBeenCalled();
  expect(save).not.toHaveBeenCalled();
});
it('offers manual entry without a device action when geolocation is unsupported', async () => {
  vi.stubGlobal('navigator', {});
  const { host } = await start(next);
  expect(host.textContent).not.toContain('Use my location');
  expect(host.querySelector<HTMLInputElement>('main input')?.autocomplete).toBe('postal-code');
});
it('ignores a late city preview after leaving the question', async () => {
  const locate = vi.fn();
  vi.stubGlobal('navigator', { geolocation: { getCurrentPosition: locate } });
  const { previewLocation, save, harness, host } = await start(next);
  let resolve!: (value: string) => void;
  previewLocation.mockReturnValueOnce(new Promise<string>((done) => (resolve = done)));
  button(host, 'Use my location').click();
  const pending = locate.mock.calls[0][0]({ coords: { latitude: 43.65, longitude: -79.38 } });
  button(host, 'Back to the previous question').click();
  await harness.fixture.whenStable();
  resolve('Toronto');
  await pending;
  expect(sessionStorage.getItem('draft.name')).toBeNull();
  expect(host.textContent).not.toContain('Toronto');
  expect(save).not.toHaveBeenCalled();
});
it('restores a faith draft, changes it and sends the selected answer', async () => {
  sessionStorage.setItem('draft.faith', JSON.stringify(['Catholic']));
  const { save, host, harness } = await start(first);
  const radios = host.querySelectorAll<HTMLInputElement>('main input[type=radio]');
  expect(radios[0].checked).toBe(true);
  radios[1].click();
  harness.detectChanges();
  button(host, 'Continue').click();
  expect(save).toHaveBeenCalledWith('faith', { faith: 'Buddhist' });
});
it('keeps an unsaved answer visible after a rejected save', async () => {
  const { save, harness, host } = await start(next);
  save.mockRejectedValue(new Error('offline'));
  const input = host.querySelector<HTMLInputElement>('main input')!;
  const submit = button(host, 'Continue');
  expect(submit.disabled).toBe(true);
  input.value = 'Toronto';
  input.dispatchEvent(new Event('input'));
  harness.detectChanges();
  expect(submit.disabled).toBe(false);
  submit.click();
  await Promise.resolve();
  await harness.fixture.whenStable();
  expect(host.textContent).toContain('Couldn’t save');
  expect(input.value).toBe('Toronto');
});

it('shows the pending device lookup and allows typing after permission is denied', async () => {
  const locate = vi.fn();
  vi.stubGlobal('navigator', { geolocation: { getCurrentPosition: locate } });
  const { save, host, harness } = await start(next);
  const back = button(host, 'Back to the previous question');
  const device = button(host, 'Use my location');
  const submit = button(host, 'Continue');
  device.click();
  harness.detectChanges();
  expect(device.disabled).toBe(true);
  expect(device.textContent).toContain('Finding you');
  expect(submit.disabled).toBe(true);
  expect(back.disabled).toBe(false);
  locate.mock.calls[0][1]();
  harness.detectChanges();
  expect(host.querySelector('[role="alert"]')?.textContent).toContain('Type your city');
  expect(host.querySelector<HTMLInputElement>('main input')!.disabled).toBe(false);
  expect(save).not.toHaveBeenCalled();
});

it('keeps a saved point on Continue and moves on to Getting about', async () => {
  const values = ['45.42', '-75.7', 'America/Toronto'];
  const { save, host, harness } = await start({ ...next, values });
  expect(host.querySelector<HTMLInputElement>('main input')!.placeholder).toBe('Saved location');
  host.querySelector('form')!.requestSubmit();
  await Promise.resolve();
  await harness.fixture.whenStable();
  expect(save).toHaveBeenCalledWith('location', { point: values });
  expect(TestBed.inject(Router).url).toBe('/setup/driving');
});

it('keeps a rejected location and submits it only once while retrying', async () => {
  const { save, harness, host } = await start(next);
  const router = TestBed.inject(Router);
  const form = host.querySelector('form')!;
  const field = host.querySelector<HTMLInputElement>('main input')!;
  const type = (text: string) => {
    field.value = text;
    field.dispatchEvent(new Event('input'));
    harness.detectChanges();
  };
  const detail = 'Enter a city or postal code.';
  save.mockRejectedValueOnce(new HttpErrorResponse({ status: 400, error: { detail } }));
  type('Unknown');
  form.requestSubmit();
  await harness.fixture.whenStable();
  expect(host.querySelector('[role="alert"]')?.textContent).toContain(detail);
  expect(field.value).toBe('Unknown');
  expect(field.disabled).toBe(false);
  expect(router.url).toBe('/setup/location');

  let finish!: () => void;
  save.mockReturnValueOnce(new Promise((resolve) => (finish = () => resolve({ next: 'driving' }))));
  type('Toronto');
  form.requestSubmit();
  form.requestSubmit();
  harness.detectChanges();
  expect(save).toHaveBeenCalledTimes(2);
  expect(save).toHaveBeenLastCalledWith('location', { place: 'Toronto' });
  expect(field.disabled).toBe(true);
  expect(button(host, 'Back to the previous question').disabled).toBe(true);
  expect(host.querySelector('[role="alert"]')).toBeNull();
  finish();
  await Promise.resolve();
  await harness.fixture.whenStable();
  expect(router.url).toBe('/setup/driving');
  expect(sessionStorage.getItem('draft.location')).toBeNull();
});

it('keeps a typed draft and ignores a late device reply after returning to Faith', async () => {
  const locate = vi.fn();
  vi.stubGlobal('navigator', { geolocation: { getCurrentPosition: locate } });
  const { save, host, harness } = await start(next);
  const input = host.querySelector<HTMLInputElement>('main input')!;
  input.value = 'Toronto';
  input.dispatchEvent(new Event('input'));
  button(host, 'Use my location').click();
  button(host, 'Back to the previous question').click();
  await harness.fixture.whenStable();
  expect(TestBed.inject(Router).url).toBe('/setup/faith');
  locate.mock.calls[0][0]({ coords: { latitude: 43.65432, longitude: -79.38123 } });
  expect(sessionStorage.getItem('draft.location')).toBe('["Toronto"]');
  expect(save).not.toHaveBeenCalled();
});
it('keeps the answer and saves it once when a retry is allowed after too many saves', async () => {
  const { save, harness, host } = await start(next);
  const input = host.querySelector<HTMLInputElement>('main input')!;
  input.value = 'Toronto';
  input.dispatchEvent(new Event('input'));
  harness.detectChanges();
  const detail = 'Too many changes. Try again in a moment.';
  save.mockRejectedValueOnce(new HttpErrorResponse({ status: 429, error: { detail } }));
  button(host, 'Continue').click();
  await Promise.resolve();
  await harness.fixture.whenStable();
  harness.detectChanges();
  expect(host.textContent).toContain(detail);
  expect(host.querySelector('[aria-invalid="true"]')).toBeNull();
  expect(input.value).toBe('Toronto');
  expect(input.disabled).toBe(false);
  expect(save).toHaveBeenCalledTimes(1);

  save.mockResolvedValueOnce({ next: null });
  button(host, 'Continue').click();
  await harness.fixture.whenStable();
  expect(save).toHaveBeenCalledTimes(2);
  expect(save.mock.calls.map(([, values]) => values)).toEqual([
    { place: 'Toronto' },
    { place: 'Toronto' },
  ]);
});

it.each(['{', '{"text":"old"}', '[null]', '[]'])(
  'restores the saved location when a draft is unreadable (%s)',
  async (raw) => {
    sessionStorage.setItem('draft.location', raw);
    sessionStorage.setItem('draft.faith', JSON.stringify(['Catholic']));
    const { save, host } = await start({ ...next, values: ['Ottawa'] });
    expect(host.querySelector<HTMLInputElement>('main input')!.value).toBe('Ottawa');
    expect(sessionStorage.getItem('draft.location')).toBeNull();
    expect(sessionStorage.getItem('draft.faith')).toBe('["Catholic"]');
    expect(save).not.toHaveBeenCalled();
  },
);

it('keeps a deliberately cleared faith empty after reloading a saved choice', async () => {
  sessionStorage.setItem('draft.faith', '[]');
  const { host, save } = await start({ ...first, values: ['Catholic'] });
  expect(host.querySelector('main input[type=radio]:checked')).toBeNull();
  expect(button(host, 'Continue').disabled).toBe(true);
  expect(button(host, 'Skip this question').disabled).toBe(false);
  expect(sessionStorage.getItem('draft.faith')).toBe('[]');
  expect(save).not.toHaveBeenCalled();
});
