import { TestBed } from '@angular/core/testing';
import { App } from './app';
it('identifies the app', async () => {
  const fixture = TestBed.createComponent(App);
  await fixture.whenStable();
  expect(fixture.nativeElement.textContent).toContain('Oggio');
});
