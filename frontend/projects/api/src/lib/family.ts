import type { Signal } from '@angular/core';
import type { Household } from './household';
export interface Family {
  readonly state: Signal<Household | undefined>;
  open(): Promise<Household>;
  save(key: string, values: string[]): Promise<Household>;
  erase(): Promise<void>;
}
