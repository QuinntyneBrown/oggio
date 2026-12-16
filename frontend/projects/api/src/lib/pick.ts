import type { PublicScore } from './score';
export interface Pick {
  score?: PublicScore;
  id?: string;
  ages?: string;
  todayPlanId?: string | null;
  inTodaysPlans?: boolean;
  confidence: string;
  title: string;
  when: string;
  venue: string;
  minutes: number;
  travel: string;
  price: string;
  audience?: string | null;
  provider?: string | null;
  url: string;
  imagePath?: string | null;
  reason: string;
  afterPlan?: string | null;
  verifiedToday: boolean;
}
