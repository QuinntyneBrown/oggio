export interface Pick {
  confidence: string;
  title: string;
  when: string;
  venue: string;
  minutes: number;
  travel: string;
  price: string;
  url: string;
  imagePath?: string | null;
  reason: string;
  afterPlan?: string | null;
  verifiedToday: boolean;
  sample: boolean;
}
