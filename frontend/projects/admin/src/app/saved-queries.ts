import { Component, ElementRef, inject, signal } from '@angular/core';
import { Button, Dialog, Icon } from '@oggio/components';
import { SavedSearches } from './saved-searches';

/** Saved searches as a menu and a dialog, for a page that has room for neither (L2-354). */
@Component({
  selector: 'og-saved-queries',
  imports: [Button, Dialog, Icon],
  template: `
    <button type="button" class="tool" [attr.aria-expanded]="open()" (click)="toggle()">
      <og-icon name="bookmark" />Saved queries
    </button>
    <button type="button" class="tool" (click)="begin()">
      <og-icon name="bookmark-plus" />Save query
    </button>
    @if (open()) {
      <section aria-label="Saved queries">
        <h3>Saved queries</h3>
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
          <p>None yet. Save query keeps the one in use for you, in this browser.</p>
        }
        @if (message()) {
          <p role="status">{{ message() }}</p>
        }
      </section>
    }
    <og-dialog [heading]="editing() ? 'Rename this query' : 'Save this query'" [(open)]="saving">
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
    '(keydown.escape)': 'open.set(false)',
  },
})
export class SavedQueries extends SavedSearches {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  protected readonly saving = signal(false);

  protected begin() {
    this.open.set(false);
    this.toggle();
    this.open.set(false);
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
}
