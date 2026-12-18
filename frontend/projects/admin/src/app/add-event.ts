import { Component, inject, signal } from '@angular/core';
import { Location } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Button, Dialog, Icon, PageHeading } from '@oggio/components';
import { Action, AdminApi, failure } from './admin-api';
import { GenerateImage } from './generate-image';
import type { AdminEvent, EventImage, GeneratedOption } from './models';

const root = '/api/admin/manual-events';
const headers = { 'X-Oggio-Admin': '1' };
function blank() {
  return {
    title: '',
    organiser: '',
    activity: '',
    summary: '',
    description: '',
    date: '',
    start: '',
    end: '',
    weekly: false,
    until: '',
    venue: '',
    address: '',
    area: '',
    setting: 'Indoors',
    booking: '',
    minAge: null as number | null,
    maxAge: null as number | null,
    price: null as number | null,
  };
}
type Fields = ReturnType<typeof blank>;
interface Draft {
  fields: Fields;
  photos: EventImage[];
  coverId: string | null;
  address: string | null;
}
interface Choices {
  activities: string[];
  areas: string[];
  drafts: { id: string; title: string }[];
}

@Component({
  imports: [Button, Dialog, FormsModule, GenerateImage, Icon, PageHeading, RouterLink],
  selector: 'og-add-event',
  styleUrl: './add-event.scss',
  templateUrl: './add-event.html',
  host: { '(window:beforeunload)': 'beforeUnload($event)' },
})
export class AddEvent {
  protected readonly api = inject(AdminApi);
  private readonly http = inject(HttpClient);
  private readonly location = inject(Location);
  private readonly route = inject(ActivatedRoute);
  private id: string = crypto.randomUUID();
  private get path() {
    return root + '/' + encodeURIComponent(this.id);
  }
  protected readonly action = new Action();
  protected readonly generating = signal(false);
  protected readonly choices = signal<Choices | null>(null);
  protected readonly notice = signal('');
  protected readonly events = signal<AdminEvent[]>([]);
  protected readonly published = signal('');
  protected fields = blank();
  protected photos: EventImage[] = [];
  protected coverId: string | null = null;
  protected free = false;
  protected url = '';
  protected dirty = false;
  protected attempted = false;
  protected resume = false;

  constructor() {
    this.load();
    this.api
      .events()
      .then((list) => this.events.set(list.events))
      .catch(() => this.events.set([]));
  }

  protected load(id: string | null = this.route.snapshot.queryParamMap.get('draft')) {
    return this.action.run(async () => {
      const options = await firstValueFrom(this.http.get<Choices>(root));
      if (id) {
        this.id = id;
        const draft = await firstValueFrom(this.http.get<Draft>(this.path));
        this.fields = draft.fields;
        this.photos = draft.photos;
        this.coverId = draft.coverId;
        this.free = this.fields.price === 0;
        this.published.set(draft.address ?? '');
        this.resume = true;
      }
      this.choices.set(options);
    });
  }

  protected get duplicate() {
    const title = this.fields.title.trim().toLowerCase();
    return title && this.events().find((e) => e.title.toLowerCase() === title);
  }
  protected get cover() {
    return this.photos.find((p) => p.id === this.coverId);
  }
  protected get problems() {
    const f = this.fields;
    const errors: string[] = [];
    if (!f.title.trim()) errors.push('Title');
    if (!f.activity) errors.push('Activity');
    if (!f.organiser.trim()) errors.push('Organiser');
    if (!f.summary.trim()) errors.push('One-line summary');
    if (!this.photos.length) errors.push('Add a photo');
    else if (this.photos.some((p) => !p.alt.trim())) errors.push('Describe every photo');
    if (!f.date || !f.start || !f.end || f.start >= f.end)
      errors.push('Choose a date and an end after the start');
    if (f.weekly && f.until < f.date) errors.push('Choose a repeat end date');
    if (!f.venue.trim()) errors.push('Venue');
    if (!f.area) errors.push('Area');
    if (
      f.minAge === null ||
      f.maxAge === null ||
      f.minAge < 0 ||
      f.maxAge > 120 ||
      f.maxAge < f.minAge
    )
      errors.push('Check the age range');
    if (!this.free && (f.price === null || f.price < 0)) errors.push('Price');
    if (!/^https:\/\/[^/\s]+\.[^\s]+/.test(f.booking))
      errors.push('Add an https:// booking or info link');
    return errors;
  }

  protected change() {
    this.dirty = true;
    this.notice.set('');
  }
  protected lookup() {
    return this.action.run(async () => {
      try {
        const fields = await firstValueFrom(
          this.http.get<Fields>(root + '/lookup', { params: { url: this.url.trim() } }),
        );
        this.fields = fields;
        this.free = fields.price === 0;
        this.change();
        this.notice.set('Filled from the catalogue. Check the details before publishing.');
      } catch {
        this.action.error.set('No match in the catalogue. Enter the details below.');
      }
    });
  }

  private add(photo: EventImage) {
    this.change();
    this.photos = [...this.photos, photo];
    this.coverId ??= photo.id;
  }
  protected remove(photo: EventImage) {
    this.change();
    this.photos = this.photos.filter((p) => p !== photo);
    if (this.coverId === photo.id) this.coverId = this.photos[0]?.id ?? null;
  }
  protected upload(input: HTMLInputElement) {
    const files = Array.from(input.files ?? []);
    input.value = '';
    return this.action.run(async () => {
      for (const file of files) {
        const data = new FormData();
        data.append('file', file);
        this.notice.set('Uploading ' + file.name + '…');
        try {
          this.add(
            await firstValueFrom(
              this.http.post<EventImage>(this.path + '/images', data, { headers }),
            ),
          );
        } catch (error) {
          this.action.error.set(file.name + ' — ' + failure(error));
        }
      }
      this.notice.set('');
    });
  }
  protected readonly useGenerated = async (option: GeneratedOption) => {
    this.add(
      await firstValueFrom(
        this.http.post<EventImage>(this.path + '/generated/' + option.id, {}, { headers }),
      ),
    );
    this.generating.set(false);
  };

  protected save(publish: boolean) {
    window.scrollTo(0, 0);
    this.attempted = publish;
    this.notice.set('');
    if (publish && this.problems.length) {
      this.action.error.set('');
      return;
    }
    return this.action.run(async () => {
      const body = {
        fields: { ...this.fields, price: this.free ? 0 : this.fields.price },
        photos: this.photos.map(({ id, alt }) => ({ id, alt })),
        coverId: this.coverId,
      };
      const result = await firstValueFrom(
        this.http.put<Draft>(this.path, body, { headers, params: { publish } }),
      );
      this.dirty = false;
      this.resume = true;
      this.location.replaceState('/events/new', 'draft=' + this.id);
      if (result.address) {
        this.photos = result.photos ?? this.photos;
        this.published.set(result.address);
      } else this.notice.set('Draft saved. Only admins can see it.');
    });
  }
  protected another() {
    window.scrollTo(0, 0);
    this.id = crypto.randomUUID();
    this.fields = blank();
    this.free = this.attempted = this.resume = false;
    this.url = '';
    this.photos = [];
    this.coverId = null;
    this.location.replaceState('/events/new');
    this.published.set('');
    this.load(null);
    this.api
      .events()
      .then((list) => this.events.set(list.events))
      .catch(() => this.events.set([]));
  }
  protected beforeUnload(event: BeforeUnloadEvent) {
    if (this.dirty) event.preventDefault();
  }
  canLeave() {
    return (
      !this.action.busy() && (!this.dirty || window.confirm('Leave without saving your changes?'))
    );
  }
}
