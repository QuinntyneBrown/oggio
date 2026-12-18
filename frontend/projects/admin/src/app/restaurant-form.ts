import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Button, Link, PageHeading, TextField } from '@oggio/components';
import { AdminApi } from './admin-api';
import { GenerateImage } from './generate-image';
import type { GeneratedOption } from './models';
import { ItemTags } from './item-tags';
import {
  RestaurantsApi,
  type RestaurantDetails,
  type RestaurantPhoto,
  type RestaurantRow,
} from './restaurants-api';

const FAMILY = [
  ['kidsMenu', 'Kids’ menu'],
  ['highChairs', 'High chairs'],
  ['patio', 'Patio'],
  ['playArea', 'Play area'],
  ['changeTable', 'Change table'],
  ['strollerSpace', 'Stroller space'],
] as const;

const DAYS = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

/** Two lines a day, so a closed day is left empty and a split day (lunch and dinner) fills both. */
interface Line {
  opens: string;
  closes: string;
}
const emptyWeek = (): Line[][] =>
  DAYS.map(() => [
    { opens: '', closes: '' },
    { opens: '', closes: '' },
  ]);

const blank = (): RestaurantDetails => ({
  name: '',
  cuisine: '',
  summary: '',
  description: '',
  address: '',
  latitude: null,
  longitude: null,
  area: '',
  timeZone: 'America/Toronto',
  priceRange: null,
  website: '',
  phone: '',
  bookingLink: '',
  familyDetails: [],
  dietaryOptions: [],
  hours: [],
});

