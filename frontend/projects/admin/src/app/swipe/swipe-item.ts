import type { IconName } from '@oggio/components';

/** One thing to swipe: an event, a restaurant or a film (L2-407). */
export interface SwipeItem {
  id: string;
  title: string;
  image: { src: string; alt: string } | null;
  /** Up to three short lines under the title, each with an icon. */
  lines: readonly { icon: IconName; text: string }[];
  tags: readonly string[];
  /** A dot and a word, such as "Published" or "Draft". */
  status: { label: string; on: boolean } | null;
  /** The organiser's page, opened in a new tab, when the event has one (L2-407 criterion 11). */
  site: string | null;
  /** Where "Details" goes, as router commands. */
  details: readonly string[] | null;
  /** What the image generator is asked for (L2-410). */
  prompt: string;
}
