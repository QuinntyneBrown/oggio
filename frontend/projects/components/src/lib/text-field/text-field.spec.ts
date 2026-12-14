import { TestBed } from '@angular/core/testing';
import { TextField } from './text-field';

it('renders a plain field without an icon or extra description', async () => {
  const f = TestBed.createComponent(TextField);
  await f.whenStable();
  const host: HTMLElement = f.nativeElement;
  const input = host.querySelector('input')!;
  expect(host.querySelector('.search')).toBeNull();
  expect(input.hasAttribute('aria-describedby')).toBe(false);
  expect(input.hasAttribute('spellcheck')).toBe(false);
});

it('draws a leading search icon and keeps the label, hint and typed value', async () => {
  const f = TestBed.createComponent(TextField);
  f.componentRef.setInput('type', 'search');
  f.componentRef.setInput('icon', 'search');
  f.componentRef.setInput('label', 'Search outings');
  f.componentRef.setInput('describedBy', 'local-search');
  f.componentRef.setInput('spellcheck', false);
  await f.whenStable();
  const host: HTMLElement = f.nativeElement;
  const input = host.querySelector<HTMLInputElement>('.search input[type=search]')!;
  expect(host.querySelector('.search svg[aria-hidden=true]')).toBeTruthy();
  expect(input.getAttribute('aria-label')).toBe('Search outings');
  expect(input.getAttribute('aria-describedby')).toBe('local-search');
  expect(input.getAttribute('spellcheck')).toBe('false');
  input.value = 'choir';
  input.dispatchEvent(new Event('input'));
  expect(f.componentInstance.value()).toBe('choir');
});
