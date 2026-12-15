import { TestBed } from '@angular/core/testing';
import { Button } from './button';

it('uses primary by default and switches to the accent variant on request', async () => {
  const f = TestBed.createComponent(Button);
  await f.whenStable();
  const button: HTMLButtonElement = f.nativeElement.querySelector('button');
  expect(button.classList.contains('btn--primary')).toBe(true);

  f.componentRef.setInput('variant', 'accent');
  await f.whenStable();
  expect(button.classList.contains('btn--accent')).toBe(true);
  expect(button.classList.contains('btn--primary')).toBe(false);
});

it('blocks repeated submissions while saving', async () => {
  const f = TestBed.createComponent(Button);
  f.componentRef.setInput('disabled', true);
  await f.whenStable();
  expect(f.nativeElement.querySelector('button')?.disabled).toBe(true);
});

it('names the region a disclosure button controls', async () => {
  const f = TestBed.createComponent(Button);
  f.componentRef.setInput('expanded', false);
  f.componentRef.setInput('controls', 'filters');
  await f.whenStable();
  const button = f.nativeElement.querySelector('button');
  expect(button?.getAttribute('aria-expanded')).toBe('false');
  expect(button?.getAttribute('aria-controls')).toBe('filters');
  f.componentRef.setInput('controls', '');
  await f.whenStable();
  expect(button?.hasAttribute('aria-controls')).toBe(false);
});
