import { PageHeading } from '@oggio/components';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FAMILY } from '@oggio/api';
import { Privacy } from '../privacy/privacy';

@Component({
  selector: 'og-household',
  imports: [PageHeading, RouterLink, Privacy],
  templateUrl: './household.html',
  styleUrl: './household.scss',
})
export class Household {
  protected readonly state = inject(FAMILY).state;
}
