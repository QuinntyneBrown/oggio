import { Component, input, linkedSignal } from '@angular/core';

@Component({
  selector: 'og-event-gallery',
  template: ` @if (current(); as photo) {
    <img class="hero" [src]="photo.src" [alt]="photo.alt" />
    @if (photos().length > 1) {
      <div>
        @for (item of photos(); track item.src) {
          <button type="button" [attr.aria-pressed]="item === photo" (click)="current.set(item)">
            <img [src]="item.src" [alt]="item.alt" />
          </button>
        }
      </div>
    }
  }`,
  styles: `
    img {
      display: block;
      width: 100%;
      object-fit: cover;
      border-radius: 12px;
      aspect-ratio: 3/2;
    }
    .hero {
      border-radius: 24px;
      aspect-ratio: var(--art-event-cover);
    }
    div {
      display: flex;
      gap: 12px;
      padding: 8px 4px;
      overflow: auto;
    }
    button {
      width: var(--size-event-thumb);
      flex: none;
      padding: 0;
      border: 0;
      background: none;
      border-radius: 12px;
      cursor: pointer;
    }
    button[aria-pressed='true'] {
      outline: 3px solid var(--color-focus-ring);
      outline-offset: 2px;
    }
  `,
})
export class EventGallery {
  readonly photos = input.required<{ src: string; alt: string }[]>();
  protected readonly current = linkedSignal(() => this.photos()[0]);
}
