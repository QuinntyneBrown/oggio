import type { Step } from './step';
export interface Household {
  next: string | null;
  steps: Step[];
  placeName?: string | null;
  travelLimit?: number | null;
  returnToHousehold?: boolean;
}
