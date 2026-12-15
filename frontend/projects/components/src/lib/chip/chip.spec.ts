import { TestBed } from '@angular/core/testing';
import { Chip } from './chip';
it('communicates the selected interest and requests a toggle on activation', async () => {
  const f = TestBed.createComponent(Chip);
  f.componentRef.setInput('selected', true);
  await f.whenStable();
  const button = f.nativeElement.querySelector('button');
  expect(button?.getAttribute('aria-pressed')).toBe('true');
  const toggle = vi.fn();
  f.componentInstance.toggled.subscribe(toggle);
  button.click();
  expect(toggle).toHaveBeenCalledOnce();
});
it.each([
  ['clears a clearable radio when it is chosen again', true, 1],
  ['leaves any other chosen radio alone', false, 0],
])('%s', async (_, clearable, times) => {
  const f = TestBed.createComponent(Chip);
  f.componentRef.setInput('mode', 'radio');
  f.componentRef.setInput('selected', true);
  f.componentRef.setInput('clearable', clearable);
  await f.whenStable();
  const toggled = vi.fn();
  f.componentInstance.toggled.subscribe(toggled);
  const radio: HTMLInputElement = f.nativeElement.querySelector('input');
  radio.click();
  await f.whenStable();
  expect(radio.checked).toBe(!clearable);
  expect(toggled).toHaveBeenCalledTimes(times);
});
