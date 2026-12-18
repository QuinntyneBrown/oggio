import { HttpClient } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  signal,
  viewChild,
} from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import type { FilmRelease } from '@oggio/api';
import {
  Button,
  FilmCredits,
  Icon,
  PageHeading,
  Switch,
  TagFilter,
  TagList,
  tagsInUse,
  tagsPass,
} from '@oggio/components';
import { AdminApi } from '../admin-api';
import { Feedback } from '../feedback';
import { ItemTags } from '../item-tags';
import { noTags, tagParams, tagsAsked } from '../tag-address';
import { ago } from '../source-words';

interface Feed {
  suffix: string | null;
  checkedAt: string | null;
  failed: boolean;
  films: FilmRelease[];
  settings: { enabled: boolean; search: boolean; ceiling: string; window: string };
  /** Staff's tags by film number (L2-392). They stay when the feed is refreshed. */
  tags?: Record<string, string[]>;
}
const ratings = ['G', 'PG', '14A', '18A'];

@Component({
  imports: [
    Button,
    DatePipe,
    Feedback,
    FilmCredits,
    Icon,
    ItemTags,
    PageHeading,
    RouterLink,
    Switch,
    TagFilter,
    TagList,
  ],
  selector: 'og-film-feed',
  styleUrl: './film-feed.scss',
  templateUrl: './film-feed.html',
})
export class FilmFeed {
  private readonly http = inject(HttpClient);
  private readonly injector = inject(Injector);
  private readonly feedback = viewChild.required(Feedback);
  private readonly field = viewChild<ElementRef<HTMLInputElement>>('field');
  protected readonly owner = inject(AdminApi).session()?.me?.role === 'Owner';
  protected readonly feed = signal<Feed | undefined>(undefined);
  /** The film whose Tags field is open (L2-393). */
  protected readonly tagging = signal<number | null>(null);
  /** Tags saved since the feed was read, by film number. */
  private readonly retagged = signal<Record<string, string[]>>({});
  protected tagsOf(film: number) {
    return this.retagged()[film] ?? this.feed()?.tags?.[film] ?? [];
  }
  protected retag(film: number, tags: string[]) {
    this.retagged.update((all) => ({ ...all, [film]: tags }));
  }
  protected editTags(film: number, row: HTMLElement) {
    this.tagging.set(film);
    afterNextRender(() => row.querySelector<HTMLElement>('[role="combobox"]')?.focus(), {
      injector: this.injector,
    });
  }
  protected doneTagging(row: HTMLElement) {
    this.tagging.set(null);
    afterNextRender(() => row.querySelector<HTMLElement>('.retag')?.focus(), {
      injector: this.injector,
    });
  }
  protected readonly busy = signal('');
  protected readonly error = signal('');
  protected readonly replacing = signal(false);
  protected readonly token = signal('');
  protected readonly enabled = signal(true);
  protected readonly search = signal(true);
  protected readonly ceiling = signal('');
  protected readonly window = signal('');
  protected readonly certificates = ratings;
  protected readonly windows = [
    { value: 'release-day', label: 'Release day only', hint: 'Opening day in theatres.' },
    {
      value: 'first-weekend',
      label: 'Release day and its first weekend',
      hint: 'Most families go at the weekend.',
    },
    {
      value: 'whole-run',
      label: 'Every day for three weeks',
      hint: 'Good for quiet weeks. It can crowd out local events.',
    },
  ];
  /** How the feed stands, after "From TMDB". */
  protected readonly state = computed(() => {
    const feed = this.feed();
    if (!feed) return '';
    if (!feed.suffix) return ' · Not connected yet';
    const read = ago(feed.checkedAt, new Date().toISOString());
    return ` · ${feed.settings.enabled ? 'Daily' : 'Paused'} · last read ${read}`;
  });
  protected readonly preview = computed(
    () =>
      this.feed()?.films.filter(
        (f) => ratings.indexOf(f.certificate) <= ratings.indexOf(this.ceiling()),
      ) ?? [],
  );
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly noTags = noTags;
  /** The tag filter lives in the address, so a reload or a shared link shows the same films (L2-394). */
  protected readonly tagChoice = signal(tagsAsked(this.route.snapshot.queryParamMap));
  protected readonly tagsInUse = computed(() =>
    tagsInUse(this.preview().map((film) => this.tagsOf(film.id))),
  );
  /** The film whose tags are being edited stays, so it does not leave from under the field. */
  protected readonly tagged = computed(() =>
    this.preview().filter(
      (film) => film.id === this.tagging() || tagsPass(this.tagsOf(film.id), this.tagChoice()),
    ),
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
      (Object.keys(this.settings()) as (keyof typeof saved)[]).some(
        (k) => saved[k] !== this.settings()[k],
      )
    );
  });

  constructor() {
    effect(() => {
      const queryParams = tagParams(this.tagChoice());
      void this.router.navigate([], {
        relativeTo: this.route,
        queryParams,
        queryParamsHandling: 'merge',
        replaceUrl: true,
      });
    });
    void this.request('load');
  }

  protected facts(film: FilmRelease) {
    const hours = Math.floor(film.runtime / 60);
    const minutes = film.runtime % 60;
    const length = [hours && hours + 'h', minutes && minutes + 'm'].filter(Boolean).join(' ');
    return [film.certificate, length, film.genres].filter(Boolean).join(' · ');
  }
  protected replace() {
    this.replacing.set(true);
    afterNextRender(() => this.field()?.nativeElement.focus(), { injector: this.injector });
  }
  protected async request(action: 'load' | 'connect' | 'save' | 'run') {
    if (this.busy()) return;
    this.busy.set(action);
    this.error.set('');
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
      if (action !== 'load')
        this.feedback().show(
          {
            connect: 'Connected to TMDB.',
            save: 'Saved. The next run uses these settings.',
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