/** Oggio Admin › Add or edit a restaurant: save a draft, or publish when nothing is missing (L2-388). */
@Component({
  selector: 'og-restaurant-form',
  imports: [Button, GenerateImage, ItemTags, Link, PageHeading, TextField],
  styles: `
    form {
      display: grid;
      gap: var(--space-4);
      max-width: 40rem;
    }
    fieldset {
      display: grid;
      gap: var(--space-2);
    }
    .card {
      display: grid;
      gap: var(--space-1);
      padding: var(--space-3) var(--space-4);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
    }
    .bar {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-3);
      align-items: center;
    }
    .day {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-2);
      align-items: center;
    }
    .day strong {
      min-width: 6rem;
    }
    .day input {
      min-height: 2.75rem;
    }
    .muted {
      color: var(--color-fg-muted);
    }
  `,
  template: `
    <og-link href="/restaurants">Restaurants</og-link>
    <h1 ogPageHeading>{{ id ? 'Edit restaurant' : 'Add restaurant' }}</h1>
    @if (notice()) {
      <p role="status">
        {{ notice() }}
        @if (liveAt()) {
          <a [href]="liveAt()" target="_blank" rel="noopener">View on oggio.ca</a>
        }
      </p>
    }
    @if (twin(); as other) {
      <p class="muted">
        {{ other.name }} at {{ address() }} is already listed.
        <og-link [href]="'/restaurants/' + other.id">Open it</og-link>. You can still carry on.
      </p>
    }
    @if (problems().length) {
      <div role="alert">
        <p>Fix these first:</p>
        <ul>
          @for (problem of problems(); track problem) {
            <li>{{ problem }}</li>
          }
        </ul>
      </div>
    }
    @if (loading()) {
      <p role="status">Loading…</p>
    } @else {
      <form (submit)="$event.preventDefault()">
        <og-text-field label="Name" [(value)]="name" />
        <og-text-field label="Cuisine" [(value)]="cuisine" />
        <og-text-field label="One-line summary" [(value)]="summary" />
        <og-text-field label="Description" [(value)]="description" />
        <og-text-field label="Address" [(value)]="address" />
        <og-text-field label="Area" [(value)]="area" />
        <label
          >Price range
          <select (change)="price.set($any($event.target).value)">
            <option value="" [selected]="!price()">Choose</option>
            @for (p of [1, 2, 3]; track p) {
              <option [value]="p" [selected]="price() === '' + p">{{ '$'.repeat(p) }}</option>
            }
          </select>
        </label>
        <fieldset>
          <legend>Family details</legend>
          @for (item of family; track item[0]) {
            <label
              ><input
                type="checkbox"
                [checked]="details().includes(item[0])"
                (change)="toggle(item[0])"
              />
              {{ item[1] }}</label
            >
          }
        </fieldset>
        <og-text-field label="Dietary options (separated by commas)" [(value)]="dietary" />
        <og-text-field label="Website" type="url" [(value)]="website" />
        <og-text-field label="Phone" type="tel" [(value)]="phone" />
        <og-text-field label="Booking link" type="url" [(value)]="bookingLink" />
        <fieldset>
          <legend>Opening hours</legend>
          <p class="muted">
            Leave a day empty when it is closed. Use the second line for a split day. A closing time
            before the opening time means after midnight.
          </p>
          @for (day of days; track day; let d = $index) {
            <div class="day">
              <strong>{{ day }}</strong>
              @for (line of week()[d]; track $index; let n = $index) {
                <label
                  ><span class="sr-only">{{ day }} line {{ n + 1 }} opens</span>
                  <input
                    type="time"
                    [value]="line.opens"
                    (change)="setTime(d, n, 'opens', $any($event.target).value)"
                /></label>
                –
                <label
                  ><span class="sr-only">{{ day }} line {{ n + 1 }} closes</span>
                  <input
                    type="time"
                    [value]="line.closes"
                    (change)="setTime(d, n, 'closes', $any($event.target).value)"
                /></label>
              }
            </div>
          }
        </fieldset>
        @if (id) {
          <og-item-tags kind="restaurant" [item]="id" />
        }
        <fieldset class="photos">
          <legend>Photos</legend>
          @if (!id) {
            <p class="muted">Save a draft first, then add photos.</p>
          } @else {
            <ul>
              @for (photo of photos(); track photo.id) {
                <li>
                  <img [src]="photo.src" [alt]="photo.alt" width="96" />
                  <og-text-field
                    [label]="'Describe photo ' + ($index + 1)"
                    [value]="photo.alt"
                    (valueChange)="describe(photo, $event)"
                  />
                  <span class="muted"
                    >{{ photo.cover ? 'Cover' : ''
                    }}{{ photo.generated ? ' · Illustration' : '' }}</span
                  >
                  @if (!photo.cover) {
                    <og-button variant="ghost" size="sm" (activated)="cover(photo)"
                      >Make photo {{ $index + 1 }} the cover</og-button
                    >
                  }
                  <og-button variant="ghost" size="sm" (activated)="drop(photo)"
                    >Remove photo {{ $index + 1 }}</og-button
                  >
                </li>
              }
            </ul>
            <label
              >Add a photo
              <input type="file" accept="image/jpeg,image/png,image/webp" (change)="add($event)" />
            </label>
            @if (canGenerate()) {
              @if (generating()) {
                <og-generate-image
                  kind="event"
                  [draft]="drafted()"
                  useLabel="Add to photos"
                  page="the restaurant’s"
                  [use]="keep"
                />
              } @else {
                <og-button variant="secondary" size="sm" (activated)="generating.set(true)"
                  >Generate a photo</og-button
                >
              }
            }
          }
        </fieldset>
        <section class="preview" aria-labelledby="preview-title">
          <h2 id="preview-title">Preview</h2>
          <p class="muted">How families will see it in the list.</p>
          <div class="card">
            <strong>{{ name() || 'Name' }}</strong>
            <span class="muted">
              {{ openNow() ? 'Open now' : 'Closed now' }} · {{ cuisine() || 'Cuisine' }} ·
              {{ area() || 'Area' }}{{ price() ? ' · ' + '$'.repeat(+price()) : '' }}
            </span>
            <span>{{ summary() }}</span>
          </div>
        </section>
        @if (todo().length) {
          <p class="muted">
            {{ todo().length }} {{ todo().length === 1 ? 'thing' : 'things' }} to finish before it
            can be published: {{ todo().join(', ') }}
          </p>
        }
        <div class="bar">
          <og-button variant="secondary" [disabled]="busy()" (activated)="save(false)"
            >Save draft</og-button
          >
          <og-button variant="accent" [disabled]="busy()" (activated)="save(true)">{{
            status() === 'published' ? 'Save changes' : 'Publish'
          }}</og-button>
        </div>
      </form>
    }
  `,
})
export class RestaurantForm {
  private readonly api = inject(RestaurantsApi);
  private readonly router = inject(Router);
  protected id = inject(ActivatedRoute).snapshot.paramMap.get('id');
  protected readonly family = FAMILY;
  protected readonly days = DAYS;
  protected readonly week = signal<Line[][]>(emptyWeek());
  /** Whether it is open this minute in Toronto, from the hours as typed, for the preview (L2-388 criterion 2). */
  protected readonly openNow = computed(() => {
    const now = new Date();
    const parts = new Intl.DateTimeFormat('en-CA', {
      timeZone: 'America/Toronto',
      weekday: 'short',
      hour: '2-digit',
      minute: '2-digit',
      hourCycle: 'h23',
    }).formatToParts(now);
    const at = (type: string) => parts.find((part) => part.type === type)?.value ?? '';
    const day = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'].indexOf(at('weekday'));
    const minute = Number(at('hour')) * 60 + Number(at('minute'));
    const mins = (time: string) => Number(time.slice(0, 2)) * 60 + Number(time.slice(3, 5));
    return this.periods().some((p) => {
      const [start, end] = [mins(p.opens), mins(p.closes)];
      const today = p.weekday === day && minute >= start && (end > start ? minute < end : true);
      const carried = end <= start && p.weekday === (day + 6) % 7 && minute < end;
      return today || carried;
    });
  });
  /** What a draft still needs before it can be published (L2-374 criterion 4). */
  protected readonly todo = computed(() =>
    (
      [
        ['name', this.name()],
        ['cuisine', this.cuisine()],
        ['summary', this.summary()],
        ['address', this.address()],
        ['area', this.area()],
        ['opening hours', this.periods().length ? 'x' : ''],
      ] as const
    )
      .filter(([, value]) => !value.trim())
      .map(([label]) => label),
  );
  private kept = blank();
  protected readonly loading = signal(!!this.id);
  protected readonly busy = signal(false);
  protected readonly status = signal('draft');
  protected readonly notice = signal('');
  /** Where families can open it once it is live (L2-388). */
  protected readonly liveAt = signal('');
  protected readonly photos = signal<RestaurantPhoto[]>([]);
  private readonly admin = inject(AdminApi);
  protected readonly canGenerate = computed(() => !!this.admin.session()?.imageGeneration);
  protected readonly generating = signal(false);
  /** The prompt starts from what the form already says, and the admin may rewrite it (L2-388 criterion 4). */
  protected readonly drafted = computed(() =>
    [
      'Natural photograph of a family-friendly',
      this.cuisine(),
      'restaurant,',
      this.name() || 'a restaurant',
      this.area() ? 'in ' + this.area() + ',' : '',
      'welcoming tables, soft daylight, documentary style',
    ]
      .filter(Boolean)
      .join(' '),
  );
  protected readonly keep = async (option: GeneratedOption) => {
    await this.photoWork((id) => this.api.addGenerated(id, option.id));
    this.generating.set(false);
  };
  /** Another restaurant with this name at this address; the admin may carry on (L2-388 criterion 3). */
  protected readonly twin = signal<RestaurantRow | null>(null);
  protected readonly problems = signal<string[]>([]);
  protected readonly name = signal('');
  protected readonly cuisine = signal('');
  protected readonly summary = signal('');
  protected readonly description = signal('');
  protected readonly address = signal('');
  protected readonly area = signal('');
  protected readonly price = signal('');
  protected readonly details = signal<string[]>([]);
  protected readonly dietary = signal('');
  protected readonly website = signal('');
  protected readonly phone = signal('');
  protected readonly bookingLink = signal('');

