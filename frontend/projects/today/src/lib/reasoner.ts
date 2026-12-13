import type { Pick } from '@oggio/api';
export interface Reasoner {
  available(): boolean;
  explain(item: Pick): Promise<string>;
}
