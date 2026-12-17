import { Service } from '@angular/core';
import { httpResource } from '@angular/common/http';
import { readAreaEvents, readAreas } from './events';

/** Every event Oggio has stored, area by area. Neither address needs a household. */
@Service()
export class EventsClient {
  areas() {
    return httpResource(() => '/api/events/areas', { parse: readAreas });
  }
  /** Asks only once there is an area to ask about. */
  events(area: () => string) {
    return httpResource(
      () => (area() ? '/api/events?area=' + encodeURIComponent(area()) : undefined),
      { parse: readAreaEvents },
    );
  }
}
