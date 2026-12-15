import { Component, input } from '@angular/core';

/**
 * A subtle rounded panel drawn on the element that carries the attribute, so a `<search>`,
 * `<aside>`, `<nav>` or `<section>` keeps its landmark, name and headings. Unlike `og-card`
 * it has no border or shadow, and it leaves `display` and margins to the page.
 */
@Component({
  styleUrl: './panel.scss',
  selector: '[ogPanel]',
  host: {
    '[class.panel--sm]': "padding() === 'sm'",
    '[class.panel--lg]': "padding() === 'lg'",
    '[class.panel--from-lg]': "from() === 'lg'",
  },
  template: '<ng-content />',
})
export class Panel {
  /** Inner padding: `sm` for a compact toolbar, `lg` for a side column with room to spare. */
  readonly padding = input<'sm' | 'md' | 'lg'>('md');
  /** Set to `lg` for content that sits in the page below LG and becomes a panel from LG. */
  readonly from = input<'' | 'lg'>('');
}
