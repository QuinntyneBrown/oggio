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
  | Record<string, never> // Finish weekly plans or keep a saved location during a Household edit.
  | { cars: number; minutes: number };

export interface Family {
  readonly state: Signal<Household | undefined>;
  /** A session change must also replace an unfinished first read. */
  readonly restoring: boolean;
  /** Drop the cached answer when the browser's active household may have changed. */
  invalidate(): void;
  restore(): Promise<Household | undefined>;
  open(): Promise<Household>;
  previewLocation(values: string[]): Promise<string>;
  save(key: string, values: GroupAnswer, returnToHousehold?: boolean): Promise<Household>;
  erase(): Promise<void>;
}
