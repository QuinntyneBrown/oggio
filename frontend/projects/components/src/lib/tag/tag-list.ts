import { Component, computed, input } from '@angular/core';
import { hasTag } from './tags';
import { TagTint } from './tag-tint';

/** The tags of one row: the first few, then how many more (L2-394). Tags are for staff only. */
@Component({
  selector: 'og-tag-list',
  host: { class: 'og-ui' },
  imports: [TagTint],
  styleUrl: './tag.scss',
  template: `
    @if (tags().length) {
      <span class="tags" role="list" [attr.aria-label]="label()">
        @for (tag of shown(); track tag) {
          <span role="listitem" class="tag" [class.tag--marked]="isMarked(tag)" [ogTagTint]="tag">{{
            tag
          }}</span>
        }
        @if (rest().length) {
          <span role="listitem" class="tags__more" [title]="rest().join(', ')"
            >+{{ rest().length }}<span class="sr-only"> more: {{ rest().join(', ') }}</span></span
          >
        }
      </span>
    }
  `,
})
export class TagList {
  readonly tags = input.required<readonly string[]>();
  /** Tags that were searched for. They come first and are ringed. */
  readonly marked = input<readonly string[]>([]);
  /** How many to show before "+n". 0 shows them all. */
  readonly most = input(3);
  readonly label = input('Tags');
  private readonly ordered = computed(() => [
    ...this.tags().filter((tag) => this.isMarked(tag)),
    ...this.tags().filter((tag) => !this.isMarked(tag)),
  ]);
  protected readonly shown = computed(() =>
    this.most() ? this.ordered().slice(0, this.most()) : this.ordered(),
  );
  protected readonly rest = computed(() => (this.most() ? this.ordered().slice(this.most()) : []));
  protected isMarked(tag: string) {
    return hasTag(this.marked(), tag);
  }
}
