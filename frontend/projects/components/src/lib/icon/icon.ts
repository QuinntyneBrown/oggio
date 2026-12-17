import { Component, input } from '@angular/core';
export type IconName =
  | 'search'
  | 'images'
  | 'grid'
  | 'image-off'
  | 'more'
  | 'eye-off'
  | 'rotate-ccw'
  | 'sign-out'
  | 'phone'
  | 'star'
  | 'upload'
  | 'user-plus'
  | 'user'
  | 'user-x'
  | 'baby'
  | 'home'
  | 'calendar'
  | 'repeat'
  | 'users'
  | 'arrow-left'
  | 'arrow-up-right'
  | 'check'
  | 'x'
  | 'clock'
  | 'download'
  | 'car'
  | 'walk'
  | 'ticket'
  | 'badge-check'
  | 'chevron-right'
  | 'chevron-down'
  | 'plus'
  | 'pencil'
  | 'share'
  | 'send'
  | 'trash'
  | 'info'
  | 'locate'
  | 'map-pin'
  | 'check-circle'
  | 'lock'
  | 'shield'
  | 'refresh'
  | 'wifi-off'
  | 'alert-triangle'
  | 'alert-circle'
  | 'sparkles'
  | 'loader'
  | 'sun'
  | 'moon'
  | 'monitor'
  | 'laptop'
  | 'smartphone';
@Component({
  styleUrl: './icon.scss',
  selector: 'og-icon',
  host: { class: 'og-ui' },
  templateUrl: './icon.html',
})
export class Icon {
  readonly name = input.required<IconName>();
}
