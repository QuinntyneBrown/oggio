import { Component, input, output } from '@angular/core';
import { Button, Icon, Link, InlineMessage, Skeleton, EmptyState } from '@oggio/components';

@Component({
  selector: 'og-today-status',
  imports: [Button, Icon, Link, InlineMessage, Skeleton, EmptyState],
  templateUrl: './today-status.html',
  styleUrl: './today-status.scss',
})
export class TodayStatus {
  readonly failed = input(false);
  readonly retry = output<void>();
}
