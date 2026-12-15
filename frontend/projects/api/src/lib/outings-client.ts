import { computed, effect, Service } from '@angular/core';
import { httpResource } from '@angular/common/http';
import type { Day } from './day';
import { readDiscovery } from './discovery';
import { outingRefresh } from './outing-refresh';

export interface FeaturedEvent {
  title: string;
  start: string;
  end: string;
  venue: string;
  price: number | null;
  provider: string;
  url: string;
}

function recheck(read: () => Day | undefined, reload: () => void, paused: () => boolean) {
  const deadline = computed(() => {
    const seconds = read()?.recheckAfterSeconds;
    return seconds && Number.isSafeInteger(seconds) && seconds > 0 && seconds <= 86400
      ? Date.now() + seconds * 1000
      : undefined;
  });
  return refreshAt(deadline, reload, paused);
}

function refreshAt(deadline: () => number | undefined, reload: () => void, paused = () => false) {
  const refresh = outingRefresh(reload);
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
  featured() {
    // The public pick is independent of the household, even while resuming setup.
    const resource = httpResource<FeaturedEvent | null>(() => ({
      url: '/api/featured',
      credentials: 'omit',
      timeout: 6000,
    }));
    const refreshPending = refreshAt(
      () => {
        const event = resource.hasValue() ? resource.value() : null;
        const start = event && Date.parse(event.start);
        return start && start > Date.now() ? start : undefined;
      },
      () => resource.reload(),
    );
    return { resource, refreshPending };
  }

  forecast(count: () => number | undefined, paused: () => boolean = () => false) {
    const resource = httpResource<Day[]>(() => {
      const days = count();
      return days === undefined ? undefined : '/api/forecast?days=' + days;
    });
    const refreshPending = recheck(
      () => (resource.hasValue() ? resource.value()[0] : undefined),
      () => resource.reload(),
      paused,
    );
    return { resource, refreshPending };
  }
  discovery(count: () => 7 | 30 | undefined) {
    return httpResource(
      () => {
        const days = count();
        return days === undefined ? undefined : '/api/discovery?days=' + days;
      },
      {
        parse: (value) => readDiscovery(value, count()),
      },
    );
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
    const refreshPending = recheck(
      () => (resource.hasValue() ? resource.value() : undefined),
      () => resource.reload(),
      () => false,
    );
    return { resource, refreshPending };
  }
}
