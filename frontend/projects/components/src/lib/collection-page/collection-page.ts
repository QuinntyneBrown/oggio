import { Component, input, output } from '@angular/core';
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
  readonly share = output<void>();
  readonly retry = output<void>();
}
