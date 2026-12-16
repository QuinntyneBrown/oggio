// Acceptance Test
// Traces to: L2-005, L2-092, L2-007, L2-008, L2-010, L2-015, L2-020, L2-023, L2-065
// Description: Keep answers local to each question until a successful save.
import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideRouter, Router } from '@angular/router';
import { FAMILY, type Step } from '@oggio/api';
import { Wizard } from './wizard';

const first: Step = {
  key: 'name',
  kind: 'name',
  question: 'Your name?',
  options: null,
  optional: false,
  values: ['Ada'],
  percent: 6,
};
const next: Step = {
  ...first,
  key: 'location',
  kind: 'location',
  question: 'Where?',
  values: null,
};
async function start(step: Step, previous = first, edit = false) {
  const save = vi.fn().mockResolvedValue({ next: edit ? null : 'name', steps: [first] });
  const previewLocation = vi.fn().mockResolvedValue('Toronto');
  TestBed.configureTestingModule({
    providers: [
      provideRouter([
        { path: 'setup/:key', component: Wizard },
        { path: 'household', children: [] },
      ]),
      {
        provide: FAMILY,
        useValue: {
          save,
          previewLocation,
          state: () => ({ next: edit ? null : step.key, steps: [previous, step] }),
        },
      },
    ],
  });
  const harness = await RouterTestingHarness.create(
    '/setup/' + step.key + (edit ? '?from=household' : ''),
  );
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
it('restores and adjusts a walking limit in minutes', async () => {
  const { host, harness, save } = await start(
    { ...next, key: 'travel', kind: 'travel', question: "Furthest you'll travel", values: ['20'] },
    { ...first, key: 'cars', kind: 'choice', values: ['None'] },
  );
  const slider = host.querySelector<HTMLInputElement>('main input')!;
  expect(slider.value).toBe('20');
  slider.value = '15';
  slider.dispatchEvent(new Event('input'));
  harness.detectChanges();
  expect(host.textContent).toContain('walk to within 15 minutes');
  host.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
  expect(save).toHaveBeenCalledWith('travel', ['15'], false);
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
  expect(host.textContent).toContain('Type your city above');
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
  expect(TestBed.inject(Router).url).toBe('/setup/name');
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
it('restores a chip draft and submits only selected interests', async () => {
  sessionStorage.setItem('draft.child1-interests', JSON.stringify(['Dance']));
  const { save, host } = await start({
    ...next,
    key: 'child1-interests',
    kind: 'interests',
    options: ['Dance', 'Music'],
  });
  expect(button(host, 'Dance').getAttribute('aria-pressed')).toBe('true');
  button(host, 'Dance').click();
  button(host, 'Music').click();
  button(host, 'Continue').click();
  expect(save).toHaveBeenCalledWith('child1-interests', ['Music'], false);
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
  const { save, host, harness } = await start(next, first, true);
  const back = button(host, 'Back');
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

it('keeps a saved point on Continue and returns to Household', async () => {
  const values = ['45.42', '-75.7', 'America/Toronto'];
  const { save, host, harness } = await start({ ...next, values }, first, true);
  expect(host.querySelector<HTMLInputElement>('main input')!.placeholder).toBe('Saved location');
  host.querySelector('form')!.requestSubmit();
  await Promise.resolve();
  await harness.fixture.whenStable();
  expect(save).toHaveBeenCalledWith('location', values, true);
  expect(TestBed.inject(Router).url).toBe('/household');
});

it('keeps a rejected edit and submits it only once while retrying', async () => {
  const { save, harness, host } = await start(next, first, true);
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
  expect(router.url).toBe('/setup/location?from=household');

  let finish!: () => void;
  save.mockReturnValueOnce(new Promise((resolve) => (finish = () => resolve({ next: null }))));
  type('Toronto');
  form.requestSubmit();
  form.requestSubmit();
  harness.detectChanges();
  expect(save).toHaveBeenCalledTimes(2);
  expect(save).toHaveBeenLastCalledWith('location', ['Toronto'], true);
  expect(field.disabled).toBe(true);
  expect(button(host, 'Back').disabled).toBe(true);
  expect(host.querySelector('[role="alert"]')).toBeNull();
  finish();
  await Promise.resolve();
  await harness.fixture.whenStable();
  expect(router.url).toBe('/household');
  expect(sessionStorage.getItem('draft.edit.location')).toBeNull();
});

it('discards a typed edit and a late device reply after returning to Household', async () => {
  const locate = vi.fn();
  vi.stubGlobal('navigator', { geolocation: { getCurrentPosition: locate } });
  const { save, host, harness } = await start(next, first, true);
  const input = host.querySelector<HTMLInputElement>('main input')!;
  input.value = 'Toronto';
  input.dispatchEvent(new Event('input'));
  expect(sessionStorage.getItem('draft.edit.location')).toBe('["Toronto"]');
  button(host, 'Use my location').click();
  button(host, 'Back').click();
  await harness.fixture.whenStable();
  expect(TestBed.inject(Router).url).toBe('/household');
  expect(sessionStorage.getItem('draft.edit.location')).toBeNull();
  locate.mock.calls[0][0]({ coords: { latitude: 43.65432, longitude: -79.38123 } });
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
