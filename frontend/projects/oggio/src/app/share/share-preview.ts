import { Component, input } from '@angular/core';
import type { SharedEvent } from '@oggio/api';
import { Icon, Wordmark } from '@oggio/components';

/** L2-292 criterion 1: a small copy of the email. Its links are pictures of links. */
@Component({
  selector: 'og-share-preview',
  imports: [Icon, Wordmark],
  template: `
    <p class="from">
      <strong>{{ sender() }} via Oggio</strong> · hello&#64;oggio.ca<br />{{ sender() }} shared:
      {{ event().title }}
    </p>
    <div class="mail">
      <og-wordmark />
      <p class="title">{{ sender() }} thought you’d like this</p>
      @if (note().trim(); as words) {
        <blockquote>“{{ words }}”</blockquote>
      }
      @if (event().image; as image) {
        <img [src]="image" alt="" />
      }
      <p class="title">{{ event().title }}</p>
      <p class="facts">{{ event().when }} · {{ event().where }}</p>
      @if (event().hasLink) {
        <span class="see">See the event<og-icon name="arrow-up-right" /></span>
      }
      <p class="close">Find your own good things at <strong>oggio.ca</strong></p>
    </div>
  `,
  styleUrl: './share-preview.scss',
})
export class SharePreview {
  readonly event = input.required<SharedEvent>();
  readonly sender = input.required<string>();
  readonly note = input('');
}
