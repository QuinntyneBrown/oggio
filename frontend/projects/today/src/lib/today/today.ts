import { Component } from '@angular/core';
import { inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { OutingsClient } from '@oggio/api';
import { EventCard, Landscape } from '@oggio/components';
@Component({
  selector: 'og-today',
  imports: [EventCard, Landscape, DatePipe],
  styleUrl: './today.scss',
  templateUrl: './today.html',
})
export class Today {
  protected readonly day = inject(OutingsClient).today();
}
