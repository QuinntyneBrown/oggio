/** The four verdicts of the public score (L2-120). `null` means too little evidence. */
export function scoreVerdict(score: number | null) {
  if (score === null) return { kind: 'new', verdict: 'Not enough to score' } as const;
  if (score >= 85) return { kind: 'favourite', verdict: 'Family favourite' } as const;
  if (score >= 60) return { kind: 'worth', verdict: 'Worth the trip' } as const;
  return { kind: 'skip', verdict: 'Not for most' } as const;
}
