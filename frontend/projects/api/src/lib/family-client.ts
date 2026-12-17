import { Service, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import type { Household } from './household';
import type { Family, GroupAnswer } from './family';
@Service()
export class FamilyClient implements Family {
  private readonly http = inject(HttpClient);
  private readonly current = signal<Household | undefined>(undefined);
  private generation = 0;
  private loading?: Promise<Household | undefined>;
  readonly state = this.current.asReadonly();
  /** Keep Household and its editor in sync after a personalisation save, hide or Undo. */
  updateTravel(minutes: number) {
    this.current.update(
      (family) =>
        family && {
          ...family,
          travelLimit: minutes,
          steps: family.steps.map((step) =>
            step.key === 'travel' ? { ...step, values: [String(minutes)] } : step,
          ),
        },
    );
  }
  get restoring() {
    return !!this.loading;
  }
  invalidate() {
    this.generation++;
    this.loading = undefined;
    this.current.set(undefined);
  }
  restore() {
    const family = this.state();
    if (family) return Promise.resolve(family);
    return (this.loading ??= this.read(this.generation));
  }
  private async read(generation: number): Promise<Household | undefined> {
    try {
      const existing = await firstValueFrom(this.http.get<Household>('/api/household'));
      // A route guard waiting on a previous session must follow the new household instead.
      if (generation !== this.generation) return this.loading ?? this.state();
      this.current.set(existing);
      return existing;
    } catch (e) {
      if (generation !== this.generation) return this.loading ?? this.state();
      if (e instanceof HttpErrorResponse && e.status === 401) return undefined;
      throw e;
    } finally {
      if (generation === this.generation) this.loading = undefined;
    }
  }
  private checkSession(generation: number) {
    if (generation !== this.generation) throw new Error('The active household changed.');
  }
  async previewLocation(values: string[]) {
    const result = await firstValueFrom(
      this.http.post<{ placeName: string }>('/api/location', values),
    );
    return result.placeName;
  }
  async open() {
    const generation = this.generation;
    const family =
      this.state() ?? (await firstValueFrom(this.http.post<Household>('/api/household', {})));
    this.checkSession(generation);
    this.current.set(family);
    return family;
  }
  async save(key: string, values: GroupAnswer, returnToHousehold = false) {
    const generation = this.generation;
    await firstValueFrom(
      this.http.put<Pick<Household, 'next'>>('/api/steps/' + encodeURIComponent(key), values, {
        params: returnToHousehold ? { returnToHousehold } : {},
      }),
    );
    // Read the committed household after the acknowledgement. A concurrent edit may
    // have changed the path again. Publish fields and the current destination together.
    this.checkSession(generation);
    const family = await firstValueFrom(this.http.get<Household>('/api/household'));
    this.checkSession(generation);
    this.current.set(family);
    return family;
  }
  async erase() {
    const generation = this.generation;
    await firstValueFrom(this.http.delete<void>('/api/household'));
    this.checkSession(generation);
    this.invalidate();
    for (const key of Object.keys(sessionStorage))
      if (key.startsWith('draft.')) sessionStorage.removeItem(key);
  }
}
