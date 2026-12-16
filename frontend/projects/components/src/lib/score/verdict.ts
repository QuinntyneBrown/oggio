/** The four verdicts of the public score (L2-120). `null` means too little evidence. */
export function scoreVerdict(score: number | null) {
  if (score === null) return { kind: 'new', verdict: 'Not enough to score', word: 'New' } as const;
  if (score >= 85) return { kind: 'favourite', verdict: 'Family favourite', word: 'Favourite' } as const;
  if (score >= 60) return { kind: 'worth', verdict: 'Worth the trip', word: 'Worth it' } as const;
  return { kind: 'skip', verdict: 'Not for most', word: 'Mixed' } as const;
}
