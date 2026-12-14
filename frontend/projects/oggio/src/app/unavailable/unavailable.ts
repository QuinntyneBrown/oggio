import { Icon, Link, WelcomeScreen } from '@oggio/components';
import { Component } from '@angular/core';

@Component({
  imports: [Icon, Link, WelcomeScreen],
  selector: 'og-unavailable',
  styleUrl: './unavailable.scss',
  templateUrl: './unavailable.html',
})
export class Unavailable {}
