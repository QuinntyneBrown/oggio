// Acceptance Test
// Traces to: L2-033
import { TestBed } from '@angular/core/testing';
import { PickArt } from './pick-art';

it('keeps the illustration for remote or unavailable photos', async () => {
  const f = TestBed.createComponent(PickArt);
  f.componentRef.setInput('imagePath', 'https://example.org/photo.jpg');
  await f.whenStable();
  expect(f.nativeElement.querySelector('svg')).toBeTruthy();
  f.componentRef.setInput('imagePath', '/images/photo.jpg');
  await f.whenStable();
  const image = f.nativeElement.querySelector('img');
  expect(image.alt).toBe('');
  expect(image.getAttribute('src')).toBe('/images/photo.jpg');
  image.dispatchEvent(new Event('error'));
  await f.whenStable();
  expect(f.nativeElement.querySelector('svg')).toBeTruthy();
});
