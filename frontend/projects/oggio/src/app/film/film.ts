import { Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { OutingsClient, shareAddress, SharingClient } from '@oggio/api';
import {
  Button,
  Destination,
  FilmCredits,
  FilmSummary,
  FormField,
  Icon,
  Link,
  PageHeading,
  TextField,
} from '@oggio/components';

@Component({
  imports: [
    Button,
    Destination,
    FilmCredits,
    FilmSummary,
    FormField,
    Icon,
    Link,
    PageHeading,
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
  protected readonly share = computed(() =>
    this.sharing.available() ? shareAddress('film', this.release()?.id) : null,
  );
  protected readonly place = signal('');
  protected readonly search = computed(() => {
    const near = this.place().trim();
    const query = this.release()?.title + ' showtimes near ' + (near || 'me');
    return 'https://www.google.com/search?q=' + encodeURIComponent(query);
  });

  constructor() {
    void this.sharing.check();
  }
}
