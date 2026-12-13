import { Service } from '@angular/core';
import { httpResource } from '@angular/common/http';
import type { Day } from './day';
@Service()
export class OutingsClient {
  forecast(count: () => number) {
    return httpResource<Day[]>(() => '/api/forecast?days=' + count());
  }
  today() {
    return httpResource<Day>(() => '/api/today');
  }
}
