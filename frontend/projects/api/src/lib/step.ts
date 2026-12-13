export interface Step {
  key: string;
  question: string;
  kind: 'name' | 'choice' | 'age' | 'text' | 'location' | 'interests';
  options: string[] | null;
  percent: number;
  optional: boolean;
  values: string[] | null;
}
