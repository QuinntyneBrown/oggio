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
  private signingIn = false;
  private readonly changes = inject(ChangeDetectorRef);
  private readonly document = inject(DOCUMENT);
  private readonly view = this.document.defaultView;

  readonly email = input.required<string>();
  /** The server's answer, with any change still on its way. */
  protected readonly choices = signal<(Preferences & Delivery) | undefined>(undefined);
  protected readonly push = signal<Push>('off');
  private readonly asked = signal(false);
  protected readonly pushHint = computed(() => {
    const ready = 'A nudge when today’s pick is ready, or changes';
    switch (this.push()) {
      case 'on':
      case 'saving':
        return ready;
      case 'asking':
        return 'Waiting for your browser…';
      case 'denied':
        return 'Blocked in this browser. Allow notifications for Oggio in your browser’s site settings.';
      case 'unsupported':
        return 'This browser can’t show notifications.';
      default:
        return this.asked() ? ready : 'Your browser will ask first';
    }
  });
  protected readonly saving = signal<Record<Choice, boolean>>({
    emailPick: false,
    emailTime: false,
    weeklyLookAhead: false,
  });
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
      if (offered.email || offered.pushKey) this.choices.set({ ...choices, ...offered });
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
    const key = this.choices()?.pushKey;
    if (!view || !key || this.push() !== (on ? 'off' : 'on')) return;
    const refocus = this.holdFocus();
    let created: PushSubscription | undefined;
    try {
      if (on) {
        this.push.set('asking');
        this.changes.detectChanges();
        const permission = await view.Notification.requestPermission();
        this.asked.set(permission !== 'default');
        if (permission === 'denied') {
          this.say('warning', 'Notifications are blocked for Oggio in this browser.');
          return this.push.set('denied');
        }
        if (permission !== 'granted') return this.push.set('off');
        created = await subscribePush(view, key);
        await this.accounts.savePush(created.toJSON());
      } else {
        this.push.set('saving');
        const subscription = await pushSubscription(view);
        if (subscription) {
          // Delete on the server first so a refusal leaves the browser as it was.
          await this.accounts.deletePush(subscription.endpoint);
          await subscription.unsubscribe();
        }
      }
      this.push.set(on ? 'on' : 'off');
      this.say('success');
    } catch (e) {
      await created?.unsubscribe().catch(() => undefined);
      if (this.lifetime.destroyed) return;
      if (e instanceof HttpErrorResponse && e.status === 401) return this.toSignIn();
      this.push.set(on ? 'off' : 'on');
      this.say('danger');
    } finally {
      refocus();
    }
  }

  protected async save<K extends Choice>(choice: K, value: Preferences[K]) {
    const before = this.choices();
    if (!before || this.saving()[choice] || before[choice] === value) return;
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

  protected dismiss(item: Message) {
    this.messages.update((all) => all.filter((message) => message !== item));
  }

  /** Saving disables the control, which drops its focus. It gets it back with the answer (L2-195). */
  private holdFocus() {
    const held = this.document.activeElement;
    return () => {
      if (!(held instanceof HTMLElement) || this.lifetime.destroyed) return;
      this.changes.detectChanges();
      if (this.document.activeElement === this.document.body && held.isConnected) held.focus();
    };
  }

  private show<K extends Choice>(choice: K, value: Preferences[K]) {
    this.choices.update((all) => all && { ...all, [choice]: value });
  }

  private mark(choice: Choice, on: boolean) {
    this.saving.update((all) => ({ ...all, [choice]: on }));
  }

  private say(
    tone: Message['tone'],
    text = tone === 'success' ? 'Saved.' : 'Couldn’t save that. It’s back the way it was.',
  ) {
    if (this.lifetime.destroyed) return;
    this.messages.update((all) => [...all, { tone, text }]);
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
