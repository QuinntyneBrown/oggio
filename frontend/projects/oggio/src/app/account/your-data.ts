import { formatDate } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  DestroyRef,
  LOCALE_ID,
  computed,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { Router } from '@angular/router';
import { ACCOUNTS, FAMILY, type DataExport } from '@oggio/api';
import { Alert, Appearance, Button, Dialog, Icon, Toast } from '@oggio/components';

interface Message {
  id: number;
  tone: 'success' | 'danger';
  text: string;
}

const failure = 'Couldn’t start your download. Please try again.';

/** L2-210 and L2-215: the family's copy of its data. It asks for nothing until activated. */
@Component({
  selector: 'og-your-data',
  imports: [Alert, Button, Dialog, Icon, Toast],
  templateUrl: './your-data.html',
  styleUrl: './your-data.scss',
})
export class YourData {
  readonly email = input.required<string>();
  /** Absent while no file can be asked for. */
  readonly state = input<DataExport>();

  private readonly accounts = inject(ACCOUNTS);
  private readonly router = inject(Router);
  private readonly locale = inject(LOCALE_ID);
  private readonly lifetime = inject(DestroyRef);
  private messageId = 0;
  private readonly family = inject(FAMILY);
  private readonly appearance = inject(Appearance);
  private readonly confirm = viewChild<Button>('confirm');
  private key = '';

  protected readonly asking = signal(false);
  protected readonly deleting = signal(false);
  protected readonly refused = signal(false);

  protected readonly requesting = signal(false);
  protected readonly message = signal<Message | undefined>(undefined);
  /** 12-hour, in the household's zone: the server sends its offset with the time (L2-215). */
  protected readonly time = computed(() => {
    const at = this.state()?.requestedAt;
    // Without one, such as a plain "Z", the time reads in this device's zone.
    const offset = at?.match(/[+-]\d\d:\d\d$/)?.[0].replace(':', '');
    return at ? formatDate(at, 'h:mm a', this.locale, offset) : '';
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

  protected ask() {
    this.refused.set(false);
    // One key for this question, so trying again can never delete twice (L2-218).
    this.key = crypto.randomUUID();
    this.asking.set(true);
  }

  protected async erase() {
    if (this.deleting()) return;
    this.deleting.set(true);
    this.refused.set(false);
    try {
      await this.accounts.deleteAccount(this.key);
    } catch (e) {
      this.deleting.set(false);
      if (e instanceof HttpErrorResponse && e.status === 401) {
        this.asking.set(false);
        this.accounts.invalidate();
        await this.router.navigate(['/sign-in'], {
          queryParams: { return: '/account' },
          replaceUrl: true,
        });
        return;
      }
      this.refused.set(true);
      setTimeout(() => this.confirm()?.focus());
      return;
    }
    // As after "Delete everything": nothing of the household stays in this browser (L2-071).
    this.family.invalidate();
    for (const key of Object.keys(sessionStorage))
      if (key.startsWith('draft.')) sessionStorage.removeItem(key);
    this.appearance.set('system');
    await this.router.navigate(['/'], { replaceUrl: true, info: 'deleted' });
  }

  private say(tone: Message['tone'], text: string) {
    this.message.set({ id: ++this.messageId, tone, text });
  }
}
