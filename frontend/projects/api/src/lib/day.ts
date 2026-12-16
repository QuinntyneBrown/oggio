import type { Pick } from './pick';
export interface Day {
  confidence: string;
  date: string;
  checkedCount: number;
  optionCount?: number;
  awaitingCalendars?: boolean;
  plansFilledDay?: boolean;
  recheckAfterSeconds?: number | null;
  travelLimit?: number;
  travelMode?: 'walk' | 'drive';
  planLabel?: string | null;
  picks: Pick[];
}
