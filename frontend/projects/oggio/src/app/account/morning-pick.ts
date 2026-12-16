import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ACCOUNTS, type Preferences } from '@oggio/api';
import { Select, Switch, Toast } from '@oggio/components';

type Choice = 'emailPick' | 'emailTime' | 'weeklyLookAhead';
interface Message {
  id: number;
  tone: 'success' | 'danger';
}

/** L2-187: each choice saves on its own, at once. There is no Save button. */
@Component({
  imports: [Select, Switch, Toast],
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

  readonly email = input.required<string>();
  /** The server's answer, with any change still on its way. */
  protected readonly choices = signal<Preferences | undefined>(undefined);
  protected readonly saving = signal<ReadonlySet<Choice>>(new Set());
  protected readonly messages = signal<readonly Message[]>([]);
  protected readonly times = ['06:30', '07:00', '07:30', '08:00', '09:00'].map((value) => ({
    value,
    label: value,
  }));

  constructor() {
    // Read on every visit, so a remembered answer is never shown.
    void this.accounts.preferences().then(
      (choices) => this.choices.set(choices),
      () => undefined,
    );
  }

  protected async save<K extends Choice>(choice: K, value: Preferences[K]) {
    const before = this.choices();
    if (!before || this.saving().has(choice) || before[choice] === value) return;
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
    }
  }

  protected dismiss(id: number) {
    this.messages.update((all) => all.filter((message) => message.id !== id));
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

  private say(tone: Message['tone']) {
    if (this.lifetime.destroyed) return;
    this.messages.update((all) => [...all, { id: ++this.messageId, tone }]);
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
