import {
  afterRenderEffect,
  Component,
  computed,
  ElementRef,
  input,
  model,
  viewChild,
} from '@angular/core';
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
  /** Focus a new summary when submitting a form fails. */
  readonly focusOnOpen = input(false);
  private readonly message = viewChild<ElementRef<HTMLElement>>('message');
  constructor() {
    afterRenderEffect(() => {
      if (this.focusOnOpen()) this.message()?.nativeElement.focus();
    });
  }
  /** A warning is a quiet note about answers: the design gives it no icon. */
  protected readonly icon = computed(
    () =>
      (
        ({
          info: 'info',
          success: 'check-circle',
          danger: 'alert-circle',
          warning: '',
        }) as const
      )[this.tone()],
  );
}
