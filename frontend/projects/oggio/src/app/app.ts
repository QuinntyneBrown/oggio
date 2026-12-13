import { Header } from '@oggio/components';
import { Component, inject, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterOutlet, RouterLink, RouterLinkActive } from '@angular/router';
import { product, FAMILY } from '@oggio/api';

@Component({
  imports: [RouterOutlet, Header, RouterLink, RouterLinkActive],
  selector: 'og-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  protected readonly error = signal(false);
  protected readonly api = inject(FAMILY);
  protected async erase() {
    try {
      await this.api.erase();
      location.replace('/');
    } catch {
      this.error.set(true);
    }
  }
  protected readonly name = product;
  constructor() {
    inject(Title).setTitle(product);
  }
}
