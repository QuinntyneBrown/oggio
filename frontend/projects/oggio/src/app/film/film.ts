import { Component, computed, effect, ElementRef, inject, signal, viewChild } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { OutingsClient, SharingClient } from '@oggio/api';
import {
  BrandMark,
  Button,
  Destination,
  FilmCredits,
  FilmSummary,
  FormField,
  Icon,
  Link,
  NotInterestedButton,
  PageHeading,
  ShareLink,
  Skeleton,
  TextField,
} from '@oggio/components';

@Component({
  imports: [
    BrandMark,
    Button,
    Destination,
    FilmCredits,
    FilmSummary,
    FormField,
    Icon,
    Link,
    NotInterestedButton,
    PageHeading,
    ShareLink,
    Skeleton,
    TextField,
  ],
  selector: 'og-film',
  styleUrl: './film.scss',
  templateUrl: './film.html',
})
export class Film {
  private readonly params = toSignal(inject(ActivatedRoute).paramMap, { requireSync: true });
  protected readonly day = inject(OutingsClient).today().resource;
  protected readonly release = computed(() =>
    this.day.hasValue()
      ? this.day.value().films?.find((f) => String(f.id) === this.params().get('id'))
      : undefined,
  );
  private readonly sharing = inject(SharingClient);
  protected readonly share = computed(() => this.sharing.address('film', this.release()?.id));
  protected readonly place = signal('');
  private readonly gone = viewChild<ElementRef<HTMLElement>>('gone');
  private shown = false;
  protected readonly search = computed(() => {
    const near = this.place().trim();
    const query = this.release()?.title + ' showtimes near ' + (near || 'me');
    return 'https://www.google.com/search?q=' + encodeURIComponent(query);
  });

  constructor() {
    effect(() => {
      if (this.release()) this.shown = true;
    });
    // L2-311: after "Not interested" the film leaves Today. Say so where focus was.
    effect(() => {
      const heading = this.gone();
      if (heading && this.shown) heading.nativeElement.focus();
    });
    void this.sharing.check();
  }
}
