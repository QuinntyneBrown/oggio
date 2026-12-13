import { PageHeading, RowLink } from '@oggio/components';
import { Component, inject } from '@angular/core';

import { FAMILY } from '@oggio/api';
import { Privacy } from '../privacy/privacy';

@Component({
  selector: 'og-household',
  imports: [PageHeading, RowLink, Privacy],
  templateUrl: './household.html',
  styleUrl: './household.scss',
})
export class Household {
  protected readonly state = inject(FAMILY).state;
}
