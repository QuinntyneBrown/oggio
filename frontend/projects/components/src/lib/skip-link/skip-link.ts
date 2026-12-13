import { Component, input } from '@angular/core';

@Component({
  styleUrl: './skip-link.scss',
  selector: 'og-skip-link',
  host: { class: 'og-ui' },
  imports: [],
  templateUrl: './skip-link.html',
})
export class SkipLink {
  readonly label = input('Skip to content');
  protected skip(event: MouseEvent) {
    const element = document.getElementById(this.target());
    if (element) {
      event.preventDefault();
      element.focus();
    }
  }
  readonly target = input('main');
}
