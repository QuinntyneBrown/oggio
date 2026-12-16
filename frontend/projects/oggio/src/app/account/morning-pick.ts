import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectorRef,
  Component,
  DestroyRef,
  DOCUMENT,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import {
  ACCOUNTS,
  type Delivery,
  type Preferences,
  pushSubscription,
  pushSupported,
  subscribePush,
} from '@oggio/api';
import { Select, Switch, Toast, Skeleton } from '@oggio/components';

type Choice = 'emailPick' | 'emailTime' | 'weeklyLookAhead';
/** What this browser says about notifications (L2-185). */
type Push = 'on' | 'off' | 'asking' | 'saving' | 'denied' | 'unsupported';
interface Message {
  id: number;
  tone: 'success' | 'danger' | 'warning';
  text: string;
}

/** L2-187: each choice saves on its own, at once. There is no Save button. */
@Component({
  imports: [Select, Switch, Toast, Skeleton],
  selector: 'og-morning-pick',
  host: { class: 'og-ui' },
  styleUrl: './morning-pick.scss',
  templateUrl: './morning-pick.html',
})
export class MorningPick {
  private readonly accounts = inject(ACCOUNTS);
  private readonly router = inject(Router);
  private readonly lifetime = inject(DestroyRef);
  private messageId = 0;
  private signingIn = false;
  private readonly changes = inject(ChangeDetectorRef);
  private readonly view = inject(DOCUMENT).defaultView;

  readonly email = input.required<string>();
  /** The server's answer, with any change still on its way. */
  protected readonly choices = signal<Preferences | undefined>(undefined);
  protected readonly offered = signal<Delivery | undefined>(undefined);
  protected readonly push = signal<Push>('off');
  private readonly asked = signal(false);
  protected readonly pushHint = computed(() => {
    switch (this.push()) {
      case 'on':
      case 'saving':
        return 'A nudge when today’s pick is ready, or changes';
      case 'asking':
        return 'Waiting for your browser…';
      case 'denied':
        return 'Blocked in this browser. Allow notifications for Oggio in your browser’s site settings.';
      case 'unsupported':
        return 'This browser can’t show notifications.';
      default:
        return this.asked()
          ? 'A nudge when today’s pick is ready, or changes'
          : 'Your browser will ask first';
    }
  });
  protected readonly saving = signal<ReadonlySet<Choice>>(new Set());
  protected readonly messages = signal<readonly Message[]>([]);
  protected readonly times = ['06:30', '07:00', '07:30', '08:00', '09:00'].map((value) => ({
    value,
    label: value,
  }));

  /** True once the read takes over 200 ms: a faster one never flashes a skeleton (L2-177). */
  protected readonly slow = signal(false);

  constructor() {
    void this.load();
  }

  /** Read on every visit, so a remembered answer is never shown. */
  private async load() {
    const timer = setTimeout(() => this.slow.set(true), 200);
    try {
      const [offered, choices] = await Promise.all([
        this.accounts.delivery(),
        this.accounts.preferences(),
      ]);
      // The browser is read first, so the switch never shows a state it has not confirmed.
      if (offered.pushKey) await this.readBrowser();
      this.offered.set(offered);
      this.choices.set(choices);
    } catch {
      // The section stays away. My Account explains nothing it cannot offer.
    } finally {
      clearTimeout(timer);
      this.slow.set(false);
    }
  }

  private async readBrowser() {
    const view = this.view;
    if (!view || !pushSupported(view)) return this.push.set('unsupported');
    const permission = view.Notification.permission;
    this.asked.set(permission !== 'default');
    if (permission === 'denied') return this.push.set('denied');
    const subscription = permission === 'granted' ? await pushSubscription(view) : null;
    this.push.set(subscription ? 'on' : 'off');
    // A new session takes over a subscription the browser still holds.
    if (subscription) await this.accounts.savePush(subscription.toJSON()).catch(() => undefined);
  }

