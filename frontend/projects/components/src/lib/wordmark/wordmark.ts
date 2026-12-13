import { Component } from '@angular/core';
import { BrandMark } from '../brand-mark/brand-mark';
@Component({
  selector: 'og-wordmark',
  imports: [BrandMark],
  styleUrl: './wordmark.scss',
  template: '<og-brand-mark [wordmark]="true"/>',
})
export class Wordmark {}
