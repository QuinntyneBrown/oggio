import { computed, effect, inject, Service, signal, untracked } from '@angular/core';
import { HttpClient, httpResource } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import type { CarouselDay, CarouselPage, TodayTop } from './carousels';
import type { Day, FilmRelease } from './day';
import { readDiscovery } from './discovery';
import type { TodayPlan } from './today-plan';
import { outingRefresh } from './outing-refresh';
import { PersonalisationClient } from './personalisation';

function recheck(read: () => Day | undefined, reload: () => void, paused: () => boolean) {
  const refresh = outingRefresh(reload);
  const deadline = computed(() => {
    const seconds = read()?.recheckAfterSeconds;
    return seconds && Number.isSafeInteger(seconds) && seconds > 0 && seconds <= 86400
      ? Date.now() + seconds * 1000
      : undefined;
  });
  effect((onCleanup) => {
    refresh.cancel();
    const due = deadline();
    if (!due || paused()) return;
    const check = () => {
      if (Date.now() >= due) refresh.request();
    };
    const timer = setTimeout(check, Math.max(0, due - Date.now()));
    document.addEventListener('visibilitychange', check);
    onCleanup(() => {
      clearTimeout(timer);
      document.removeEventListener('visibilitychange', check);
    });
  });
  return refresh.pending;
}

@Service()
export class OutingsClient {
  private readonly http = inject(HttpClient);
  private readonly personalisation = inject(PersonalisationClient);
  readonly todayDate = signal('');

  /** L2-309: ask again once personalisation changes, so a hidden event leaves at once. */
  private followPersonalisation(reload: () => void) {
    const start = this.personalisation.revision();
    effect(() => {
      if (this.personalisation.revision() !== start) untracked(reload);
    });
  }

  todayPlans() {
    return firstValueFrom(this.http.get<TodayPlan[]>('/api/today/plans'));
  }

  addTodayPlan(eventId: string) {
    return firstValueFrom(this.http.post<TodayPlan>('/api/today/plans', { eventId }));
  }

  removeTodayPlan(id: string) {
    return firstValueFrom(this.http.delete<void>('/api/today/plans/' + encodeURIComponent(id)));
  }

  forecast(count: () => number | undefined, paused: () => boolean = () => false) {
    const resource = httpResource<Day[]>(() => {
      const days = count();
      return days === undefined ? undefined : '/api/forecast?days=' + days;
    });
    this.followPersonalisation(() => resource.reload());
    const refreshPending = recheck(
      () => (resource.hasValue() ? resource.value()[0] : undefined),
      () => resource.reload(),
      paused,
    );
    return { resource, refreshPending };
  }
  discovery(count: () => 7 | 30 | undefined) {
    const resource = httpResource(
      () => {
        const days = count();
        return days === undefined ? undefined : '/api/discovery?days=' + days;
      },
      {
        parse: (value) => readDiscovery(value, count()),
      },
    );
    this.followPersonalisation(() => resource.reload());
    return resource;
  }
  /** L2-317: films that open in the next year, soonest first. */
  comingFilms() {
    const resource = httpResource<FilmRelease[]>(() => '/api/films', {
      parse: (response) => {
        const films = (response as { films?: FilmRelease[] })?.films;
        if (!Array.isArray(films)) throw new Error('Incomplete films response');
        return films;
      },
    });
    this.followPersonalisation(() => resource.reload());
    return resource;
  }
  /** The rows under today's picks. Ask only once the picks are on screen. */
  carousels() {
    const resource = httpResource<CarouselDay>(() => '/api/today/carousels', {
      parse: (response) => {
        const day = response as CarouselDay;
        if (!Array.isArray(day?.carousels) || !Number.isFinite(day.total))
          throw new Error('Incomplete carousel response');
        return day;
      },
    });
    this.followPersonalisation(() => resource.reload());
    return resource;
  }
  /** Top 10 for you this week (L2-416): up to ten ranked cards, or none. Nothing is asked while `wanted` is false. */
  top(wanted: () => boolean = () => true) {
    const resource = httpResource<TodayTop>(() => (wanted() ? '/api/today/top' : undefined), {
      parse: (response) => {
        const top = response as TodayTop;
        if (!Array.isArray(top?.events)) throw new Error('Incomplete Top 10 response');
        return top;
      },
    });
    this.followPersonalisation(() => resource.reload());
    return resource;
  }
  /** One carousel on its own page. Nothing is asked while `slug` gives undefined. */
  carousel(slug: () => string | undefined) {
    const resource = httpResource<CarouselPage>(
      () => {
        const name = slug();
        return name === undefined ? undefined : '/api/today/carousels/' + encodeURIComponent(name);
      },
      {
        parse: (response) => {
          const page = response as CarouselPage;
          if (!Array.isArray(page?.events) || !page.title || !page.date)
            throw new Error('Incomplete carousel response');
          return page;
        },
      },
    );
    this.followPersonalisation(() => resource.reload());
    return resource;
  }
  today() {
    const resource = httpResource<Day>(() => '/api/today', {
      parse: (response) => {
        const day = response as Day;
        if (
          !Array.isArray(day?.picks) ||
          !Number.isFinite(Date.parse(day.date)) ||
          (!day.picks.length && (!Number.isSafeInteger(day.checkedCount) || day.checkedCount < 0))
        ) {
          throw new Error('Incomplete Today response');
        }
        return day;
      },
    });
    this.followPersonalisation(() => resource.reload());
    const refreshPending = recheck(
      () => (resource.hasValue() ? resource.value() : undefined),
      () => resource.reload(),
      () => false,
    );
    return { resource, refreshPending };
  }
}
