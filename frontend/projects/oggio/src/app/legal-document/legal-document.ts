import { NgTemplateOutlet } from '@angular/common';
import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { BrandMark, PageHeading, SkipLink } from '@oggio/components';
import { marked, type MarkedToken } from 'marked';
import privacy from '../../../../../../PRIVACY.md';
import terms from '../../../../../../TERMS.md';

// L2-165: these pages use the repository documents, without a household or network fetch.
@Component({
  imports: [BrandMark, NgTemplateOutlet, PageHeading, SkipLink],
  selector: 'og-legal-document',
  host: { class: 'og-ui' },
  styleUrl: './legal-document.scss',
  templateUrl: './legal-document.html',
})
export class LegalDocument {
  private readonly source =
    inject(ActivatedRoute).snapshot.routeConfig?.path === 'privacy' ? privacy : terms;
  // Use only built-in tokens. Angular renders all text, including any raw HTML, as text.
  protected readonly blocks = marked.lexer(this.source) as MarkedToken[];

  protected destination(href: string) {
    if (href === 'PRIVACY.md') return '/privacy';
    if (href.startsWith('#')) return href;
    return new URL(href, 'https://github.com/QuinntyneBrown/oggio/blob/main/').href;
  }
}
