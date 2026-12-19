import { Service, computed, inject, signal } from '@angular/core';
import { type TagStyle, tagKey } from '@oggio/components';
import { TagsApi, type TagInUse } from './tags-api';

/**
 * Every tag in use with its colour and meaning, read once for the whole of Oggio Admin (L2-400 criterion 4). Every
 * chip reads its colour from here through TAG_STYLES, so no page asks for a tag's colour on its own.
 */
@Service()
export class TagCatalogue {
  private readonly api = inject(TagsApi);
  readonly tags = signal<TagInUse[]>([]);
  readonly state = signal<'idle' | 'loading' | 'ready' | 'failed'>('idle');
  readonly styles = computed(
    () =>
      new Map<string, TagStyle>(
        this.tags()
          .filter((one) => (one.colour && one.colour !== 'sand') || one.meaning)
          .map((one) => [
            tagKey(one.tag),
            { colour: one.colour ?? 'sand', meaning: one.meaning ?? '' },
          ]),
      ),
  );
  private loading: Promise<void> | null = null;

  /** Reads the tags once; later calls wait for the same read. */
  ensure() {
    return (this.loading ??= this.load());
  }

  /** Reads the tags again, after a change. */
  reload() {
    return (this.loading = this.load());
  }

  /** Takes the tags a change answered with. */
  take(tags: TagInUse[]) {
    this.tags.set(tags);
    this.state.set('ready');
  }

  private async load() {
    if (this.state() !== 'ready') this.state.set('loading');
    try {
      this.take(await this.api.inUse());
    } catch {
      this.state.set('failed');
      // A failed read is tried again by the next page that asks.
      this.loading = null;
    }
  }
}
