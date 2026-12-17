import { Component, computed, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { Button, Dialog, Icon } from '@oggio/components';
import { AdminApi } from './admin-api';
import { compile } from './event-query';

interface Saved {
  name: string;
  query: string;
}

/** This admin's saved searches in this browser: a menu to use them and a dialog to keep one (L2-251, L2-354). */
@Component({
  selector: 'og-saved-queries',
  imports: [Button, Dialog, Icon],
  template: `
    <button
      #opener
      type="button"
      class="tool"
      [attr.aria-label]="'Saved ' + nouns()"
      [attr.aria-expanded]="open()"
      (click)="toggle()"
    >
      <og-icon name="bookmark" /><span>Saved {{ nouns() }}</span>
    </button>
    <button type="button" class="tool" [attr.aria-label]="'Save ' + noun()" (click)="begin()">
      <og-icon name="bookmark-plus" /><span>Save {{ noun() }}</span>
    </button>
    @if (open()) {
      <section [attr.aria-label]="'Saved ' + nouns()">
        <h3>Saved {{ nouns() }}</h3>
        @for (item of entries(); track item.name) {
          <div>
            <button type="button" class="use" (click)="use(item)">
              <span class="sr-only">Use </span><b>{{ item.name }}</b
              ><code>{{ item.query }}</code>
            </button>
            <button type="button" class="text-action" (click)="change(item)">
              Rename<span class="sr-only"> {{ item.name }}</span>
            </button>
            <button type="button" class="text-action" (click)="remove(item)">
              Delete<span class="sr-only"> {{ item.name }}</span>
            </button>
          </div>
        } @empty {
          <p>None yet. Save {{ noun() }} keeps the one in use for you, in this browser.</p>
        }
        @if (message()) {
          <p role="status">{{ message() }}</p>
        }
      </section>
    }
    <og-dialog [heading]="(editing() ? 'Rename this ' : 'Save this ') + noun()" [(open)]="saving">
      <label
        >Name
        <input
          #name
          maxlength="60"
          [value]="title()"
          (input)="title.set(name.value)"
          (keydown.enter)="$event.preventDefault(); finish()"
      /></label>
      <code>{{ editing()?.query ?? search().current() }}</code>
      @if (message()) {
        <p role="alert">{{ message() }}</p>
      }
      <og-button actions variant="ghost" (activated)="saving.set(false)">Cancel</og-button>
      <og-button actions (activated)="finish()">Save</og-button>
    </og-dialog>
  `,
  styles: `
    :host {
      position: relative;
      display: flex;
      flex-wrap: wrap;
      gap: 0.25rem;
      --icon-size: 1rem;
    }
    .tool {
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
      min-height: 2.75rem;
      padding-inline: 0.75rem;
      border-radius: var(--pill);
      color: var(--muted);
      font: var(--button);
    }
    .tool:hover,
    .tool[aria-expanded='true'],
    .use:hover {
      background: var(--soft);
      color: var(--ink);
    }
    @media (width < 48rem) {
      :host(.compact) .tool {
        justify-content: center;
        min-width: 2.75rem;
      }
      :host(.compact) .tool span {
        display: none;
      }
    }
    section {
      position: absolute;
      z-index: 2;
      top: calc(100% + 0.25rem);
      right: 0;
      width: min(22.5rem, 100vw - 2.5rem);
      padding: 0.375rem;
      border-radius: 1rem;
      background: var(--color-bg-surface);
      box-shadow:
        var(--floating-shadow),
        0 0 0 1px var(--line);
    }
    @media (width < 48rem) {
      section {
        right: auto;
        left: 0;
      }
      :host(.compact) section {
        right: 0;
        left: auto;
      }
    }
    h3,
    section p {
      margin: 0;
      padding: 0.5rem 0.75rem;
      color: var(--muted);
      font: var(--caption);
    }
    h3 {
      font-weight: 600;
    }
    section div {
      display: flex;
      flex-wrap: wrap;
      column-gap: 0.75rem;
      padding-left: 0.75rem;
    }
    .use {
      display: grid;
      flex: 1 1 100%;
      gap: 0.125rem;
      min-height: 2.75rem;
      margin-left: -0.75rem;
      padding: 0.625rem 0.75rem;
      border-radius: 0.75rem;
      text-align: left;
    }
    code {
      color: var(--muted);
      font-size: 0.75rem;
      overflow-wrap: anywhere;
    }
    og-dialog code {
      display: block;
      margin-top: 1rem;
      padding: 0.5rem 0.75rem;
      border-radius: 0.75rem;
      background: var(--soft);
    }
    label {
      display: grid;
      gap: 0.375rem;
      font-weight: 600;
    }
    input {
      min-height: 3rem;
      padding: 0.5rem 0.75rem;
      border: 1px solid var(--color-border-strong);
      border-radius: 0.75rem;
      background: var(--color-bg-surface);
      color: inherit;
      font: inherit;
      font-weight: 400;
    }
    [role='alert'] {
      margin-top: 0.75rem;
      color: var(--color-danger-fg);
    }
  `,
  host: {
    '(document:click)': 'leave($event)',
    '(keydown.escape)': 'escape($event)',
    '[class.compact]': 'compact()',
  },
})
export class SavedQueries {
  /** What this page calls one: a query on Sources, a search in the event picker. */
  readonly noun = input<'query' | 'search'>('query');
  /** Icons alone on a phone, where the buttons share a line with a title. */
  readonly compact = input(false);
  protected readonly nouns = computed(() => (this.noun() === 'query' ? 'queries' : 'searches'));
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly opener = viewChild.required<ElementRef<HTMLButtonElement>>('opener');
  readonly search = input.required<{
    apply: (query: string) => boolean;
    current: () => string;
    switch: (mode: 'Filters') => void;
  }>();
  readonly validate = input<(query: string) => unknown>(compile);
  readonly namespace = input('searches');
  private readonly api = inject(AdminApi);
  protected readonly open = signal(false);
  protected readonly message = signal('');
  protected readonly entries = signal<Saved[]>([]);
  protected readonly title = signal('');
  protected readonly editing = signal<Saved | null>(null);

  private key() {
    const id = this.api.session()?.me?.id;
    if (!id) throw new Error('No admin');
    return 'oggio.admin.' + this.namespace() + '.v1.' + id;
  }
  protected toggle() {
    this.open.update((v) => !v);
    if (this.open()) this.load();
  }
  private load() {
    this.entries.set([]);
    this.reset();
    try {
      const saved: unknown = JSON.parse(localStorage.getItem(this.key()) ?? '[]');
      if (!Array.isArray(saved)) throw new Error();
      for (const item of saved) {
        if (
          typeof item?.name !== 'string' ||
          !item.name.trim() ||
          item.name.length > 60 ||
          typeof item.query !== 'string'
        )
          throw new Error();
        this.validate()(item.query);
      }
      this.entries.set(saved);
    } catch {
      this.message.set('Couldn’t read searches. Filters and Query still work.');
    }
  }
  private reset() {
    this.title.set('');
    this.editing.set(null);
    this.message.set('');
  }
  protected rename(item: Saved) {
    this.editing.set(item);
    this.title.set(item.name);
  }
  protected use(item: Saved) {
    if (this.search().apply(item.query)) {
      this.open.set(false);
      this.search().switch('Filters');
    } else this.message.set('Invalid saved query. Try another search.');
  }
  private write(entries: Saved[]) {
    try {
      localStorage.setItem(this.key(), JSON.stringify(entries));
      this.entries.set(entries);
      this.reset();
    } catch {
      this.message.set('Couldn’t save changes in this browser.');
    }
  }
  protected remove(item: Saved) {
    this.write(this.entries().filter((e) => e !== item));
  }
  protected save() {
    const name = this.title().trim();
    const editing = this.editing();
    if (
      !name ||
      name.length > 60 ||
      this.entries().some((e) => e !== editing && e.name.toLowerCase() === name.toLowerCase())
    ) {
      this.message.set('Enter a unique name of 1 to 60 characters.');
      return;
    }
    const query = editing?.query ?? this.search().current();
    try {
      this.validate()(query);
    } catch {
      this.message.set('Shorten or correct the query first.');
      return;
    }
    this.write(
      editing
        ? this.entries().map((e) => (e === editing ? { name, query } : e))
        : [...this.entries(), { name, query }],
    );
  }
  protected readonly saving = signal(false);

  protected begin() {
    this.open.set(false);
    this.load();
    this.saving.set(true);
  }
  protected change(item: { name: string; query: string }) {
    this.rename(item);
    this.open.set(false);
    this.saving.set(true);
  }
  protected finish() {
    this.save();
    if (this.message()) return;
    this.saving.set(false);
    this.open.set(true);
  }
  /** A click anywhere else closes the menu. One on a row that has gone is not elsewhere. */
  protected leave(event: Event) {
    const target = event.target as Node;
    if (target.isConnected && !this.host.nativeElement.contains(target)) this.open.set(false);
  }
  /** Escape closes the menu first, and a dialog around it only after that. */
  protected escape(event: Event) {
    if (!this.open()) return;
    event.preventDefault();
    event.stopPropagation();
    this.open.set(false);
    this.opener().nativeElement.focus();
  }
}
