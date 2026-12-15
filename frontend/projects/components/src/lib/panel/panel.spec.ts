import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Panel } from './panel';

@Component({
  imports: [Panel],
  template: `
    <search ogPanel padding="sm" aria-label="Find outings"><p>Filters</p></search>
    <nav ogPanel padding="lg" from="lg" aria-labelledby="other"><h2 id="other">Other</h2></nav>
    <aside ogPanel><h2>Key</h2></aside>
  `,
})
class Host {}

it('styles the landmark itself and keeps its name and content', async () => {
  const f = TestBed.createComponent(Host);
  await f.whenStable();
  const el = f.nativeElement as HTMLElement;
  const search = el.querySelector('search')!;
  expect(search.getAttribute('aria-label')).toBe('Find outings');
  expect(search.className).toBe('panel--sm');
  expect(search.firstElementChild?.tagName).toBe('P');
  const nav = el.querySelector('nav')!;
  expect(nav.getAttribute('aria-labelledby')).toBe('other');
  expect([...nav.classList]).toEqual(['panel--lg', 'panel--from-lg']);
  expect(nav.querySelector('h2')?.textContent).toBe('Other');
  expect(el.querySelector('aside')!.className).toBe('');
});
