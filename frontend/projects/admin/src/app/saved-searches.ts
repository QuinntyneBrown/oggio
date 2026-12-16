import { Component, inject, input, signal } from '@angular/core';
import { Button } from '@oggio/components';
import { AdminApi } from './admin-api';
import { compile } from './event-query';

interface Saved {
  name: string;
  query: string;
}

@Component({
  selector: 'og-saved-searches',
  imports: [Button],
  template: `
    <og-button variant="link" (activated)="toggle()">Saved searches</og-button>
    @if (open()) {
      <section aria-label="Saved searches">
        <p class="small">Saved for this admin in this browser. Save the applied search and sort.</p>
        <div>
          <label
            >Search name
            <input
              #name
              maxlength="60"
              [value]="title()"
              (input)="title.set(name.value)"
              (keydown.enter)="$event.preventDefault(); save()"
          /></label>
          <og-button size="sm" (activated)="save()">{{
            editing() ? 'Save name' : 'Save search'
          }}</og-button>
        </div>
        @if (message()) {
          <p role="status">{{ message() }}</p>
        }
        @for (item of entries(); track item.name) {
          <div>
            <og-button variant="link" (activated)="use(item)">Use {{ item.name }}</og-button>
            <button class="text-action" type="button" (click)="rename(item); name.focus()">
              Rename <span class="sr-only">{{ item.name }}</span>
            </button>
            <button class="text-action" type="button" (click)="remove(item); name.focus()">
              Delete <span class="sr-only">{{ item.name }}</span>
            </button>
          </div>
        } @empty {
          <p class="small">No saved searches</p>
        }
      </section>
    }
  `,
  styles: `
    :host {
      display: block;
      max-width: 100%;
      min-width: 0;
    }
    section {
      padding: 1rem;
      border: var(--admin-line);
      border-radius: 1rem;
      overflow-wrap: anywhere;
    }
    div {
      display: flex;
      flex-wrap: wrap;
      gap: 0.75rem;
      align-items: center;
      margin-top: 0.5rem;
    }
    label {
      min-width: 0;
    }
    input {
      color: inherit;
      background: var(--color-bg-surface);
      font: inherit;
      max-width: 100%;
      min-height: 2.75rem;
      padding: 0.5rem;
      border: 1px solid var(--color-border-strong);
      border-radius: 0.75rem;
    }
  `,
})
export class SavedSearches {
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
    this.entries.set([]);
    this.reset();
    if (!this.open()) return;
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
}
