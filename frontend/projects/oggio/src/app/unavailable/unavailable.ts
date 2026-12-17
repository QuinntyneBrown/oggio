import { BrandMark, Icon, Link, PageHeading } from '@oggio/components';
import { Component } from '@angular/core';

@Component({
  imports: [BrandMark, Icon, Link, PageHeading],
  selector: 'og-unavailable',
  styleUrl: './unavailable.scss',
  templateUrl: './unavailable.html',
})
export class Unavailable {}
