import { ErrorPage, Link } from '@oggio/components';
import { Component } from '@angular/core';

@Component({
  imports: [ErrorPage, Link],
  selector: 'og-unavailable',
  styleUrl: './unavailable.scss',
  templateUrl: './unavailable.html',
})
export class Unavailable {}
