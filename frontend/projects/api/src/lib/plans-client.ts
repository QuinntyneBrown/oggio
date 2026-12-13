import { Service, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import type { Commitment } from './commitment';
@Service()
export class PlansClient {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/commitments';
  list() {
    return firstValueFrom(this.http.get<Commitment[]>(this.url));
  }
  save({ id, ...data }: Commitment) {
    return firstValueFrom(
      id
        ? this.http.put<Commitment>(this.url + '/' + id, data)
        : this.http.post<Commitment>(this.url, data),
    );
  }
  remove(id: string) {
    return firstValueFrom(this.http.delete<void>(this.url + '/' + id));
  }
}
