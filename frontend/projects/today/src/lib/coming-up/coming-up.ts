import { Component, input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import type { Day } from '@oggio/api';

@Component({
  selector: 'og-coming-up',
  imports: [DatePipe, RouterLink],
  templateUrl: './coming-up.html',
  styleUrl: './coming-up.scss',
})
export class ComingUp {
  readonly days = input.required<Day[]>();
}
