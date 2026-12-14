export interface Step {
  key: string;
  question: string;
  kind: 'name' | 'choice' | 'age' | 'location' | 'interests' | 'travel' | 'plans';
  options: string[] | null;
  percent: number;
  optional: boolean;
  values: string[] | null;
}
