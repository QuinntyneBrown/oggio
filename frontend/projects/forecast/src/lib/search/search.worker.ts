import { EventIndex, type SearchEvent, type SearchRequest, type SearchResult } from './event-index';

export type Work =
  | { type: 'index'; events: SearchEvent[]; first: string; days: 7 | 30 }
  | { type: 'search'; id: number; request: SearchRequest };
export interface Answer {
  id: number;
  result: SearchResult;
}

let index: EventIndex | undefined;
addEventListener('message', ({ data }: MessageEvent<Work>) => {
  if (data.type === 'index') {
    index = new EventIndex(data.events, data.first, data.days);
    return;
  }
  if (!index) throw new Error('Search index missing');
  const response: Answer = { id: data.id, result: index.search(data.request) };
  postMessage(response);
});
