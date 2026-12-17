import { Component, computed, inject } from '@angular/core';
import { homePick, PersonalisationClient } from '@oggio/api';
import { Button, Skeleton } from '@oggio/components';

@Component({
  imports: [Button, Skeleton],
  selector: 'og-personalisation-preview',
  styleUrl: './preview.scss',
  templateUrl: './preview.html',
})
export class Preview {
  protected readonly featured = homePick();
  protected readonly data = inject(PersonalisationClient).preview();
  protected readonly leftOut = computed(() =>
    this.data.hasValue()
      ? this.data.value().excluded.reduce((sum, group) => sum + group.count, 0)
      : 0,
  );
}
