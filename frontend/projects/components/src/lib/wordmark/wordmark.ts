import { Component } from '@angular/core';

@Component({
  selector: 'og-wordmark',
  host: { role: 'img', 'aria-label': 'Oggio' },
  styleUrl: './wordmark.scss',
  template: `
    <span aria-hidden="true">oggi</span>
    <svg aria-hidden="true" viewBox="0 0 100 100">
      <circle cx="50" cy="50" r="41.5" fill="none" stroke="var(--action)" stroke-width="17" />
      <circle cx="50" cy="50" r="15" fill="var(--brand-sun)" />
    </svg>
  `,
})
export class Wordmark {}
