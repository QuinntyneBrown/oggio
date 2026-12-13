import { Component, input, computed, linkedSignal } from '@angular/core';
import { NgOptimizedImage } from '@angular/common';

@Component({
  styleUrl: './avatar.scss',
  selector: 'og-avatar',
  host: { class: 'og-ui' },
  imports: [NgOptimizedImage],
  templateUrl: './avatar.html',
})
export class Avatar {
  readonly name = input.required<string>();
  readonly src = input('');
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  protected failed = linkedSignal(() => {
    this.src();
    return false;
  });
  protected initials = computed(() =>
    this.name()
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map((s) => s[0])
      .join('')
      .toUpperCase(),
  );
}
