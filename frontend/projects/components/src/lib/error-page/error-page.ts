import { PageHeading } from '../page-heading/page-heading';
import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  styleUrl: './error-page.scss',
  selector: 'og-error-page',
  host: { class: 'og-ui' },
  imports: [PageHeading, Icon],
  templateUrl: './error-page.html',
})
export class ErrorPage {
  readonly heading = input.required<string>();
  readonly message = input.required<string>();
  readonly offline = input(false);
}
