import { HttpClient } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import type { FilmRelease } from '@oggio/api';
import {
  Button,
  Checkbox,
  FilmCredits,
  FilmSummary,
  FormField,
  PageHeading,
  RadioGroup,
  TextField,
} from '@oggio/components';
import { AdminApi } from '../admin-api';

interface Feed {
  suffix: string | null;
  checkedAt: string | null;
  failed: boolean;
  films: FilmRelease[];
  settings: { enabled: boolean; search: boolean; ceiling: string; window: string };
}
const ratings = ['G', 'PG', '14A', '18A'];

@Component({
  imports: [
    Button,
    Checkbox,
    DatePipe,
    FilmCredits,
    FilmSummary,
    FormField,
    PageHeading,
    RadioGroup,
    RouterLink,
    TextField,
  ],
  selector: 'og-film-feed',
  styleUrl: './film-feed.scss',
  templateUrl: './film-feed.html',
})
export class FilmFeed {
  private readonly http = inject(HttpClient);
  protected readonly owner = inject(AdminApi).session()?.me?.role === 'Owner';
  protected readonly feed = signal<Feed | undefined>(undefined);
  protected readonly busy = signal('');
  protected readonly error = signal('');
  protected readonly notice = signal('');
  protected readonly replacing = signal(false);
  protected readonly token = signal('');
  protected readonly enabled = signal(true);
  protected readonly search = signal(true);
  protected readonly ceiling = signal('');
  protected readonly window = signal('');
  protected readonly certificates = ratings.map((value) => ({ label: value, value }));
  protected readonly windows = [
    { value: 'release-day', label: 'Release day only' },
    { value: 'first-weekend', label: 'Release day and its first weekend' },
    { value: 'whole-run', label: 'Every day for three weeks' },
  ];
  protected readonly preview = computed(
    () =>
      this.feed()?.films.filter(
        (f) => ratings.indexOf(f.certificate) <= ratings.indexOf(this.ceiling()),
      ) ?? [],
  );
  private readonly settings = computed(() => ({
    enabled: this.enabled(),
    search: this.search(),
    ceiling: this.ceiling(),
    window: this.window(),
  }));
  protected readonly dirty = computed(() => {
    const saved = this.feed()?.settings;
    return (
      saved &&
      (Object.keys(saved) as (keyof typeof saved)[]).some((k) => saved[k] !== this.settings()[k])
    );
  });

  constructor() {
    void this.request('load');
  }

  protected async request(action: 'load' | 'connect' | 'save' | 'run') {
    if (this.busy()) return;
    this.busy.set(action);
    this.error.set('');
    this.notice.set('');
    const url = '/api/admin/films';
    const headers = { 'X-Oggio-Admin': '1' };
    try {
      const data = await firstValueFrom(
        action === 'load'
          ? this.http.get<Feed>(url)
          : action === 'save'
            ? this.http.put<Feed>(url, this.settings(), { headers })
            : action === 'connect'
              ? this.http.post<Feed>(url, { token: this.token().trim() }, { headers })
              : this.http.post<Feed>(url + '/run', null, { headers }),
      );
      this.feed.set(data);
      this.ceiling.set(data.settings.ceiling);
      this.window.set(data.settings.window);
      this.enabled.set(data.settings.enabled);
      this.search.set(data.settings.search);
      this.replacing.set(false);
      this.notice.set(
        {
          load: '',
          connect: 'Connected to TMDB.',
          save: 'Settings saved.',
          run: 'Films refreshed.',
        }[action],
      );
    } catch {
      this.error.set(
        {
          load: 'Couldn’t load the film feed.',
          connect: 'Couldn’t connect. Check the read token and try again.',
          save: 'Couldn’t save settings. Try again.',
          run: 'Couldn’t refresh TMDB. The last successful feed is unchanged.',
        }[action],
      );
    } finally {
      this.token.set('');
      this.busy.set('');
    }
  }
}
