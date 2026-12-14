import type { Pick } from './pick';
export interface Day {
  confidence: string;
  date: string;
  checkedCount: number;
  travelLimit?: number;
  travelMode?: 'walk' | 'drive';
  planLabel?: string | null;
  picks: Pick[];
}
