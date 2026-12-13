import { Component, input } from '@angular/core';

@Component({
  selector: 'og-description-list',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './description-list.html',
})
export class DescriptionList {
  readonly items = input.required<readonly { term: string; description: string }[]>();
}
