import { EventIndex, type SearchEvent, type SearchRequest, type SearchResult } from './event-index';

export type Work =
  | { type: 'index'; events: SearchEvent[]; first: string }
  | { type: 'search'; id: number; request: SearchRequest };
export interface Answer {
  id: number;
  result: SearchResult;
}

let index: EventIndex | undefined;
addEventListener('message', ({ data }: MessageEvent<Work>) => {
  if (data.type === 'index') {
    index = new EventIndex(data.events, data.first);
    return;
  }
  if (!index) throw new Error('Search index missing');
  const response: Answer = { id: data.id, result: index.search(data.request) };
  postMessage(response);
});
