import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, output, signal, viewChild } from '@angular/core';
import {
  Alert,
  Button,
  Dialog,
  FormField,
  Icon,
  Select,
  TAG_COLOURS,
  TagTint,
  Textarea,
  TextField,
  cleanTag,
  tagKey,
  tagProblem,
  type TagColour,
} from '@oggio/components';
import { Feedback } from './feedback';
import { TagCatalogue } from './tag-catalogue';
import { TagsApi, type TagInUse } from './tags-api';

type Sort = 'used' | 'az' | 'new';
const plural = (count: number, one: string, many = one + 's') =>
  `${count} ${count === 1 ? one : many}`;
const day = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', timeZone: 'UTC' });

/**
 * Oggio Admin › Tags › Manage tags: every tag in use with its colour, meaning, counts and who first added it, and
 * the dialogs that rename, recolour, merge and delete one on every item at once (L2-398, L2-399, L2-400).
 */
@Component({
  selector: 'og-manage-tags',
  imports: [Alert, Button, Dialog, Feedback, FormField, Icon, Select, TagTint, Textarea, TextField],
  templateUrl: './manage-tags.html',
  styleUrl: './manage-tags.scss',
})
export class ManageTags {
  private readonly api = inject(TagsApi);
  private readonly catalogue = inject(TagCatalogue);
  private readonly feedback = viewChild.required(Feedback);
  /** A tag's chip was chosen: find what carries it. */
  readonly find = output<string>();
  /** Tags changed, so what Find by tag shows is out of date. */
  readonly changed = output<void>();

  protected readonly colours = TAG_COLOURS.map((colour) => ({
    colour,
    label: colour[0].toUpperCase() + colour.slice(1),
  }));
  protected readonly sorts = [
    { value: 'used', label: 'Most used' },
    { value: 'az', label: 'A–Z' },
    { value: 'new', label: 'Newest' },
  ];
  protected readonly words = signal('');
  protected readonly sort = signal<string>('used');
  protected readonly tags = this.catalogue.tags;
  protected readonly state = this.catalogue.state;

  constructor() {
    void this.catalogue.ensure();
  }
  protected retry() {
    void this.catalogue.reload();
  }
  protected readonly shown = computed(() => {
    const words = this.words().trim().toLowerCase();
    const found = this.tags().filter(
      (one) =>
        !words ||
        one.tag.toLowerCase().includes(words) ||
        (one.meaning ?? '').toLowerCase().includes(words),
    );
    const sort = this.sort() as Sort;
    if (sort === 'az')
      return [...found].sort((a, b) => a.tag.localeCompare(b.tag, 'en', { sensitivity: 'base' }));
    if (sort === 'new')
      return [...found].sort((a, b) => (b.addedAt ?? '').localeCompare(a.addedAt ?? ''));
    return found;
  });

  protected readonly editing = signal<TagInUse | null>(null);
  protected readonly merging = signal<TagInUse | null>(null);
  protected readonly deleting = signal<TagInUse | null>(null);
  protected readonly name = signal('');
  protected readonly colour = signal<TagColour>('sand');
  protected readonly meaning = signal('');
  protected readonly into = signal('');
  protected readonly busy = signal(false);
  protected readonly failed = signal('');

  protected readonly cleaned = computed(() => cleanTag(this.name()));
  protected readonly nameProblem = computed(() =>
    this.editing() ? tagProblem(this.cleaned()) : null,
  );
  /** The tag in use that the new name would merge into. */
  protected readonly target = computed(() => {
    const from = this.editing();
    const key = tagKey(this.cleaned());
    if (!from || key === tagKey(from.tag)) return null;
    return this.tags().find((one) => tagKey(one.tag) === key) ?? null;
  });
  protected readonly others = computed(() =>
    this.tags()
      .filter((one) => one.tag !== this.merging()?.tag)
      .map((one) => ({ value: one.tag, label: one.tag })),
  );

  protected byLine(tag: TagInUse) {
    if (!tag.addedBy) return '';
    return tag.addedAt ? `${tag.addedBy} · ${day.format(new Date(tag.addedAt))}` : tag.addedBy;
  }
  protected items(tag: TagInUse) {
    return plural(tag.total, 'item');
  }
  protected comesOff(tag: TagInUse) {
    return `It comes off ${plural(tag.events, 'event')}, ${plural(tag.restaurants, 'restaurant')} and ${plural(tag.films, 'film')}. A query that uses it finds nothing for that part.`;
  }

  protected edit(tag: TagInUse) {
    this.failed.set('');
    this.name.set(tag.tag);
    this.colour.set(tag.colour ?? 'sand');
    this.meaning.set(tag.meaning ?? '');
    this.editing.set(tag);
  }
  protected merge(tag: TagInUse) {
    this.failed.set('');
    this.into.set(this.tags().find((one) => one.tag !== tag.tag)?.tag ?? '');
    this.merging.set(tag);
  }
  protected remove(tag: TagInUse) {
    this.failed.set('');
    this.deleting.set(tag);
  }
  protected close() {
    if (this.busy()) return;
    this.editing.set(null);
    this.merging.set(null);
    this.deleting.set(null);
  }

  protected save() {
    const from = this.editing();
    if (!from || this.nameProblem()) return;
    const to = this.cleaned();
    const target = this.target();
    const meaning = this.meaning().trim();
    const renamed = to !== from.tag;
    const styled =
      !target && (this.colour() !== (from.colour ?? 'sand') || meaning !== (from.meaning ?? ''));
    if (!renamed && !styled) return this.close();
    return this.run(async () => {
      let tags: TagInUse[] | null = null;
      if (renamed) tags = await this.api.rename(from.tag, to);
      if (styled) tags = await this.api.style(to, this.colour(), meaning);
      return [
        tags!,
        target
          ? `Merged “${from.tag}” into “${target.tag}”.`
          : renamed
            ? `Saved “${to}”. Every tagged item shows the new name.`
            : `Saved “${to}”.`,
      ];
    }, from.tag);
  }
  protected mergeNow() {
    const from = this.merging();
    const into = this.into();
    if (!from || !into) return;
    return this.run(
      async () => [await this.api.rename(from.tag, into), `Merged “${from.tag}” into “${into}”.`],
      from.tag,
    );
  }
  protected deleteNow() {
    const tag = this.deleting();
    if (!tag) return;
    return this.run(async () => [await this.api.remove(tag.tag), `Deleted “${tag.tag}”.`], tag.tag);
  }

  /** Sends one change. A failure keeps the dialog open and says why; a tag gone meanwhile reloads the list. */
  private async run(change: () => Promise<[TagInUse[], string]>, tag: string) {
    if (this.busy()) return;
    this.busy.set(true);
    this.failed.set('');
    try {
      const [tags, said] = await change();
      this.catalogue.take(tags);
      this.busy.set(false);
      this.close();
      this.feedback().show(said);
      this.changed.emit();
    } catch (failure) {
      this.busy.set(false);
      const gone = failure instanceof HttpErrorResponse && failure.status === 404;
      const refused = failure instanceof HttpErrorResponse && failure.status === 400;
      const problems =
        (failure instanceof HttpErrorResponse
          ? (failure.error as { problems?: string[] } | null)?.problems
          : null) ?? [];
      this.failed.set(
        gone
          ? (problems[0] ?? `Nobody uses “${tag}” any more.`)
          : refused && problems[0]
            ? problems[0]
            : 'Couldn’t save the change. Try again.',
      );
      if (gone) {
        void this.catalogue.reload();
        this.changed.emit();
      }
    }
  }
}
