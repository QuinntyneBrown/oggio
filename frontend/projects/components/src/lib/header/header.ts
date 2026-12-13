import { Component } from '@angular/core';

import { Wordmark } from '../wordmark/wordmark';

@Component({
  selector: 'og-header',
  imports: [Wordmark],
  styleUrl: './header.scss',
  templateUrl: './header.html',
})
export class Header {}
