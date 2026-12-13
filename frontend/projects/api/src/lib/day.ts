import type { Pick } from './pick';
export interface Day {
  confidence: string;
  date: string;
  checkedCount: number;
  planLabel?: string | null;
  picks: Pick[];
}
