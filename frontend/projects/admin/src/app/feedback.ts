import { Component, effect, signal } from '@angular/core';
import { Toast } from '@oggio/components';

interface Notice {
  message: string;
  label?: string;
  action?: () => void;
  expiresIn?: number;
  danger?: boolean;
}

@Component({
  selector: 'og-feedback',
  imports: [Toast],
  template: `
    @for (item of notices(); track item) {
      <og-toast
        [tone]="item.danger ? 'danger' : item.action ? 'info' : 'success'"
        [action]="item.label ?? ''"
        [duration]="item.expiresIn ? 0 : item.action ? 10000 : 5000"
        (openChange)="notices.set([])"
        (activated)="activate(item)"
        >{{ item.message }}</og-toast
      >
    }
  `,
})
export class Feedback {
  protected readonly notices = signal<Notice[]>([]);
  constructor() {
    // A server deadline continues even when hovering or focusing the toast.
    effect((cleanup) => {
      const deadline = this.notices()[0]?.expiresIn;
      if (!deadline) return;
      const timer = setTimeout(() => this.notices.set([]), deadline);
      cleanup(() => clearTimeout(timer));
    });
  }
  show(message: string, label?: string, action?: () => void, expiresIn?: number) {
    this.notices.set([{ message, label, action, expiresIn }]);
  }
  error(message: string) {
    this.notices.set([{ message, danger: true }]);
  }
  protected activate(item: Notice) {
    this.notices.set([]);
    item.action?.();
  }
}
