import { Privacy } from './privacy/privacy';
import { Header } from '@oggio/components';
import { Component, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterOutlet, RouterLink, RouterLinkActive } from '@angular/router';
import { product, FAMILY } from '@oggio/api';

@Component({
  imports: [RouterOutlet, Header, Privacy, RouterLink, RouterLinkActive],
  selector: 'og-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  protected readonly api = inject(FAMILY);
  constructor() {
    inject(Title).setTitle(product);
  }
}
