import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';

@Service()
export class HouseholdRecordsClient {
  private readonly http = inject(HttpClient);

  // Only a receipt crosses back to the browser. Do not cache these inputs with the household.
  record(choice: { listingId: string } | { date: string }) {
    return firstValueFrom(this.http.post<void>('/api/household/records', choice));
  }
}
