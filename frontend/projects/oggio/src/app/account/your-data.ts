import { formatDate } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, LOCALE_ID, computed, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ACCOUNTS, type DataExport } from '@oggio/api';
import { Alert, Button, Icon, Toast } from '@oggio/components';

interface Message {
  id: number;
  tone: 'success' | 'danger';
  text: string;
}

const failure = 'Couldn’t start your download. Please try again.';

/** L2-210 and L2-215: the family's copy of its data. It asks for nothing until activated. */
@Component({
  selector: 'og-your-data',
  imports: [Alert, Button, Icon, Toast],
  templateUrl: './your-data.html',
  styleUrl: './your-data.scss',
})
export class YourData {
  readonly email = input.required<string>();
  readonly state = input.required<DataExport>();

  private readonly accounts = inject(ACCOUNTS);
  private readonly router = inject(Router);
  private readonly locale = inject(LOCALE_ID);
  private readonly lifetime = inject(DestroyRef);
  private messageId = 0;

  protected readonly requesting = signal(false);
  protected readonly message = signal<Message | undefined>(undefined);
  /** 12-hour, in this device's time zone. */
  protected readonly time = computed(() => {
    const at = this.state().requestedAt;
    return at ? formatDate(at, 'h:mm a', this.locale) : '';
  });

  protected async request() {
    if (this.requesting()) return;
    this.requesting.set(true);
    this.message.set(undefined);
    try {
      const already = await this.accounts.requestExport();
      if (this.lifetime.destroyed) return;
      this.say(
        'success',
        already
          ? 'We’re already getting your file ready. Check your email within the hour.'
          : 'Getting your file ready. We’ll email it to you within an hour.',
      );
    } catch (e) {
      if (this.lifetime.destroyed) return;
      const status = e instanceof HttpErrorResponse ? e.status : 0;
      if (status === 401) {
        this.accounts.invalidate();
        await this.router.navigate(['/sign-in'], {
          queryParams: { return: '/account' },
          replaceUrl: true,
        });
        return;
      }
      this.say(
        'danger',
        status === 429
          ? 'You’ve asked for your data a few times today. Try again tomorrow.'
          : failure,
      );
    } finally {
      this.requesting.set(false);
    }
  }

  private say(tone: Message['tone'], text: string) {
    this.message.set({ id: ++this.messageId, tone, text });
  }
}
