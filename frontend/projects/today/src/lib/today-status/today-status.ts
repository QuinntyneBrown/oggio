import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'og-today-status',
  imports: [RouterLink],
  templateUrl: './today-status.html',
  styleUrl: './today-status.scss',
})
export class TodayStatus {
  readonly failed = input(false);
  readonly retry = output<void>();
}
