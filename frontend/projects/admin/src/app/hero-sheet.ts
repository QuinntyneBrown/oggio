import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, output, resource, signal } from '@angular/core';
import { AdminApi } from './admin-api';
import { GenerateImage } from './generate-image';
import type { GeneratedOption } from './models';
import { Alert, Button, Dialog, Icon, Spinner } from '@oggio/components';
import { CollectionsApi, photoSrc, type HeroChoice, type HeroImage } from './collections-api';
import { fileError } from './upload';

interface Tile extends HeroChoice {
  name: string;
}

/** Chooses a hero from the library, uploads one or generates one (L2-327 criteria 2 to 5, L2-365). */
@Component({
  selector: 'og-hero-sheet',
  imports: [Alert, Button, Dialog, GenerateImage, Icon, Spinner],
  styleUrl: './hero-sheet.scss',
  template: `
    <og-dialog
      [heading]="generating() ? 'Generate a hero image' : 'Hero image'"
      [(open)]="open"
      [busy]="busy()"
      busyStatus="Uploading…"
    >
      @if (open() && generating()) {
        <button class="library" type="button" (click)="generating.set(false)">
          <og-icon name="arrow-left" />Image library
        </button>
        <og-generate-image kind="hero" [draft]="draft()" useLabel="Use as hero" [use]="keep" />
      } @else if (open()) {
        @if (problem()) {
          <og-alert tone="danger">{{ problem() }}</og-alert>
        }
        <p class="about">
          Shown wide at the top of the page and in link previews. At least 2400 × 1000 px; keep
          faces away from the edges.
        </p>
        <div class="ways" [class.two]="canGenerate()" data-autofocus>
          <input
            #picker
            hidden
            type="file"
            accept="image/jpeg,image/png"
            (change)="upload(picker.files?.[0]); picker.value = ''"
          />
          <button class="upload" type="button" [disabled]="busy()" (click)="picker.click()">
            @if (busy()) {
              <og-spinner />Uploading…
            } @else {
              <og-icon name="upload" />Upload an image
            }
          </button>
          @if (canGenerate()) {
            <button
              class="upload generate"
              type="button"
              [disabled]="busy()"
              (click)="problem.set(''); generating.set(true)"
            >
              <og-icon name="sparkles" />Generate one
            </button>
          }
        </div>
        @if (library.error()) {
          <og-alert tone="danger"
            >Couldn’t load the library.
            <og-button actions variant="link" (activated)="library.reload()"
              >Try again</og-button
            ></og-alert
          >
        } @else if (library.isLoading()) {
          <p class="about" role="status">Loading images…</p>
        }
        <ul aria-label="Library">
          @for (tile of tiles(); track tile.photoId) {
            <li>
              <button
                type="button"
                [attr.aria-pressed]="tile.photoId === picked()"
                [disabled]="busy()"
                (click)="picked.set(tile.photoId)"
              >
                <img [src]="src(tile.photoId)" [alt]="tile.name" loading="lazy" />
                @if (tile.generated) {
                  <span class="made"><og-icon name="sparkles" />Generated</span>
                }
                @if (tile.photoId === picked()) {
                  <span class="tick"><og-icon name="check" /></span>
                }
              </button>
            </li>
          }
        </ul>
      }
      @if (!generating()) {
        <og-button actions variant="ghost" [disabled]="busy()" (activated)="open.set(false)"
          >Cancel</og-button
        >
      }
      @if (!generating()) {
        <og-button actions [disabled]="busy() || !choice()" (activated)="use()"
          >Use this image</og-button
        >
      }
    </og-dialog>
  `,
})
export class HeroSheet {
  private readonly api = inject(CollectionsApi);
  private readonly admin = inject(AdminApi);
  readonly current = input.required<HeroImage | null>();
  /** The collection's name, for the first prompt (L2-365 criterion 2). */
  readonly name = input('');
  protected readonly canGenerate = computed(() => !!this.admin.session()?.imageGeneration);
  protected readonly generating = signal(false);
  protected readonly draft = computed(
    () =>
      `Wide panoramic photograph for a collection of family outings called “${this.name().trim() || 'Untitled'}”: families outdoors together, open sky on the left for the title, bright natural light`,
  );
  /** The picked option joins the uploads of this visit, chosen. */
  protected readonly keep = async (option: GeneratedOption) => {
    const made = await this.api.keepGenerated(option.id);
    this.uploads.update((all) => [
      { ...made, generated: true, name: made.alt || 'A generated image with no description yet' },
      ...all,
    ]);
    this.picked.set(made.photoId);
    this.generating.set(false);
  };
  /** Another image than the current one. */
  readonly chosen = output<HeroChoice>();
  protected readonly src = photoSrc;
  protected readonly open = signal(false);
  protected readonly busy = signal(false);
  protected readonly problem = signal('');
  protected readonly picked = signal('');
  /** Uploads of this visit. The server removes those that no collection uses. */
  private readonly uploads = signal<Tile[]>([]);
  protected readonly library = resource({
    params: () => this.open() || undefined,
    loader: () => this.api.heroes(),
  });
  protected readonly tiles = computed<Tile[]>(() => {
    const current = this.current();
    const all = [
      ...this.uploads(),
      ...(current ? [named(current)] : []),
      ...(this.library.hasValue() ? this.library.value().map(named) : []),
    ];
    return all.filter((tile, at) => all.findIndex((x) => x.photoId === tile.photoId) === at);
  });
  protected readonly choice = computed(() =>
    this.tiles().find((tile) => tile.photoId === this.picked()),
  );

  start() {
    this.problem.set('');
    this.generating.set(false);
    this.picked.set(this.current()?.photoId ?? '');
    this.open.set(true);
  }
  protected async upload(file?: File) {
    if (!file || this.busy()) return;
    this.problem.set(refusal(file));
    if (this.problem()) return;
    this.busy.set(true);
    try {
      const made = await this.api.uploadHero(file);
      this.uploads.update((all) => [{ ...made, name: file.name + ', just uploaded' }, ...all]);
      this.picked.set(made.photoId);
    } catch (error) {
      const status = error instanceof HttpErrorResponse ? error.status : 0;
      this.problem.set(
        status === 413
          ? tooLarge
          : (status === 400 && (error as HttpErrorResponse).error?.detail) ||
              'Couldn’t upload. Try again.',
      );
    } finally {
      this.busy.set(false);
    }
  }
  protected use() {
    const choice = this.choice();
    if (choice && choice.photoId !== this.current()?.photoId)
      this.chosen.emit({ photoId: choice.photoId, alt: choice.alt });
    this.open.set(false);
  }
}

const tooLarge = 'This image is over 8 MB.';
const named = ({ photoId, alt, generated }: HeroChoice): Tile => ({
  photoId,
  alt,
  generated,
  name: alt || 'An image with no description yet',
});
function refusal(file: File) {
  if (file.size > 8 * 1024 * 1024) return tooLarge;
  return fileError(file) && 'Choose a JPEG or PNG.';
}
