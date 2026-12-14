// Acceptance Test
// Traces to: L2-087, L2-109
// Description: The switch is a named radio group whose selection follows the chosen appearance.
import { TestBed } from '@angular/core/testing';
import { Appearance } from './appearance';
import { AppearanceSwitch } from './appearance-switch';

async function render(compact: boolean) {
  const fixture = TestBed.createComponent(AppearanceSwitch);
  fixture.componentRef.setInput('compact', compact);
  await fixture.whenStable();
  const element: HTMLElement = fixture.nativeElement;
  return { fixture, element, radios: [...element.querySelectorAll('input')] };
}

beforeEach(() => {
  localStorage.clear();
  delete document.documentElement.dataset['appearance'];
});

it('offers Light, Dark and Auto with words, and chooses on change', async () => {
  const { fixture, element, radios } = await render(false);
  const group = element.querySelector('[role=radiogroup]')!;
  expect(group.getAttribute('aria-label')).toBe('Appearance');
  const words = [...element.querySelectorAll('label')].map((label) => label.textContent!.trim());
  expect(words).toEqual(['Light', 'Dark', 'Auto']);
  expect(radios.map((radio) => radio.checked)).toEqual([false, false, true]);
  expect(new Set(radios.map((radio) => radio.name)).size).toBe(1);
  radios[1].click();
  await fixture.whenStable();
  expect(TestBed.inject(Appearance).value()).toBe('dark');
  expect(radios[1].checked).toBe(true);
});

it('names each icon and keeps two switches in step', async () => {
  const compact = await render(true);
  const full = await render(false);
  expect(compact.element.textContent!.trim()).toBe('');
  expect(compact.radios.map((radio) => radio.getAttribute('aria-label'))).toEqual([
    'Light',
    'Dark',
    'Auto',
  ]);
  expect(compact.element.querySelectorAll('label')[2].title).toBe('Match this device');
  expect(compact.radios[0].name).not.toBe(full.radios[0].name);
  full.radios[0].click();
  await compact.fixture.whenStable();
  expect(compact.radios[0].checked).toBe(true);
});
