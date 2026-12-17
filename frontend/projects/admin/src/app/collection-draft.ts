import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, resource, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { Router } from '@angular/router';
import { collectionContent } from '@oggio/api';
import { CollectionPage, Icon, Link, Toast } from '@oggio/components';
import { CollectionsApi } from './collections-api';

const site = 'https://oggio.ca';

/** A saved draft as families would see it, for admins alone (L2-333 criteria 6 and 7). */
@Component({
  selector: 'og-collection-draft',
  imports: [CollectionPage, Icon, Link, Toast],
  styleUrl: './collection-draft.scss',
  template: `
    <og-collection-page
      [content]="content()"
      [state]="source.error() && !gone() ? 'failed' : 'loading'"
      [site]="site"
      (share)="told.set(true)"
      (signUp)="early.set(true)"
      (retry)="source.reload()"
    >
      <aside banner aria-label="Preview">
        <og-icon name="eye" />
        <p>Preview · not published · only Oggio admins can see this</p>
        <og-link [href]="'/collections/' + id()" variant="secondary" size="sm"
          >Back to the editor</og-link
        >
      </aside>
    </og-collection-page>
    <og-toast [(open)]="told">The link works once it’s published</og-toast>
    <og-toast [(open)]="early">Signing up works once it’s published</og-toast>
  `,
})
export class CollectionDraft {
  private readonly api = inject(CollectionsApi);
  readonly id = input.required<string>();
  protected readonly site = site;
  protected readonly told = signal(false);
  protected readonly early = signal(false);
  protected readonly source = resource({
    params: () => this.id(),
    loader: ({ params }) => this.api.preview(params),
  });
  protected readonly gone = computed(() => {
    const error = this.source.error();
    return ((error?.cause ?? error) as HttpErrorResponse | undefined)?.status === 404;
  });
  protected readonly content = computed(() => {
    if (!this.source.hasValue()) return undefined;
    const page = collectionContent(this.source.value(), site);
    // A draft may wait for its words. These are the editor's names for a section without them.
    return {
      ...page,
      sections: page.sections.map((section) =>
        section.kind === 'carousel'
          ? { ...section, title: section.title || 'Untitled carousel' }
          : section.kind === 'text'
            ? { ...section, heading: section.heading || 'Untitled text' }
            : section,
      ),
    };
  });

  constructor() {
    const title = inject(Title);
    effect(() => {
      const name = this.content()?.name;
      if (name) title.setTitle(`Preview: ${name} · Oggio Admin`);
    });
    // The editor says that a collection is gone.
    const router = inject(Router);
    effect(() => {
      if (this.gone()) void router.navigate(['/collections', this.id()], { replaceUrl: true });
    });
  }
}
