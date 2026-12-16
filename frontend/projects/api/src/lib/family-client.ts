import { Service, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import type { Household } from './household';
import type { AboutAnswer, Family } from './family';
@Service()
export class FamilyClient implements Family {
  private readonly http = inject(HttpClient);
  private readonly current = signal<Household | undefined>(undefined);
  readonly state = this.current.asReadonly();
  async restore() {
    if (this.state()) return this.state();
    try {
      const existing = await firstValueFrom(this.http.get<Household>('/api/household'));
      this.current.set(existing);
      return existing;
    } catch (e) {
      if (e instanceof HttpErrorResponse && e.status === 401) return undefined;
      throw e;
    }
  }
  async previewLocation(values: string[]) {
    const result = await firstValueFrom(
      this.http.post<{ placeName: string }>('/api/location', values),
    );
    return result.placeName;
  }
  async open() {
    const family =
      this.state() ?? (await firstValueFrom(this.http.post<Household>('/api/household', {})));
    this.current.set(family);
    return family;
  }
  async save(key: string, values: string[] | AboutAnswer, returnToHousehold = false) {
    const family = await firstValueFrom(
      this.http.put<Household>('/api/steps/' + encodeURIComponent(key), values, {
        params: returnToHousehold ? { returnToHousehold } : {},
      }),
    );
    this.current.set(family);
    return family;
  }
  async erase() {
    await firstValueFrom(this.http.delete<void>('/api/household'));
    this.current.set(undefined);
    for (const key of Object.keys(sessionStorage))
      if (key.startsWith('draft.')) sessionStorage.removeItem(key);
  }
}
