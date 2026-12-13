import { Component, input, output } from '@angular/core';

@Component({
  selector: 'og-pagination',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './pagination.html',
})
export class Pagination {
  readonly label = input('Pagination');
  readonly pages =
    input.required<
      readonly { label: string; href?: string; current?: boolean; disabled?: boolean }[]
    >();
  readonly chosen = output<number>();
}
