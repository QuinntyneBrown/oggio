import { Component, input, model, computed, viewChildren, ElementRef } from '@angular/core';

import type { TabItem } from '../navigation';
import { uniqueId } from '../unique-id';
@Component({
  styleUrl: './tabs.scss',
  selector: 'og-tabs',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './tabs.html',
})
export class Tabs {
  readonly items = input.required<readonly TabItem[]>();
  readonly label = input.required<string>();
  readonly selected = model(0);
  readonly segmented = input(false);
  /** Leave the panel out of the tab order when its first child is already a control. */
  readonly panelTabStop = input(true);
  protected readonly id = uniqueId();
  protected readonly active = computed(() => {
    const index = this.selected();
    return this.items()[index] && !this.items()[index].disabled
      ? index
      : this.items().findIndex((t) => !t.disabled);
  });
  private readonly buttons = viewChildren<ElementRef<HTMLButtonElement>>('tab');
  protected move(e: KeyboardEvent) {
    const enabled = this.buttons()
      .map((b) => b.nativeElement)
      .filter((b) => !b.disabled);
    const i = enabled.findIndex((b) => b === e.target);
    if (i < 0) return;
    const n = enabled.length;
    let next: number;
    switch (e.key) {
      case 'ArrowLeft':
        next = (i + n - 1) % n;
        break;
      case 'ArrowRight':
        next = (i + 1) % n;
        break;
      case 'Home':
        next = 0;
        break;
      case 'End':
        next = n - 1;
        break;
      default:
        return;
    }
    e.preventDefault();
    enabled[next].focus();
    enabled[next].click();
  }
}
