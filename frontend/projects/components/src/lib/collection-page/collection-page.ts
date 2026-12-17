import { Component, computed, input, output, viewChild } from '@angular/core';
import { BrandMark } from '../brand-mark/brand-mark';
import { Button } from '../button/button';
import { CollectionCarousel } from '../collection-carousel/collection-carousel';
import { CollectionHero } from '../collection-hero/collection-hero';
import { Destination } from '../destination';
import { ErrorPage } from '../error-page/error-page';
import { FeaturedPick } from '../featured-pick/featured-pick';
import { Icon } from '../icon/icon';
import { Link } from '../link/link';
import { PageHeading } from '../page-heading/page-heading';
import { SignupBox, type SignupState } from '../signup-box/signup-box';
import { SkipLink } from '../skip-link/skip-link';
import type { CollectionContent } from './collection';

/**
 * A collection's public page: a slim header, the hero, the team's introduction and sections, and the address
 * (L2-332). It also shows that the collection is loading, could not load or is not available (L2-333).
 */
@Component({
  selector: 'og-collection-page',
  imports: [
    BrandMark,
    Button,
    CollectionCarousel,
    CollectionHero,
    Destination,
    ErrorPage,
    FeaturedPick,
    Icon,
    Link,
    PageHeading,
    SignupBox,
    SkipLink,
  ],
  host: { class: 'og-ui' },
  styleUrl: './collection-page.scss',
  templateUrl: './collection-page.html',
})
export class CollectionPage {
  readonly content = input<CollectionContent>();
  /** Why there is no content. */
  readonly state = input<'loading' | 'failed' | 'missing'>('loading');
  /** A household that finished setup goes back to Today. Anyone else is invited in. */
  readonly member = input(false);
  /** Where the family app is, for a page on another host: `https://oggio.ca`. */
  readonly site = input('');
  readonly signup = input<SignupState>('form');
  readonly share = output<void>();
  /** An address as typed. It may be none. */
  readonly signUp = output<string>();
  readonly retry = output<void>();
  protected readonly box = viewChild(SignupBox);
  protected readonly updates = computed(() =>
    this.content()?.sections.some(({ kind }) => kind === 'signup'),
  );
  /** Signing up for what comes next is still worth offering when nothing is on. */
  protected readonly bare = computed(() =>
    this.content()?.sections.every(({ kind }) => kind === 'signup'),
  );
}
