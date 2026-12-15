import { Component, signal } from '@angular/core';
import { Toast } from '@oggio/components';

interface Notice {
  message: string;
  label?: string;
  action?: () => void;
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
        [duration]="item.action ? 10000 : 5000"
        (openChange)="notices.set([])"
        (activated)="activate(item)"
        >{{ item.message }}</og-toast
      >
    }
  `,
})
export class Feedback {
  protected readonly notices = signal<Notice[]>([]);
  show(message: string, label?: string, action?: () => void) {
    this.notices.set([{ message, label, action }]);
  }
  error(message: string) {
    this.notices.set([{ message, danger: true }]);
  }
  protected activate(item: Notice) {
    this.notices.set([]);
    item.action?.();
  }
}
