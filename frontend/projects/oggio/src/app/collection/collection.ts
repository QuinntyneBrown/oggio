import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, linkedSignal, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import {
  collectionAddress,
  CollectionClient,
  collectionContent,
  FAMILY,
  type CollectionView,
} from '@oggio/api';
import { CollectionPage, eventCount, ShareSheet, Toast, type SignupState } from '@oggio/components';

/** A collection's public page (L2-332 to L2-334). Anyone may open it. */
@Component({
  selector: 'og-collection',
  imports: [CollectionPage, ShareSheet, Toast],
  template: `
    <og-collection-page
      [content]="content()"
      [state]="missing() ? 'missing' : source.error() ? 'failed' : 'loading'"
      [member]="member()"
      [signup]="signup()"
      (share)="sharing.set(true)"
      (signUp)="signUp($event)"
      (retry)="source.reload()"
    />
    @if (view(); as page) {
      <og-share-sheet
        [(open)]="sharing"
        heading="Share this collection"
        [url]="address()"
        [title]="page.name"
        [line]="page.tagline + ' · ' + count()"
        [text]="page.name + ' — ' + page.tagline"
        [photo]="sharing() ? page.share.photo : null"
        (copied)="copied.set(true)"
      />
    }
    <og-toast [(open)]="copied" tone="success">Link copied</og-toast>
  `,
})
export class CollectionRoute {
  private readonly route = inject(ActivatedRoute);
  private readonly slug = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('slug') ?? '')),
    { requireSync: true },
  );
  /** The answer is public, so the request carries no cookie (L2-332 criterion 10). */
  protected readonly source = httpResource<CollectionView>(() => ({
    url: '/api/collections/' + encodeURIComponent(this.slug()),
    credentials: 'omit',
  }));
  protected readonly view = computed(() =>
    this.source.hasValue() ? this.source.value() : undefined,
  );
  protected readonly missing = computed(() => {
    const error = this.source.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });
  private readonly family = inject(FAMILY);
  protected readonly member = computed(() => this.family.state()?.next === null);
  protected readonly sharing = signal(false);
  protected readonly copied = signal(false);
  protected readonly address = computed(() => collectionAddress(this.view()?.slug ?? ''));
  protected readonly count = computed(() => eventCount(this.view()?.count ?? 0));
  protected readonly content = computed(() => {
    const view = this.view();
    return view && collectionContent(view);
  });

  private readonly client = inject(CollectionClient);
  /** Another collection starts afresh. */
  protected readonly signup = linkedSignal<string | undefined, SignupState>({
    source: () => this.view()?.slug,
    computation: () => 'form',
  });

  protected async signUp(email: string) {
    const slug = this.view()!.slug;
    this.signup.set('sending');
    const answer = await this.client.signUp(slug, email);
    if (this.view()?.slug === slug) this.signup.set(answer);
  }

  constructor() {
    const title = inject(Title);
    effect(() => {
      const name = this.missing()
        ? 'This collection isn’t available'
        : (this.view()?.name ?? 'Collection');
      title.setTitle(name + ' · Oggio');
    });
    // An old address still opens. The bar then shows the current one (L2-333 criterion 3).
    const router = inject(Router);
    effect(() => {
      const view = this.view();
      if (view && view.slug !== this.slug())
        void router.navigate(['/c', view.slug], {
          replaceUrl: true,
          queryParamsHandling: 'preserve',
        });
    });
  }
}
