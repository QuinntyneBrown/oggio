import {
  Directive,
  InjectionToken,
  computed,
  inject,
  input,
  signal,
  type Signal,
} from '@angular/core';
import { tagKey } from './tags';

/** The six tag colours (L2-400). Sand is the neutral chip, and the colour of a tag with none chosen. */
export const TAG_COLOURS = ['sand', 'sun', 'leaf', 'sky', 'rose', 'ink'] as const;
export type TagColour = (typeof TAG_COLOURS)[number];

/** A tag's colour and what it means. */
export interface TagStyle {
  colour: TagColour;
  meaning: string;
}

/**
 * Every tag's colour and meaning, by tag key. Oggio Admin provides it from the tags in use, so every chip in every
 * list, field and filter shows its colour without asking for it. With nothing provided, every tag is Sand.
 */
export const TAG_STYLES = new InjectionToken<Signal<ReadonlyMap<string, TagStyle>>>('TAG_STYLES', {
  factory: () => signal(new Map()),
});

/** Colours a `.tag` chip and gives it its meaning as a title. */
@Directive({
  selector: '[ogTagTint]',
  host: {
    '[class.tag--sun]': "colour() === 'sun'",
    '[class.tag--leaf]': "colour() === 'leaf'",
    '[class.tag--sky]': "colour() === 'sky'",
    '[class.tag--rose]': "colour() === 'rose'",
    '[class.tag--ink]': "colour() === 'ink'",
    '[attr.title]': 'meaning() || null',
  },
})
export class TagTint {
  readonly ogTagTint = input.required<string>();
  private readonly styles = inject(TAG_STYLES);
  private readonly style = computed(() => this.styles().get(tagKey(this.ogTagTint())));
  protected readonly colour = computed(() => this.style()?.colour ?? 'sand');
  protected readonly meaning = computed(() => this.style()?.meaning ?? '');
}