  constructor() {
    if (this.id) void this.load(this.id);
    effect((onCleanup) => {
      const [name, address] = [this.name().trim(), this.address().trim()];
      if (!name || !address) {
        this.twin.set(null);
        return;
      }
      const wait = setTimeout(() => {
        this.api
          .listed(name, address, this.id)
          .then((found) => this.twin.set(found.restaurant))
          .catch(() => this.twin.set(null));
      }, 400);
      onCleanup(() => clearTimeout(wait));
    });
  }

  private async load(id: string) {
    try {
      const found = await this.api.get(id);
      this.kept = found;
      this.photos.set(found.photos ?? []);
      this.status.set(found.status);
      this.name.set(found.name);
      this.cuisine.set(found.cuisine);
      this.summary.set(found.summary);
      this.description.set(found.description);
      this.address.set(found.address);
      this.area.set(found.area);
      this.price.set(found.priceRange ? '' + found.priceRange : '');
      this.details.set(found.familyDetails);
      this.dietary.set(found.dietaryOptions.join(', '));
      this.website.set(found.website);
      this.phone.set(found.phone);
      this.bookingLink.set(found.bookingLink);
      this.week.set(this.toWeek(found.hours));
    } catch {
      this.problems.set(['Couldn’t load this restaurant. Go back and try again.']);
    } finally {
      this.loading.set(false);
    }
  }

