import type { ParamMap } from '@angular/router';
import { cleanTag, hasTag, type TagChoice } from '@oggio/components';

export const noTags: TagChoice = { must: [], not: [], match: 'all' };

/** A tag never holds a comma, so one separates the tags of `tags` and `notTags` in the address (L2-394). */
function list(text: string | null) {
  const tags: string[] = [];
  for (const tag of (text ?? '').split(',').map(cleanTag))
    if (tag && !hasTag(tags, tag)) tags.push(tag);
  return tags;
}

/** The tag filter an address asks for. */
export function tagsAsked(params: ParamMap): TagChoice {
  const must = list(params.get('tags'));
  return {
    must,
    not: list(params.get('notTags')),
    match: params.get('match') === 'any' && must.length > 1 ? 'any' : 'all',
  };
}

/** The tag filter as the address keeps it. Each is left out when it says nothing. */
export function tagParams({ must, not, match }: TagChoice) {
  return {
    tags: must.join(',') || null,
    notTags: not.join(',') || null,
    match: match === 'any' && must.length > 1 ? 'any' : null,
  };
}
