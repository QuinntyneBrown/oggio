import { Header } from '@oggio/components';
import { Component, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterOutlet } from '@angular/router';
import { product } from '@oggio/api';

@Component({
  imports: [RouterOutlet, Header],
  selector: 'og-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  protected readonly name = product;
  constructor() {
    inject(Title).setTitle(product);
  }
}
