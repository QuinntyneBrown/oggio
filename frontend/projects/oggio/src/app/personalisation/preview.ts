import { Component, computed, inject } from '@angular/core';
import { ACCOUNTS, homePick, PersonalisationClient } from '@oggio/api';
import { Button, Destination, Icon, NotInterestedButton, Skeleton } from '@oggio/components';

@Component({
  imports: [Button, Destination, Icon, NotInterestedButton, Skeleton],
  selector: 'og-personalisation-preview',
  styleUrl: './preview.scss',
  templateUrl: './preview.html',
})
export class Preview {
  private readonly account = inject(ACCOUNTS).account;
  protected destination(id: string | null) {
    if (!id) return null;
    if (id.startsWith('film-')) return '/today/films/' + id.slice(5);
    return this.account() ? '/e/' + id.slice(0, 16) : null;
  }

  protected readonly featured = homePick();
  protected readonly data = inject(PersonalisationClient).preview();
  protected readonly leftOut = computed(() =>
    this.data.hasValue()
      ? this.data.value().excluded.reduce((sum, group) => sum + group.count, 0)
      : 0,
  );
}
