import {
  Component,
  input,
  model,
  output,
  computed,
  signal,
  afterRenderEffect,
} from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  selector: 'og-toast',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './toast.html',
})
export class Toast {
  readonly tone = input<'info' | 'success' | 'danger' | 'warning'>('info');
  readonly open = model(true);
  readonly heading = input('');
  readonly dismissible = input(true);
  protected icon = computed(
    () =>
      (
        ({
          info: 'info',
          success: 'check-circle',
          danger: 'alert-circle',
          warning: 'alert-triangle',
        }) as const
      )[this.tone()],
  );
  readonly top = input(false);
  readonly duration = input(5000);
  readonly action = input('');
  readonly activated = output<void>();
  protected hover = signal(false);
  protected focus = signal(false);
  constructor() {
    afterRenderEffect((cleanup) => {
      if (!this.open()) {
        this.hover.set(false);
        this.focus.set(false);
        return;
      }
      if (
        this.tone() === 'danger' ||
        this.action() ||
        this.hover() ||
        this.focus() ||
        this.duration() <= 0
      )
        return;
      const timer = setTimeout(() => this.open.set(false), this.duration());
      cleanup(() => clearTimeout(timer));
    });
  }
}
