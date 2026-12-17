import { Component, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';
import { DatePipe, CurrencyPipe } from '@angular/common';
import { Header, EventGallery, EventScore, Icon } from '@oggio/components';

interface Related {
  slug: string;
  title: string;
  when: string;
  venue: string;
}
interface Page extends Related {
  id: string;
  kind: string;
  area?: string;
  category?: string;
  url?: string;
  price?: number | null;
  ages?: string;
  start?: string;
  end?: string;
  checkedAt?: string;
  status?: string;
  score?: number | null;
  details: Record<string, string>;
  photos: { src: string; alt: string }[];
  dates: Related[];
  nearby: Related[];
}
interface Member {
  available: boolean;
  mode: string;
  minutes?: number;
  interests?: string[];
}

@Component({
  imports: [Header, Icon, EventGallery, EventScore, DatePipe, CurrencyPipe],
  templateUrl: './event.html',
  styleUrl: './event.scss',
})
export class EventPage {
  private readonly http = inject(HttpClient);
  private readonly route = inject(ActivatedRoute);
  private readonly api =
    '/api/event-pages/' + encodeURIComponent(this.route.snapshot.params['slug']);
  protected readonly page = signal<Page | null>(null);
  protected readonly member = signal<Member | null>(null);
  protected readonly state = signal('Loading event…');
  protected readonly notice = signal('');
  protected readonly sharer = signal('');
  protected readonly encode = encodeURIComponent;
  protected readonly banners: Record<string, string> = {
    'sold-out': 'Sold out',
    cancelled: 'Cancelled',
    finished: 'This event has finished',
  };
  protected readonly transport = [
    ['car', 'By car'],
    ['bus', 'By bus'],
    ['bike', 'By bike'],
  ];
  constructor() {
    this.http.get<Page>(this.api).subscribe({
      next: (p) => {
        this.page.set(p);
        document.title = p.title + ' | Oggio';
      },
      error: (e: HttpErrorResponse) =>
        this.state.set(
          e.status === 404
            ? "We can't find that event"
            : "We couldn't load this event. Please try again.",
        ),
    });
    this.http
      .get<Member | null>(this.api + '/member')
      .subscribe({ next: (m) => this.member.set(m), error: () => {} });
    const token = this.route.snapshot.queryParamMap.get('from');
    if (token)
      this.http
        .get<{ name: string } | null>(this.api + '/sender', { params: { token } })
        .subscribe({ next: (v) => this.sharer.set(v?.name ?? ''), error: () => {} });
  }
  protected address(p: Page) {
    return 'https://oggio.ca/e/' + p.slug;
  }
  protected async copy(p: Page, input: HTMLInputElement) {
    try {
      await navigator.clipboard.writeText(this.address(p));
      this.notice.set('Link copied');
    } catch {
      input.focus();
      input.select();
      this.notice.set('Copy the selected link using your device’s copy command.');
    }
  }
  protected async more(p: Page, input: HTMLInputElement) {
    if (!navigator.share) return this.copy(p, input);
    try {
      await navigator.share({ title: p.title, url: this.address(p) });
    } catch (e) {
      if ((e as Error).name !== 'AbortError') await this.copy(p, input);
    }
  }
  protected calendar(p: Page) {
    const date = (s: string) =>
      new Date(s)
        .toISOString()
        .replace(/[-:]/g, '')
        .replace(/\.\d+Z/, 'Z');
    const escape = (s: string) => s.replace(/[\\;,]/g, '\\$&').replace(/\r\n?|\n/g, '\\n');
    // Fold on character boundaries so a UTF-8 code point never spans two calendar lines.
    const encoder = new TextEncoder();
    const fold = (line: string) => {
      let length = 0;
      let result = '';
      for (const character of line) {
        const size = encoder.encode(character).length;
        if (length + size > 75) {
          result += '\r\n ';
          length = 1;
        }
        result += character;
        length += size;
      }
      return result;
    };
    const data = [
      'BEGIN:VCALENDAR',
      'VERSION:2.0',
      'PRODID:-//Oggio//Events//EN',
      'BEGIN:VEVENT',
      'UID:' + p.id + '@oggio.ca',
      'DTSTAMP:' + date(new Date().toISOString()),
      'DTSTART:' + date(p.start!),
      ...(p.end ? ['DTEND:' + date(p.end)] : []),
      'SUMMARY:' + escape(p.title),
      'LOCATION:' + escape(p.venue),
      'URL:' + this.address(p),
      'END:VEVENT',
      'END:VCALENDAR',
      '',
    ]
      .map(fold)
      .join('\r\n');
    const a = document.createElement('a');
    a.download = p.slug + '.ics';
    a.href = URL.createObjectURL(new Blob([data], { type: 'text/calendar;charset=utf-8' }));
    a.click();
    setTimeout(() => URL.revokeObjectURL(a.href), 1000);
  }
}
