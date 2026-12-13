import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import { NgTemplateOutlet } from '@angular/common';

@Component({
  styleUrl: './list.scss',
  selector: 'og-list',
  host: { class: 'og-ui' },
  imports: [Icon, NgTemplateOutlet],
  templateUrl: './list.html',
})
export class List {
  readonly items = input<readonly { title: string; meta?: string; href?: string }[]>([]);
}
