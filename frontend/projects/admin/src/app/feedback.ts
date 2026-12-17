import { Component, effect, ElementRef, inject, output, signal } from '@angular/core';
import { Toast } from '@oggio/components';

interface Notice {
  message: string;
  label?: string;
  action?: () => void;
  expiresIn?: number;
  tone?: 'success' | 'danger';
}

@Component({
  selector: 'og-feedback',
  imports: [Toast],
  template: `
    @for (item of notices(); track item) {
      <og-toast
        [tone]="item.tone ?? (item.action ? 'info' : 'success')"
        [action]="item.label ?? ''"
        [duration]="item.expiresIn ? 0 : item.action ? 10000 : 5000"
        (openChange)="close()"
        (activated)="activate(item)"
        >{{ item.message }}</og-toast
      >
    }
  `,
})
export class Feedback {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly notices = signal<Notice[]>([]);
  /** The message closed while it held focus. The view chooses where focus goes next. */
  readonly focusLost = output<void>();
  constructor() {
    // A server deadline continues even when hovering or focusing the toast.
    effect((cleanup) => {
      const deadline = this.notices()[0]?.expiresIn;
      if (!deadline) return;
      const timer = setTimeout(() => this.close(), deadline);
      cleanup(() => clearTimeout(timer));
    });
  }
  show(message: string, label?: string, action?: () => void, expiresIn?: number) {
    this.notices.set([{ message, label, action, expiresIn }]);
  }
  /** Good news with somewhere to go next. */
  done(message: string, label: string, action: () => void) {
    this.notices.set([{ message, label, action, tone: 'success' }]);
  }
  error(message: string, label?: string, action?: () => void) {
    this.notices.set([{ message, label, action, tone: 'danger' }]);
  }
  protected close() {
    const focused = this.host.contains(document.activeElement);
    this.notices.set([]);
    if (focused) this.focusLost.emit();
  }
  protected activate(item: Notice) {
    this.notices.set([]);
    item.action?.();
  }
}
