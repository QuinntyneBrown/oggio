import type { Pick } from '@oggio/api';
export interface Reasoner {
  available(): Promise<boolean>;
  explain(item: Pick): Promise<string>;
}
