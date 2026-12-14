import { Service } from '@angular/core';
import { httpResource } from '@angular/common/http';
import type { Day } from './day';
import { readDiscovery } from './discovery';
@Service()
export class OutingsClient {
  forecast(count: () => number | undefined) {
    return httpResource<Day[]>(() => {
      const days = count();
      return days === undefined ? undefined : '/api/forecast?days=' + days;
    });
  }
  discovery(count: () => 7 | 30) {
    return httpResource(() => '/api/discovery?days=' + count(), {
      parse: (value) => readDiscovery(value, count()),
    });
  }
  today() {
    return httpResource<Day>(() => '/api/today', {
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
  }
}
