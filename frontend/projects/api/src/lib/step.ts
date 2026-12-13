export interface Step {
  key: string;
  question: string;
  kind: 'name' | 'choice';
  options: string[] | null;
  percent: number;
  optional: boolean;
  values: string[] | null;
}
