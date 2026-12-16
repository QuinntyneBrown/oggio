import { Component, input } from '@angular/core';
import { AccountAvatar } from '../account-avatar/account-avatar';
import { Destination } from '../destination';

/**
 * The shell's way to the account page: the avatar inside a 44 px link named "My account".
 * It is never a tab, so the tabs keep their number and their name.
 */
@Component({
  styleUrl: './account-entry.scss',
  selector: 'og-account-entry',
  host: { class: 'og-ui', '[class.account-entry--missing]': 'missing()' },
  imports: [AccountAvatar, Destination],
  templateUrl: './account-entry.html',
})
export class AccountEntry {
  readonly name = input('');
  readonly photo = input<string | null>(null);
  /** The account is being read: a circle keeps the entry's place so nothing shifts. */
  readonly loading = input(false);
  /** The account could not be read: the entry's place is kept, empty, so nothing shifts. */
  readonly missing = input(false);
  readonly href = input('/account');
  /** The account page is open. */
  readonly current = input(false);
  readonly size = input<'top' | 'rail'>('top');
}