  /** L2-185: permission is asked only when the switch is turned on, never on load. */
  protected async setPush(on: boolean) {
    const view = this.view;
    const key = this.offered()?.pushKey;
    if (!view || !key || this.push() !== (on ? 'off' : 'on')) return;
    const refocus = this.holdFocus();
    await (on ? this.turnOn(view, key) : this.turnOff());
    refocus();
  }

  private async turnOff() {
    const view = this.view!;
    this.push.set('saving');
    try {
      const subscription = await pushSubscription(view);
      if (subscription) {
        // The server first: a failure leaves the browser as it was.
        await this.accounts.deletePush(subscription.endpoint);
        await subscription.unsubscribe();
      }
      this.push.set('off');
      this.say('success');
    } catch (e) {
      await this.failedPush(e, 'on');
    }
  }

  private async turnOn(view: Window & typeof globalThis, key: string) {
    this.push.set('asking');
    // Draw it first: a browser may answer at once, and the switch must still return to off.
    this.changes.detectChanges();
    let subscription: PushSubscription | undefined;
    try {
      const permission = await view.Notification.requestPermission();
      this.asked.set(permission !== 'default');
      if (permission === 'denied') {
        this.say('warning', 'Notifications are blocked for Oggio in this browser.');
        return this.push.set('denied');
      }
      // A prompt that was only dismissed saves nothing and says nothing.
      if (permission !== 'granted') return this.push.set('off');
      subscription = await subscribePush(view, key);
      await this.accounts.savePush(subscription.toJSON());
      this.push.set('on');
      this.say('success');
    } catch (e) {
      await subscription?.unsubscribe().catch(() => undefined);
      await this.failedPush(e, 'off');
    }
  }

  private async failedPush(error: unknown, back: Push) {
    if (this.lifetime.destroyed) return;
    if (error instanceof HttpErrorResponse && error.status === 401) return this.toSignIn();
    this.push.set(back);
    this.say('danger');
  }

  protected async save<K extends Choice>(choice: K, value: Preferences[K]) {
    const before = this.choices();
    if (!before || this.saving().has(choice) || before[choice] === value) return;
    const refocus = this.holdFocus();
    this.show(choice, value);
    this.mark(choice, true);
    try {
      await this.accounts.savePreferences({ [choice]: value });
      this.say('success');
    } catch (e) {
      if (this.lifetime.destroyed) return;
      if (e instanceof HttpErrorResponse && e.status === 401) return this.toSignIn();
      this.show(choice, before[choice]);
      this.say('danger');
    } finally {
      this.mark(choice, false);
      refocus();
    }
  }

  protected dismiss(id: number) {
    this.messages.update((all) => all.filter((message) => message.id !== id));
  }

  /** Saving disables the control, which drops its focus. It gets it back with the answer (L2-195). */
  private holdFocus() {
    const document = this.view?.document;
    const held = document?.activeElement as HTMLElement | null | undefined;
    return () => {
      if (!held || !document || this.lifetime.destroyed) return;
      this.changes.detectChanges();
      if (document.activeElement === document.body && held.isConnected) held.focus();
    };
  }

  private show<K extends Choice>(choice: K, value: Preferences[K]) {
    this.choices.update((all) => all && { ...all, [choice]: value });
  }

  private mark(choice: Choice, on: boolean) {
    this.saving.update((all) => {
      const next = new Set(all);
      if (on) next.add(choice);
      else next.delete(choice);
      return next;
    });
  }

  private say(
    tone: Message['tone'],
    text = tone === 'success' ? 'Saved.' : 'Couldn’t save that. It’s back the way it was.',
  ) {
    if (this.lifetime.destroyed) return;
    this.messages.update((all) => [...all, { id: ++this.messageId, tone, text }]);
  }

  /** L2-175: a session that ended sends the visitor to sign in once. */
  private async toSignIn() {
    if (this.signingIn) return;
    this.signingIn = true;
    this.accounts.invalidate();
    await this.router.navigate(['/sign-in'], {
      queryParams: { return: '/account' },
      replaceUrl: true,
    });
  }
}
