import { Component, input, model, computed } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  styleUrl: './alert.scss',
  selector: 'og-alert',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './alert.html',
})
export class Alert {
  readonly tone = input<'info' | 'success' | 'danger' | 'warning'>('info');
  readonly open = model(true);
  readonly heading = input('');
  readonly dismissible = input(false);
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
}
