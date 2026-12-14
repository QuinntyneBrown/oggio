import { Component, inject } from '@angular/core';
import { FAMILY } from '@oggio/api';
import { Header, Link, PageHeading } from '@oggio/components';
import { Discover } from '@oggio/forecast';

@Component({
  imports: [Discover, Header, Link, PageHeading],
  selector: 'og-explore',
  styleUrl: './explore.scss',
  templateUrl: './explore.html',
})
export class Explore {
  protected readonly hasApp = !!inject(FAMILY, { optional: true });
}