  private toWeek(hours: RestaurantDetails['hours']) {
    const week = emptyWeek();
    for (const day of week.keys())
      hours
        .filter((period) => period.weekday === day)
        .slice(0, 2)
        .forEach((period, n) => (week[day][n] = { opens: period.opens, closes: period.closes }));
    return week;
  }

  protected setTime(day: number, line: number, side: 'opens' | 'closes', value: string) {
    this.week.update((now) =>
      now.map((lines, d) =>
        d === day ? lines.map((one, n) => (n === line ? { ...one, [side]: value } : one)) : lines,
      ),
    );
  }

  /** A line with only one time is left out, and the server says what is wrong with the rest. */
  private periods() {
    return this.week().flatMap((lines, weekday) =>
      lines.filter((line) => line.opens && line.closes).map((line) => ({ weekday, ...line })),
    );
  }

  protected toggle(key: string) {
    this.details.update((now) =>
      now.includes(key) ? now.filter((x) => x !== key) : [...now, key],
    );
  }

  private read(): RestaurantDetails {
    return {
      ...this.kept,
      name: this.name(),
      cuisine: this.cuisine(),
      summary: this.summary(),
      description: this.description(),
      address: this.address(),
      area: this.area(),
      priceRange: this.price() ? Number(this.price()) : null,
      familyDetails: this.details(),
      dietaryOptions: this.dietary()
        .split(',')
        .map((x) => x.trim())
        .filter(Boolean),
      website: this.website(),
      phone: this.phone(),
      bookingLink: this.bookingLink(),
      hours: this.periods(),
    };
  }

  private async photoWork(work: (id: string) => Promise<{ photos?: RestaurantPhoto[] }>) {
    if (!this.id) return;
    this.problems.set([]);
    try {
      this.photos.set((await work(this.id)).photos ?? []);
    } catch (error) {
      const body =
        error instanceof HttpErrorResponse ? (error.error as Record<string, string[]>) : {};
      this.problems.set(
        body?.['problems'] ?? ['Couldn’t change the photos. Nothing was changed. Try again.'],
      );
    }
  }

  protected add(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (file) void this.photoWork((id) => this.api.addPhoto(id, file));
  }

  protected describe(photo: RestaurantPhoto, alt: string) {
    void this.photoWork((id) => this.api.changePhoto(id, photo.id, { alt }));
  }

  protected cover(photo: RestaurantPhoto) {
    void this.photoWork((id) => this.api.changePhoto(id, photo.id, { cover: true }));
  }

  protected drop(photo: RestaurantPhoto) {
    void this.photoWork((id) => this.api.removePhoto(id, photo.id));
  }

  protected async save(publish: boolean) {
    this.busy.set(true);
    this.notice.set('');
    this.liveAt.set('');
    this.problems.set([]);
    try {
      const saved = this.id
        ? await this.api.save(this.id, this.read())
        : await this.api.create(this.read());
      // A second save of a new restaurant changes it, and never adds another.
      const added = !this.id;
      this.id = saved.id;
      this.kept = saved;
      if (publish && saved.status !== 'published') await this.api.publish(saved.id);
      if (added) {
        void this.router.navigate(['/restaurants', saved.id], { replaceUrl: true });
        return;
      }
      this.status.set(publish ? 'published' : saved.status);
      this.notice.set(publish ? `${saved.name} is live.` : 'Draft saved. Only admins can see it.');
      if (publish) this.liveAt.set('https://oggio.ca/r/' + saved.slug);
    } catch (error) {
      const body =
        error instanceof HttpErrorResponse ? (error.error as Record<string, string[]>) : {};
      const list = body?.['problems'] ?? body?.['missing'];
      this.problems.set(
        list?.length ? list : ['Couldn’t save. Everything you entered is kept. Try again.'],
      );
    } finally {
      this.busy.set(false);
    }
  }
}
