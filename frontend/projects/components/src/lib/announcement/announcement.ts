import { Component, effect, input, signal } from '@angular/core';

/**
 * Reads a result aloud once it stops changing. A search updates on every letter, and each
 * half-typed result would otherwise be read in turn. The same words are on screen nearby.
 */
@Component({
  selector: 'og-announcement',
  host: { class: 'og-ui' },
  template: `<p class="sr-only" role="status">{{ settled() }}</p>`,
})
export class Announcement {
  readonly message = input.required<string>();
  protected readonly settled = signal('');
  constructor() {
    effect((cleanup) => {
      const message = this.message();
      if (!message) return this.settled.set('');
      const timer = setTimeout(() => this.settled.set(message), 500);
      cleanup(() => clearTimeout(timer));
    });
  }
}
