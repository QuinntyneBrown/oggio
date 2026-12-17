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
import { Alert, Announcement, Icon } from '@oggio/components';
import { CollectionSectionFields } from './collection-section-fields';
import {
  newSection,
  sectionKinds,
  sectionTitle,
  sourceName,
  type EditedSection,
  type Problems,
} from './collection-words';
import type { CollectionChoice, CollectionSection } from './collections-api';

const most = 12;

/** The blocks of the page under the hero, in order. One is open at a time (L2-329). */
@Component({
  selector: 'og-collection-sections',
  imports: [Alert, Announcement, CollectionSectionFields, Icon],
  styleUrl: './collection-sections.scss',
  template: `
    <section aria-labelledby="sections-title">
      <h2 id="sections-title">Page sections</h2>
      <p class="note">
        In order, under the hero. Carousels can show this collection, another one, or a query.
      </p>
      @if (problems()['sections']; as problem) {
        <og-alert tone="danger">{{ problem }}</og-alert>
      }
      <ol aria-label="Sections">
        @for (row of rows(); track $index; let index = $index) {
          <li [class.is-open]="open() === index">
            <div class="head">
              <span class="kind"><og-icon [name]="row.icon" /></span>
              <button
                type="button"
                class="open"
                [attr.data-key]="index + ' open'"
                [attr.aria-expanded]="open() === index"
                [attr.aria-controls]="open() === index ? 'section-body' : null"
                (click)="open.set(open() === index ? -1 : index)"
              >
                <span class="words">
                  <small>{{ row.label }}</small>
                  <strong>{{ row.summary }}</strong>
                </span>
                <og-icon name="chevron-down" />
              </button>
              <span class="tools">
                <button
                  type="button"
                  [attr.data-key]="index + ' up'"
                  [attr.aria-label]="'Move up: ' + row.title"
                  [disabled]="index === 0"
                  (click)="move(index, -1)"
                >
                  <og-icon name="arrow-up" />
                </button>
                <button
                  type="button"
                  [attr.data-key]="index + ' down'"
                  [attr.aria-label]="'Move down: ' + row.title"
                  [disabled]="index === rows().length - 1"
                  (click)="move(index, 1)"
                >
                  <og-icon name="arrow-down" />
                </button>
                <button
                  type="button"
                  class="remove"
                  [attr.data-key]="index + ' remove'"
                  [attr.aria-label]="'Remove: ' + row.title"
                  [disabled]="rows().length === 1"
                  (click)="remove(index)"
                >
                  <og-icon name="trash" />
                </button>
              </span>
            </div>
            @if (row.waits) {
              <p class="waits">
                {{
                  emailsReady()
                    ? 'Email updates are off — turn them on in Email updates'
                    : 'Email updates can’t go out yet, so the page leaves this out'
                }}
              </p>
            }
            @if (open() === index) {
              <og-collection-section-fields
                id="section-body"
                [section]="sections()[index]"
                (sectionChange)="change(index, $event)"
                [index]="index"
                [others]="others()"
                [problems]="problems()"
              />
            }
          </li>
        }
      </ol>
      @if (rows().length >= most) {
        <p class="note">A page can have 12 sections.</p>
      } @else if (adding()) {
        <div class="kinds" role="group" aria-label="Add section">
          @for (kind of kinds(); track kind.kind) {
            <button type="button" [disabled]="kind.used" (click)="add(kind.kind)">
              <og-icon [name]="kind.icon" />
              <span
                >{{ kind.label }}
                @if (kind.used) {
                  <small>This page already has one</small>
                }
              </span>
            </button>
          }
        </div>
      } @else {
        <button type="button" class="add" data-field="sections" (click)="start()">
          <og-icon name="plus" />Add section
        </button>
      }
      <og-announcement [message]="said()" />
    </section>
  `,
})
export class CollectionSections {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);
  readonly sections = model.required<readonly EditedSection[]>();
  readonly others = input.required<readonly CollectionChoice[]>();
  readonly emailsOff = input.required<boolean>();
  /** False until the server can send emails, whatever the collection chose. */
  readonly emailsReady = input.required<boolean>();
  readonly problems = input.required<Problems>();
  protected readonly most = most;
  protected readonly adding = signal(false);
  protected readonly said = signal('');
  /** The place of the open section, or -1. The first starts open. */
  protected readonly open = signal(0);
  protected readonly rows = computed(() =>
    this.sections().map((section) => {
      const title = sectionTitle(section);
      const from = section.kind === 'carousel' && sourceName(section.source, this.others());
      return {
        ...sectionKinds[section.kind],
        title,
        summary: from ? `${title} · from ${from}` : title,
        waits: section.kind === 'signup' && this.emailsOff(),
      };
    }),
  );
  protected readonly kinds = computed(() =>
    (Object.keys(sectionKinds) as CollectionSection['kind'][]).map((kind) => ({
      kind,
      ...sectionKinds[kind],
      used: kind === 'signup' && this.sections().some((section) => section.kind === kind),
    })),
  );

  protected change(at: number, next: EditedSection) {
    this.sections.update((sections) => sections.map((section, i) => (i === at ? next : section)));
  }
  /** Opens the section that holds a problem, and goes to its field. */
  show(at: number, field: string) {
    this.open.set(at);
    this.focus(`#section-body [data-field="${field}"] :is(input, textarea, select)`);
  }
  protected start() {
    this.adding.set(true);
    this.focus('.kinds button');
  }
  protected add(kind: CollectionSection['kind']) {
    const at = this.sections().length;
    this.sections.update((sections) => [...sections, newSection(kind)]);
    this.adding.set(false);
    this.open.set(at);
    this.said.set(`${sectionKinds[kind].label} added, ${at + 1} of ${at + 1}`);
    this.focus('#section-body input');
  }
  protected move(from: number, by: -1 | 1) {
    const { title } = this.rows()[from];
    const to = from + by;
    const next = [...this.sections()];
    [next[from], next[to]] = [next[to], next[from]];
    const open = this.open();
    this.sections.set(next);
    this.open.set(open === from ? to : open === to ? from : open);
    this.said.set(`${title} is now ${to + 1} of ${next.length}`);
    // The button is off at either end, so the one beside it takes focus there.
    const up = to === next.length - 1 || (by < 0 && to > 0);
    this.focus(`[data-key="${to} ${up ? 'up' : 'down'}"]`);
  }
  protected remove(at: number) {
    const { title } = this.rows()[at];
    const open = this.open();
    this.sections.update((sections) => sections.filter((_, i) => i !== at));
    this.open.set(open === at ? -1 : open > at ? open - 1 : open);
    this.said.set(`${title} removed`);
    const left = this.sections().length;
    this.focus(`[data-key="${Math.min(at, left - 1)} ${left === 1 ? 'open' : 'remove'}"]`);
  }
  private focus(selector: string) {
    afterNextRender(() => this.host.querySelector<HTMLElement>(selector)?.focus(), {
      injector: this.injector,
    });
  }
}
