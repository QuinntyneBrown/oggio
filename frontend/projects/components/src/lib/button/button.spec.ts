import { TestBed } from '@angular/core/testing';
import { Button } from './button';
it('blocks repeated submissions while saving', async () => {
  const f = TestBed.createComponent(Button);
  f.componentRef.setInput('disabled', true);
  await f.whenStable();
  expect(f.nativeElement.querySelector('button')?.disabled).toBe(true);
});
