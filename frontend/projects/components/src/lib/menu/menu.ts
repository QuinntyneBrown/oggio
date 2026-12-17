import { Button } from '../button/button';
import {
  Component,
  afterRenderEffect,
  input,
  output,
  signal,
  viewChild,
  viewChildren,
  ElementRef,
} from '@angular/core';
import { Icon, type IconName } from '../icon/icon';
export interface MenuItem {
  label: string;
  icon?: IconName;
  hint?: string;
  danger?: boolean;
  disabled?: boolean;
  shortcut?: string;
  divider?: boolean;
  /** Opens another page or a question, so the action ends with an arrow. */
  opens?: boolean;
}
@Component({
  styleUrl: './menu.scss',
  selector: 'og-menu',
  host: { class: 'og-ui' },
  imports: [Button, Icon],
  templateUrl: './menu.html',
})
export class Menu {
  readonly label = input('Actions');
  readonly compact = input(false);
  readonly items = input.required<readonly MenuItem[]>();
  readonly chosen = output<number>();
  protected readonly open = signal(false);
  private readonly trigger = viewChild.required<Button>('trigger');
  private readonly actions = viewChildren<ElementRef<HTMLButtonElement>>('action');
  private last = false;

  constructor() {
    afterRenderEffect(() => {
      if (this.open())
        this.actions()
          .at(this.last ? -1 : 0)
          ?.nativeElement.focus();
    });
  }

  protected show(last = false) {
    this.last = last;
    this.open.set(true);
  }
  protected close() {
    this.open.set(false);
    this.trigger().focus();
  }
  protected choose(i: number) {
    if (!this.items()[i].disabled) {
      this.close();
      this.chosen.emit(i);
    }
  }
  protected leave(e: FocusEvent) {
    if (!(e.currentTarget as Element).contains(e.relatedTarget as Node | null))
      this.open.set(false);
  }
  protected navigate(e: KeyboardEvent) {
    if (e.key === 'Escape' && this.open()) {
      e.stopPropagation();
      this.close();
      return;
    }
    const actions = this.actions();
    const n = actions.length;
    if (!n) return;
    const i = actions.findIndex((a) => a.nativeElement === e.target);
    if (!this.open()) {
      if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
        e.preventDefault();
        this.show(e.key === 'ArrowUp');
      }
      return;
    }
    let next: number;
    switch (e.key) {
      case 'Home':
        next = 0;
        break;
      case 'End':
        next = n - 1;
        break;
      case 'ArrowDown':
        next = (i + 1) % n;
        break;
      case 'ArrowUp':
        next = (i + n - 1) % n;
        break;
      default:
        return;
    }
    e.preventDefault();
    actions[next].nativeElement.focus();
  }
}
