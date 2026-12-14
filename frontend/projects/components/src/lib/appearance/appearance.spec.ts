// Acceptance Test
// Traces to: L2-109
// Description: Choosing an appearance sets the root attribute and remembers Light or Dark.
import { TestBed } from '@angular/core/testing';
import { Appearance } from './appearance';

const root = document.documentElement;
const stored = () => localStorage.getItem('oggio.appearance');

beforeEach(() => {
  localStorage.clear();
  delete root.dataset['appearance'];
});
afterEach(() => vi.restoreAllMocks());

it('starts on Auto, or on the choice applied before the app booted', () => {
  expect(TestBed.inject(Appearance).value()).toBe('system');
  TestBed.resetTestingModule();
  root.dataset['appearance'] = 'dark';
  expect(TestBed.inject(Appearance).value()).toBe('dark');
});

it('applies and remembers Dark, and forgets it for Auto', () => {
  const appearance = TestBed.inject(Appearance);
  appearance.set('dark');
  expect(appearance.value()).toBe('dark');
  expect(root.dataset['appearance']).toBe('dark');
  expect(stored()).toBe('dark');
  appearance.set('system');
  expect(root.hasAttribute('data-appearance')).toBe(false);
  expect(stored()).toBeNull();
});

it('still applies a choice when storage is blocked', () => {
  vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
    throw new DOMException('blocked', 'SecurityError');
  });
  TestBed.inject(Appearance).set('light');
  expect(root.dataset['appearance']).toBe('light');
});
