import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { map } from 'rxjs';
import { OutingsClient } from '@oggio/api';
import { CarouselCard, Destination, PageHeading } from '@oggio/components';

/** One carousel's own page. */
@Component({
  selector: 'og-today-carousel',
  imports: [CarouselCard, Destination, PageHeading],
  styleUrl: './today-carousel.scss',
  templateUrl: './today-carousel.html',
})
export class TodayCarouselPage {
  private readonly slug = toSignal(
    inject(ActivatedRoute).paramMap.pipe(map((params) => params.get('slug'))),
  );
  private readonly outings = inject(OutingsClient);
  private readonly rows = this.outings.carousels();
  private readonly day = this.outings.today().resource;
  protected readonly row = computed(() =>
    this.rows.hasValue()
      ? this.rows.value().carousels.find((item) => item.slug === this.slug())
      : undefined,
  );
  protected readonly date = computed(() => (this.day.hasValue() ? this.day.value().date : ''));
}
