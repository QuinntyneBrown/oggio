import { Button } from '../button/button';
import { Component, input, model, output, computed } from '@angular/core';

export interface TableColumn {
  key: string;
  label: string;
  numeric?: boolean;
  sortable?: boolean;
}
export type TableRow = Readonly<Record<string, string | number | null>>;
@Component({
  styleUrl: './table.scss',
  selector: 'og-table',
  host: { class: 'og-ui' },
  imports: [Button],
  templateUrl: './table.html',
})
export class Table {
  readonly caption = input.required<string>();
  readonly columns = input.required<readonly TableColumn[]>();
  readonly rows = input.required<readonly TableRow[]>();
  readonly action = input('');
  readonly activated = output<TableRow>();
  readonly selected = input<TableRow>();
  readonly sort = model<{ key: string; direction: 'ascending' | 'descending' }>();
  protected order(key: string) {
    const old = this.sort();
    this.sort.set({
      key,
      direction: old?.key === key && old.direction === 'ascending' ? 'descending' : 'ascending',
    });
  }
  protected sorted = computed(() => {
    const sort = this.sort();
    if (!sort) return this.rows();
    const collator = new Intl.Collator(undefined, { numeric: true });
    return [...this.rows()].sort((a, b) => {
      const x = a[sort.key],
        y = b[sort.key];
      return (
        (sort.direction === 'ascending' ? 1 : -1) *
        (typeof x === 'number' && typeof y === 'number'
          ? x - y
          : collator.compare(String(x ?? ''), String(y ?? '')))
      );
    });
  });
}
