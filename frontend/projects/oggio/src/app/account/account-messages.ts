import { Component, signal } from '@angular/core';
import { Toast } from '@oggio/components';

interface Message {
  tone: 'success' | 'danger' | 'warning';
  text: string;
}

/** Each account section can announce concurrent results without replacing an earlier one. */
@Component({
  imports: [Toast],
  selector: 'og-account-messages',
  styleUrl: './account-messages.scss',
  template: `
    @if (messages().length) {
      <div class="messages">
        @for (message of messages(); track message) {
          <og-toast
            [inline]="true"
            [tone]="message.tone"
            [duration]="4500"
            [dismissible]="message.tone !== 'success'"
            [action]="message.tone === 'success' ? 'OK' : ''"
            (openChange)="dismiss(message)"
            >{{ message.text }}</og-toast
          >
        }
      </div>
    }
  `,
})
export class AccountMessages {
  protected readonly messages = signal<readonly Message[]>([]);

  say(
    tone: Message['tone'],
    text = tone === 'success' ? 'Saved.' : 'Couldn’t save that. It’s back the way it was.',
  ) {
    this.messages.update((all) => [...all, { tone, text }]);
  }

  protected dismiss(item: Message) {
    this.messages.update((all) => all.filter((message) => message !== item));
  }
}
