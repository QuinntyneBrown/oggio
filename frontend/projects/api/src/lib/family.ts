import type { Signal } from '@angular/core';
import type { Household } from './household';
export interface AboutAnswer {
  name: string;
  home: 'solo' | 'partner' | 'kids' | 'family';
}
export interface PersonAnswer {
  name: string;
  age: number;
  interests: string[];
  /** Original child number for a combined removal and rename or addition. Zero marks a new child. */
  previousIndex?: number;
}
export type GroupAnswer =
  | AboutAnswer
  | PersonAnswer
  | { children: PersonAnswer[] }
  | { faith: string | null }
  | { place: string }
  | { point: string[] }
  | Record<string, never> // Keep the existing location without sending it back.
  | { cars: number; minutes: number };

export interface Family {
  readonly state: Signal<Household | undefined>;
  restore(): Promise<Household | undefined>;
  open(): Promise<Household>;
  previewLocation(values: string[]): Promise<string>;
  save(
    key: string,
    values: string[] | GroupAnswer,
    returnToHousehold?: boolean,
  ): Promise<Household>;
  erase(): Promise<void>;
}
