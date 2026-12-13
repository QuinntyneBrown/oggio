import { Component, input } from '@angular/core';

@Component({
  selector: 'og-header',
  imports: [],
  styleUrl: './header.scss',
  templateUrl: './header.html',
})
export class Header {
  readonly name = input.required<string>();
}
