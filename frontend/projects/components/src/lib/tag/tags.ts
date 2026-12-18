/** A tag in use and how many items carry it. */
export interface TagCount {
  tag: string;
  total: number;
}

export const TAG_LONGEST = 60;

/** The tag as it is stored: no space at either end and one space for each run of spaces. */
export function cleanTag(text: string) {
  return text.replace(/^ +| +$/g, '').replace(/ {2,}/g, ' ');
}

/** What is wrong with a cleaned tag, in the words the server uses, or null. */
export function tagProblem(tag: string): string | null {
  // A comma separates tags, and a tag is one line of plain text.
  if (/[,\p{Cc}\u2028\u2029]/u.test(tag)) return 'A tag can’t contain a comma or a line break.';
  if (!tag.trim()) return 'Enter a tag.';
  if (tag.length > TAG_LONGEST) return 'Keep a tag to 60 characters.';
  return null;
}

/** Two tags that differ only by letter case are the same tag. */
export const tagKey = (tag: string) => tag.toLowerCase();

export const hasTag = (tags: readonly string[], tag: string) =>
  tags.some((one) => tagKey(one) === tagKey(tag));
