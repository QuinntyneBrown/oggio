import { Component } from '@angular/core';
import { Icon } from '../icon/icon';

@Component({
  selector: 'og-status-pill',
  host: { class: 'og-ui' },
  imports: [Icon],
  templateUrl: './status-pill.html',
})
export class StatusPill {}
