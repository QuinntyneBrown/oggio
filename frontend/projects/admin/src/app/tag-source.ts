import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  model,
  signal,
} from '@angular/core';
import { Button, FormField, Icon, tagKey, TagTint, TextField } from '@oggio/components';
import { plain } from './collection-words';
import { TagCatalogue } from './tag-catalogue';

const most = 10;

/** The tags a carousel fills itself from, in the order chosen, picked from the tags in use (L2-412 criteria 2 and 7). */
@Component({
  selector: 'og-tag-source',
  imports: [Button, FormField, Icon, TagTint, TextField],
  styleUrl: './tag-source.scss',
  template: `
    <section aria-labelledby="tags-title">
      <h2 id="tags-title">
        Tags <span class="small muted">{{ tags().length }} of {{ most }}</span>
      </h2>
      @if (tags().length) {
        <ul class="chosen" aria-label="Chosen tags">
          @for (tag of chosen(); track tag.key) {
            <li>
              <span class="tag" [ogTagTint]="tag.name"
                >{{ tag.name }}{{ tag.used ? '' : ' · not in use'
                }}<button
                  type="button"
                  class="tag__remove"
                  [attr.data-key]="tag.key"
                  [attr.aria-label]="'Remove ' + tag.name"
                  (click)="remove(tag.name)"
                >
                  <og-icon name="x" /></button
              ></span>
            </li>
          }
        </ul>
      }
      @if (tags().length < most) {
        <og-form-field label="Add a tag" [error]="error()">
          <og-text-field
            type="search"
            icon="search"
            placeholder="Type to find a tag in use"
            autocomplete="off"
            [value]="typed()"
            (valueChange)="typed.set($event)"
          />
        </og-form-field>
        @if (catalogue.state() === 'failed') {
          <p class="small muted">
            Tags in use couldn’t load.
            <og-button variant="link" (activated)="catalogue.reload()">Try again</og-button>
          </p>
        } @else if (offers().length) {
          <ul class="offers" aria-label="Tags in use">
            @for (offer of offers(); track offer.tag) {
              <li>
                <!-- Named "Add {tag} {n} items" from what it shows, so the name holds every visible word. -->
                <button type="button" (click)="add(offer.tag)">
                  <span class="sr-only">Add </span
                  ><span class="tag" [ogTagTint]="offer.tag">{{ offer.tag }}</span
                  ><span class="count">{{
                    offer.total === 1 ? '1 item' : offer.total + ' items'
                  }}</span>
                </button>
              </li>
            }
          </ul>
        } @else if (catalogue.state() === 'ready') {
          <p class="small muted">
            {{
              typed().trim()
                ? 'No tag in use matches “' + typed().trim() + '”.'
                : 'Every tag in use is chosen.'
            }}
          </p>
        }
      } @else {
        @if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        }
        <p class="small muted">{{ most }} tags are chosen. Remove one to add another.</p>
      }
      <p class="sr-only" role="status">{{ said() }}</p>
    </section>
  `,
})
export class TagSource {
  protected readonly catalogue = inject(TagCatalogue);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly most = most;
  /** The chosen tags, in order. */
  readonly tags = model.required<string[]>();
  readonly error = input('');
  protected readonly typed = signal('');
  protected readonly said = signal('');
  private readonly inUse = computed(
    () => new Map(this.catalogue.tags().map((one) => [tagKey(one.tag), one])),
  );
  protected readonly chosen = computed(() =>
    this.tags().map((name) => ({
      name,
      key: tagKey(name),
      // Until the tags in use are read, no chip is called unused.
      used: this.catalogue.state() !== 'ready' || this.inUse().has(tagKey(name)),
    })),
  );
  protected readonly offers = computed(() => {
    const taken = new Set(this.tags().map(tagKey));
    const words = plain(this.typed().trim());
    return this.catalogue
      .tags()
      .filter((one) => !taken.has(tagKey(one.tag)) && plain(one.tag).includes(words));
  });

  constructor() {
    void this.catalogue.ensure();
  }

  /** The field to add a tag, or the first remove button once ten are chosen. */
  focus() {
    this.host.querySelector<HTMLElement>('input, .tag__remove')?.focus();
  }
  protected add(tag: string) {
    if (this.tags().length >= most) return;
    this.tags.set([...this.tags(), tag]);
    this.typed.set('');
    this.said.set(`${tag} added, ${this.tags().length} of ${most}`);
    // The button is gone once its tag is chosen, so typing goes on in the field.
    this.focusOn(() => this.host.querySelector('input'));
  }
  protected remove(tag: string) {
    const tags = this.tags();
    const index = tags.indexOf(tag);
    const next = tags[index + 1];
    this.tags.set(tags.filter((one) => one !== tag));
    this.said.set(`${tag} removed`);
    this.focusOn(() =>
      next
        ? this.host.querySelector(`[data-key="${CSS.escape(tagKey(next))}"]`)
        : this.host.querySelector('input'),
    );
  }
  private focusOn(find: () => Element | null) {
    afterNextRender(() => (find() as HTMLElement | null)?.focus(), { injector: this.injector });
  }
}
