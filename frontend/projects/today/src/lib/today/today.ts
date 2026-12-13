import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { OutingsClient, type Pick } from '@oggio/api';
import { EventCard, Landscape } from '@oggio/components';
import { REASONS } from '../reasons';
@Component({
  selector: 'og-today',
  imports: [EventCard, Landscape, DatePipe],
  styleUrl: './today.scss',
  templateUrl: './today.html',
})
export class Today {
  protected readonly day = inject(OutingsClient).today();
  protected readonly reasons = inject(REASONS);
  protected readonly busy = signal(false);
  protected readonly revised = signal(new Map<Pick, Pick>());
  protected readonly message = signal('');
  protected async rephrase(item: Pick) {
    this.busy.set(true);
    this.message.set('');
    try {
      const reason = await this.reasons.explain(item);
      if (reason === item.reason) this.message.set('Local wording is unavailable.');
      this.revised.update((old) => new Map(old).set(item, { ...item, reason }));
    } catch {
      this.message.set('Local wording is unavailable.');
      this.revised.update((old) => new Map(old).set(item, item));
    } finally {
      this.busy.set(false);
    }
  }
}
