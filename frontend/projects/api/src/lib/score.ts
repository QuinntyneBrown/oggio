/** The public score of an event. A reason is present only when the Oggio team set the number. */
export interface PublicScore {
  number: number | null;
  reason?: string | null;
}

export interface ScoreBreakdown extends PublicScore {
  sources: number;
  updatedAt: string | null;
  factors: { label: string; weight: number; rating: number; reason: string }[];
}
