import { Component } from '@angular/core';
import { Header, Link, PageHeading } from '@oggio/components';
import { Discover } from '@oggio/forecast';

@Component({
  imports: [Discover, Header, Link, PageHeading],
  selector: 'og-explore',
  styleUrl: './explore.scss',
  templateUrl: './explore.html',
})
export class Explore {}
