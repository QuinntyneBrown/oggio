import type { Signal } from '@angular/core';
import type { Household } from './household';
export interface AboutAnswer {
  name: string;
  home: 'solo' | 'partner' | 'kids' | 'family';
}
export interface Family {
  readonly state: Signal<Household | undefined>;
  restore(): Promise<Household | undefined>;
  open(): Promise<Household>;
  previewLocation(values: string[]): Promise<string>;
  save(
    key: string,
    values: string[] | AboutAnswer,
    returnToHousehold?: boolean,
  ): Promise<Household>;
  erase(): Promise<void>;
}
