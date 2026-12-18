import { HttpErrorResponse } from '@angular/common/http';
import { Component, effect, inject, input, output, signal, untracked } from '@angular/core';
import { TagInput, type TagCount } from '@oggio/components';
import { TagsApi, type TagKind } from './tags-api';

/**
 * The Tags field of one event, restaurant or film (L2-393). Each change is saved at once. A failed save puts the
 * tags back as they are stored.
 */
@Component({
  selector: 'og-item-tags',
  imports: [TagInput],
  template: `
    <og-tag-input
      [tags]="tags()"
      [suggestions]="inUse()"
      [error]="error()"
      [status]="said()"
      (changed)="change($event)"
    />
  `,
  styles: `
    :host {
      display: block;
      min-width: 0;
    }
  `,
})
export class ItemTags {
  private readonly api = inject(TagsApi);
  readonly kind = input.required<TagKind>();
  readonly item = input.required<string>();
  /** The tags when a list already holds them. Without it they are read from the server. */
  readonly known = input<readonly string[] | null>(null);
  /** The tags as stored after each save. */
  readonly saved = output<string[]>();

  protected readonly tags = signal<readonly string[]>([]);
  protected readonly inUse = signal<TagCount[]>([]);
  protected readonly error = signal<string | null>(null);
  protected readonly said = signal('');
  private stored: readonly string[] = [];
  // Saves go one after another, so a quick second change is not overtaken by the first.
  private last: Promise<unknown> = Promise.resolve();

  constructor() {
    effect(() => {
      const [kind, item, known] = [this.kind(), this.item(), this.known()];
      untracked(() => void this.load(kind, item, known));
    });
  }

  private async load(kind: TagKind, item: string, known: readonly string[] | null) {
    this.stored = known ?? [];
    this.tags.set(this.stored);
    void this.suggest();
    if (known) return;
    try {
      this.stored = await this.api.of(kind, item);
      this.tags.set(this.stored);
    } catch {
      this.error.set('Tags couldn’t load. Reload the page.');
    }
  }

  private async suggest() {
    try {
      this.inUse.set(await this.api.inUse());
    } catch {
      // The field still works without suggestions.
    }
  }

  protected change(next: string[]) {
    this.tags.set(next);
    this.error.set(null);
    this.said.set('');
    const [kind, item] = [this.kind(), this.item()];
    this.last = this.last.then(async () => {
      try {
        this.stored = await this.api.save(kind, item, next);
        this.said.set('Tags saved');
        this.saved.emit([...this.stored]);
        void this.suggest();
      } catch (failure) {
        const problems =
          failure instanceof HttpErrorResponse && failure.status === 400
            ? (failure.error as { problems?: string[] } | null)?.problems
            : null;
        this.error.set(problems?.[0] ?? 'Tags weren’t saved. Try again.');
      }
      this.tags.set(this.stored);
    });
  }
}
