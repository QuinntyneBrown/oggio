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
