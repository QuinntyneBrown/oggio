import {
  Component,
  computed,
  DOCUMENT,
  effect,
  inject,
  input,
  model,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Button } from '../button/button';
import { Dialog } from '../dialog/dialog';
import { FormField } from '../form-field/form-field';
import { Icon } from '../icon/icon';
import { TextField } from '../text-field/text-field';
import { uniqueId } from '../unique-id';

/**
 * Shares one page: copies its link, or hands it to WhatsApp, email or the device's own share menu
 * (L2-297). A bottom sheet below MD and a centred dialog from MD.
 */
@Component({
  selector: 'og-share-sheet',
  host: { class: 'og-ui' },
  imports: [Button, Dialog, FormField, Icon, TextField],
  styleUrl: './share-sheet.scss',
  templateUrl: './share-sheet.html',
})
export class ShareSheet {
  readonly open = model(false);
  readonly heading = input('Share this event');
  /** The page's full address, starting `https://`. */
  readonly url = input.required<string>();
  readonly title = input.required<string>();
  /** The line under the title in the preview, as the link will look when it arrives. */
  readonly line = input('');
  /** The words sent with the address. */
  readonly text = input('');
  /** The preview's picture, when the page has one. */
  readonly photo = input<string | null>(null);
  readonly site = input('oggio.ca');
  /** Where "Email" leads instead of the visitor's own mail app, such as a page that sends it. */
  readonly emailHref = input('');
  /** The link is on the clipboard. The sheet has closed. */
  readonly copied = output<void>();

  private readonly browser = inject(DOCUMENT).defaultView?.navigator;
  private readonly field = viewChild(TextField);
  protected readonly blockedId = uniqueId();
  protected readonly state = signal<'ready' | 'copied' | 'blocked'>('ready');
  /** The address as people read it, without its scheme. */
  protected readonly shown = computed(() => this.url().replace(/^https?:\/\//, ''));
  private readonly message = computed(() => [this.text(), this.url()].filter(Boolean).join('\n'));
  protected readonly whatsApp = computed(
    () => 'https://wa.me/?text=' + encodeURIComponent(this.message()),
  );
  protected readonly email = computed(
    () =>
      this.emailHref() ||
      'mailto:?subject=' +
        encodeURIComponent(this.title()) +
        '&body=' +
        encodeURIComponent(this.message()),
  );
  /** Only a device with its own share menu is offered "More". */
  protected readonly native = typeof this.browser?.share === 'function';

  constructor() {
    // Each opening starts afresh.
    effect(() => {
      if (this.open()) this.state.set('ready');
    });
  }

  protected async copy() {
    try {
      if (!this.browser?.clipboard) throw new Error('No clipboard');
      await this.browser.clipboard.writeText(this.url());
      this.state.set('copied');
      this.open.set(false);
      this.copied.emit();
    } catch {
      // The sheet stays, with the link selected for the keyboard's own copy.
      this.state.set('blocked');
      this.field()?.focus();
    }
  }

  protected select(event: FocusEvent) {
    if (event.target instanceof HTMLInputElement) event.target.select();
  }

  protected more() {
    // Closing the device's menu without choosing is not a failure.
    void this.browser
      ?.share({ title: this.title(), text: this.text(), url: this.url() })
      .catch(() => undefined);
  }
}
