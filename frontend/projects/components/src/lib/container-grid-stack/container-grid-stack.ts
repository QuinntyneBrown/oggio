import { Component, input } from '@angular/core';

@Component({
  styleUrl: './container-grid-stack.scss',
  selector: 'og-container-grid-stack',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './container-grid-stack.html',
})
export class ContainerGridStack {
  readonly layout = input<
    | 'container'
    | 'grid'
    | 'stack'
    | 'cluster'
    | 'sidebar-layout'
    | 'today-grid'
    | 'month-layout'
    | 'time-grid'
    | 'person-grid'
  >('container');
  readonly narrow = input(false);
  readonly auto = input(false);
  readonly gap = input<'sm' | 'md' | 'lg'>('md');
}
