import { Component, computed, input, linkedSignal } from '@angular/core';

/**
 * A round picture of the signed-in family member: Google's photo over the first letter of the
 * name. It is decorative, so the name beside it or the link around it carries the meaning.
 */
@Component({
  styleUrl: './account-avatar.scss',
  selector: 'og-account-avatar',
  host: { class: 'og-ui' },
  templateUrl: './account-avatar.html',
})
export class AccountAvatar {
  readonly name = input('');
  readonly photo = input<string | null>(null);
  /** 34 px in the top bar, 36 px in the sidebar and 72 px on My Account. */
  readonly size = input<'top' | 'rail' | 'profile'>('top');
  /** A plain circle of the same size while the account is read, so nothing shifts. */
  readonly loading = input(false);
  protected readonly failed = linkedSignal(() => {
    this.photo();
    return false;
  });
  protected readonly initial = computed(() => Array.from(this.name().trim())[0] ?? '');
  protected readonly side = computed(() => ({ top: 34, rail: 36, profile: 72 })[this.size()]);
}
