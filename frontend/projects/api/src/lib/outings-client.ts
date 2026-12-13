import { Service } from '@angular/core';
import { httpResource } from '@angular/common/http';
import type { Day } from './day';
@Service()
export class OutingsClient {
  forecast(count: () => number | undefined) {
    return httpResource<Day[]>(() => {
      const days = count();
      return days === undefined ? undefined : '/api/forecast?days=' + days;
    });
  }
  today() {
    return httpResource<Day>(() => '/api/today');
  }
}
