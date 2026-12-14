// Acceptance Test
// Traces to: L2-005, L2-007, L2-065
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
          state: () => ({ next: edit ? null : step.key, steps: [previous, step] }),
        },
      },
    ],
  });
  const harness = await RouterTestingHarness.create(
    '/setup/' + step.key + (edit ? '?from=household' : ''),
  );
  return { save, harness, host: harness.routeNativeElement! };
}
afterEach(() => {
  sessionStorage.clear();
  vi.unstubAllGlobals();
});
it('restores and adjusts a walking limit in minutes', async () => {
  const { host, harness, save } = await start(
    { ...next, key: 'travel', kind: 'travel', question: "Furthest you'll travel", values: ['20'] },
    { ...first, key: 'cars', kind: 'choice', values: ['None'] },
  );
  const slider = host.querySelector('input')!;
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
  const { save, host } = await start(next);
  host.querySelectorAll('button')[1].click();
  locate.mock.calls[0][0]({ coords: { latitude: 43.65432, longitude: -79.38123 } });
  expect(save).toHaveBeenCalledWith(
    'location',
    ['43.65', '-79.38', Intl.DateTimeFormat().resolvedOptions().timeZone],
    false,
  );
});
it('ignores a delayed device position after going back', async () => {
  const locate = vi.fn();
  vi.stubGlobal('navigator', { geolocation: { getCurrentPosition: locate } });
  const { save, harness, host } = await start(next);
  host.querySelectorAll('button')[1].click();
  host.querySelector('button')!.click();
  await harness.fixture.whenStable();
  expect(TestBed.inject(Router).url).toBe('/setup/name');
  locate.mock.calls[0][0]({ coords: { latitude: 43.65432, longitude: -79.38123 } });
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
  const buttons = host.querySelectorAll('button');
  expect(buttons[1].getAttribute('aria-pressed')).toBe('true');
  buttons[1].click();
  buttons[2].click();
  buttons[3].click();
  expect(save).toHaveBeenCalledWith('child1-interests', ['Music'], false);
});
it('keeps an unsaved answer visible after a rejected save', async () => {
  const { save, harness, host } = await start(next);
  save.mockRejectedValue(new Error('offline'));
  const input = host.querySelector('input')!;
  const submit = host.querySelector<HTMLButtonElement>('button[type="submit"]')!;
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
  const [back, device, submit] = host.querySelectorAll('button');
  device.click();
  harness.detectChanges();
  expect(device.disabled).toBe(true);
  expect(device.textContent).toContain('Finding you');
  expect(submit.disabled).toBe(true);
  expect(back.disabled).toBe(false);
  locate.mock.calls[0][1]();
  harness.detectChanges();
  expect(host.querySelector('[role="alert"]')?.textContent).toContain('Type your city');
  expect(host.querySelector('input')!.disabled).toBe(false);
  expect(save).not.toHaveBeenCalled();
});

it('keeps a saved point on Continue and returns to Household', async () => {
  const values = ['45.42', '-75.7', 'America/Toronto'];
  const { save, host, harness } = await start({ ...next, values }, first, true);
  expect(host.querySelector('input')!.placeholder).toBe('Saved location');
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
  const field = host.querySelector('input')!;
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
  expect(host.querySelector<HTMLButtonElement>('button[aria-label="Back"]')?.disabled).toBe(true);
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
  const input = host.querySelector('input')!;
  input.value = 'Toronto';
  input.dispatchEvent(new Event('input'));
  expect(sessionStorage.getItem('draft.edit.location')).toBe('["Toronto"]');
  host.querySelectorAll('button')[1].click();
  host.querySelector('button')!.click();
  await harness.fixture.whenStable();
  expect(TestBed.inject(Router).url).toBe('/household');
  expect(sessionStorage.getItem('draft.edit.location')).toBeNull();
  locate.mock.calls[0][0]({ coords: { latitude: 43.65432, longitude: -79.38123 } });
  expect(save).not.toHaveBeenCalled();
});
