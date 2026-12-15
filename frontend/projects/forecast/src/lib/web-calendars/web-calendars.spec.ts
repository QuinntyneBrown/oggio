// Acceptance Test
// Traces to: L2-072
// Description: Public calendar access is optional and never sends typed input.
import { TestBed } from '@angular/core/testing';
import { WebCalendars } from './web-calendars';

afterEach(() => vi.unstubAllGlobals());

it('keeps public calendar access optional, never sends typed input and leaves local file handling available', async () => {
  const fetch = vi.fn((url: string) =>
    Promise.resolve(Response.json(url.includes('artsdata') ? { results: { bindings: [] } } : [])),
  );
  vi.stubGlobal('fetch', fetch);
  const view = TestBed.createComponent(WebCalendars);
  const host: HTMLElement = view.nativeElement;
  view.componentRef.setInput('visible', true);
  view.componentRef.setInput('days', 7);
  view.componentRef.setInput('homeZone', 'America/Toronto');
  view.componentRef.setInput('currentTime', Date.parse('2026-07-11T12:00:00Z'));
  const opened = vi.fn();
  const dismissed = vi.fn();
  view.componentInstance.opened.subscribe(opened);
  view.componentInstance.dismissed.subscribe(dismissed);
  await view.whenStable();
  const buttons = () => host.querySelectorAll<HTMLButtonElement>('button');
  expect(buttons()[0].disabled).toBe(true);
  expect(host.querySelector('input[type=file]')).toBeTruthy();
  const area = host.querySelector('select')!;
  area.selectedIndex = Array.from(area.options).findIndex(
    (option) => option.textContent.trim() === 'Calgary',
  );
  area.dispatchEvent(new Event('input'));
  area.dispatchEvent(new Event('change'));
  await view.whenStable();
  expect(buttons()[0].disabled).toBe(false);
  expect(host.textContent).toContain('IP address');
  expect(fetch).not.toHaveBeenCalled();
  buttons()[0].click();
  await vi.waitFor(() => expect(opened).toHaveBeenCalledOnce());
  expect(opened.mock.calls[0][0]).toMatchObject({
    area: 'Calgary',
    events: [],
    sources: expect.arrayContaining(['Artsdata', 'City of Calgary']),
  });
  expect(fetch).toHaveBeenCalledTimes(2);
  buttons()[1].click();
  expect(dismissed).toHaveBeenCalledOnce();
  view.destroy();
});
