import { Component, input, linkedSignal } from '@angular/core';
import { IllustrationLabel } from '../illustration-label/illustration-label';

/** A photo Oggio hosts, with the alt text written for it. */
export interface GalleryPhoto {
  src: string;
  alt: string;
  /** Made with AI, not photographed. The photo carries a label while it shows (L2-367). */
  illustration?: boolean;
}

/** An event's photos: the cover at 16:10 and, with more than one, thumbnails that choose which shows. */
@Component({
  selector: 'og-photo-gallery',
  imports: [IllustrationLabel],
  host: { class: 'og-ui' },
  styleUrl: './photo-gallery.scss',
  templateUrl: './photo-gallery.html',
})
export class PhotoGallery {
  readonly photos = input.required<readonly GalleryPhoto[]>();
  /** A finished or cancelled event keeps its photos, without their colour. */
  readonly muted = input(false);
  /** The photo that shows. A new set of photos starts again from the cover. */
  protected readonly chosen = linkedSignal<readonly GalleryPhoto[], number>({
    source: this.photos,
    computation: () => 0,
  });
}
