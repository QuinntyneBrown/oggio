import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  model,
  type OnInit,
  untracked,
} from '@angular/core';
import { disabled, form, FormField } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import type { GroupAnswer, Household } from '@oggio/api';
import {
  AddButton,
  Alert,
  ChipGroup,
  DangerLink,
  FormField as Field,
  Icon,
  LocationField,
  RadioGroup,
  TextField,
} from '@oggio/components';
import {
  answerFor,
  answerForChildren,
  faiths,
  homes,
  newChild,
  removalMessage,
  savedAnswers,
  validAge,
  type Person,
} from './answers';
import { DeviceLocation } from './device-location';
import { DrivingFields } from './driving-fields';
import { PersonFields } from './person-fields';
import { readSetupDraft, rememberSetup } from './setup-draft';

export type EditGroup =
  'about' | 'partner' | 'children' | 'child-name' | 'faith' | 'location' | 'driving';

@Component({
  imports: [
    AddButton,
    Alert,
    ChipGroup,
    DangerLink,
    DrivingFields,
    Field,
    FormField,
    Icon,
    LocationField,
    PersonFields,
    RadioGroup,
    RouterLink,
    TextField,
  ],
  selector: 'og-household-fields',
  host: { class: 'og-ui' },
  styleUrl: './household-fields.scss',
  templateUrl: './household-fields.html',
})
export class HouseholdFields implements OnInit {
  readonly group = input.required<EditGroup>();
  readonly household = input.required<Household>();
  readonly childIndex = input(1);
  readonly shortcut = input('');
  readonly errors = model<Record<string, string[]>>({});
  readonly loading = input(false);
  readonly setup = input(false);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);
  private editedErrors?: Record<string, string[]>;
  protected readonly device = new DeviceLocation();
  readonly locating = this.device.pending;
  protected readonly homes = homes;
  protected readonly faiths = faiths;

  private readonly saved = computed(() => {
    this.group();
    this.childIndex();
    return savedAnswers(this.household());
  });
  private readonly draft = computed(() =>
    this.setup() ? readSetupDraft(this.group(), this.saved()) : undefined,
  );
  protected readonly values = linkedSignal(() => this.draft()?.values ?? this.saved());
  protected readonly fields = form(this.values, (path) => disabled(path.name, this.loading));
  protected readonly expanded = linkedSignal(
    () => this.draft()?.expanded ?? this.saved().children.length - 1,
  );
  protected readonly nameBlurred = linkedSignal(() => {
    this.saved();
    return false;
  });
  protected readonly warning = computed(() =>
    removalMessage(this.saved().home, this.values().home),
  );

  constructor() {
    effect(() => {
      // A new server response opens the first affected card. Correcting one
      // field must not move focus to a different child mid-keystroke.
      if (this.errors() === this.editedErrors) return;
      const key = Object.keys(this.errors()).find((key) => key.startsWith('children['));
      const index = key?.match(/^children\[(\d+)\]/)?.[1];
      if (index !== undefined) untracked(() => this.openCard(+index));
    });
  }

  ngOnInit() {
    if (this.setup() && !this.draft()) sessionStorage.removeItem('draft.' + this.group());
    if (this.group() !== 'children') return;
    const shortcut = this.shortcut();
    if (shortcut === 'add') {
      this.addChild();
      return;
    }
    const match = /^(age|interests)-(\d+)$/.exec(shortcut);
    if (!match) return;
    const index = Number(match[2]) - 1;
    if (!this.values().children[index]) return;
    this.expanded.set(index);
    this.focusField('children[' + index + '].' + match[1]);
  }

  readonly note = computed(() => {
    if (this.group() === 'children') {
      const names = this.values()
        .children.filter((child) => child.name.trim())
        .map(
          (child) =>
            child.name.trim() + (validAge(child.age, false) && +child.age ? ', ' + child.age : ''),
        );
      return names.length ? 'Added so far: ' + names.join(' · ') : '';
    }
    if (this.group() !== 'partner') return '';
    const partner = this.values().partner;
    const n = partner.interests.length;
    return n && partner.name.trim()
      ? n + (n === 1 ? ' interest' : ' interests') + ' picked for ' + partner.name.trim()
      : '';
  });

  readonly valid = computed(() => {
    if (this.loading() || this.locating() || Object.keys(this.errors()).length) return false;
    const data = this.values();
    switch (this.group()) {
      case 'about':
        return !!data.name.trim() && !!data.home;
      case 'partner':
        return !!data.partner.name.trim() && validAge(data.partner.age, true);
      case 'children':
      case 'child-name':
        return (
          data.children.length > 0 &&
          data.children.every(
            (child) => !!child.name.trim() && (this.setup() || validAge(child.age, false)),
          )
        );
      case 'location':
        return data.savedLocation || !!data.place.trim() || !!this.device.found();
      case 'driving':
      case 'faith':
        return true;
    }
  });

  checkAges() {
    if (this.group() !== 'children') return true;
    const index = this.values().children.findIndex((child) => !validAge(child.age, false));
    if (index < 0) return true;
    const key = 'children[' + index + '].age';
    this.errors.set({ [key]: ['Enter an age from 0 to 17.'] });
    this.openCard(index);
    this.focusField(key);
    return false;
  }

  readonly answer = computed((): GroupAnswer => {
    const data = this.values();
    switch (this.group()) {
      case 'about':
        return {
          name: data.name.trim(),
          home: homes.find((item) => item.value === data.home)!.value,
        };
      case 'partner':
        return answerFor(data.partner);
      case 'children':
      case 'child-name':
        return { children: answerForChildren(data.children, this.saved().children) };
      case 'faith':
        return { faith: data.faith[0] ?? null };
      case 'driving':
        return { cars: data.cars, minutes: data.minutes };
      case 'location': {
        const found = this.device.found();
        if (found) return { point: found.point };
        return data.place.trim() ? { place: data.place.trim() } : {};
      }
    }
  });

  protected clear(key: string) {
    if (!this.errors()[key] && !this.errors()['children']) return;
    const left = { ...this.errors() };
    delete left[key];
    delete left['children'];
    this.setRemainingErrors(left);
  }

  private setRemainingErrors(errors: Record<string, string[]>) {
    this.editedErrors = errors;
    this.errors.set(errors);
  }

  protected initial(name: string) {
    return (Array.from(name)[0] ?? '?').toUpperCase();
  }

  protected childHasError(index: number) {
    return Object.keys(this.errors()).some((key) => key.startsWith('children[' + index + '].'));
  }

  protected update(patch: Partial<ReturnType<typeof savedAnswers>>) {
    this.values.update((data) => ({ ...data, ...patch }));
    this.rememberDraft();
  }

  protected openCard(index: number) {
    this.expanded.set(index);
    this.rememberDraft();
  }

  // A reload can start before the next render. Persist in the input handler itself.
  private rememberDraft() {
    if (this.setup()) rememberSetup(this.group(), this.values(), this.expanded());
  }

  protected editChild(index: number, child: Person) {
    this.update({
      children: this.values().children.map((item, i) => (i === index ? child : item)),
    });
  }

  protected rename(child: Person, name: string) {
    const index = this.childIndex() - 1;
    this.editChild(index, { ...child, name });
    this.clear('children[' + index + '].name');
  }

  protected addChild() {
    const children = this.values().children;
    if (children.length >= 10) return;
    this.expanded.set(children.length);
    this.update({ children: [...children, newChild()] });
    this.clear('children');
    this.focusField('children[' + children.length + '].name', this.setup());
  }

  protected removeChild(index: number) {
    this.expanded.set(0);
    this.update({ children: this.values().children.filter((_, i) => i !== index) });
    // Server field keys follow the original positions of siblings.
    const remaining: Record<string, string[]> = {};
    for (const [key, messages] of Object.entries(this.errors())) {
      const match = /^children\[(\d+)\](\..+)$/.exec(key);
      if (!match || +match[1] === index) continue;
      const position = +match[1] > index ? +match[1] - 1 : +match[1];
      remaining['children[' + position + ']' + match[2]] = messages;
    }
    this.setRemainingErrors(remaining);
    this.focusField('children[0].name');
  }

  focusField(key: string, respectNewFocus = false) {
    const document = this.host.nativeElement.ownerDocument;
    const before = document.activeElement;
    afterNextRender(
      () => {
        // A removed control can leave focus on the body. Respect a newer choice of control.
        const active = document.activeElement;
        if (respectNewFocus && active !== before && active !== document.body) return;
        const containers = Array.from(
          this.host.nativeElement.querySelectorAll<HTMLElement>('[data-key]'),
        );
        const container = containers.find((item) => item.dataset['key'] === key);
        const control =
          container?.querySelector<HTMLInputElement>('input') ?? container?.querySelector('button');
        control?.focus();
      },
      { injector: this.injector },
    );
  }

  protected typePlace(place: string) {
    this.update({ place });
    this.clear('location');
    this.device.clear();
  }

  protected async locate() {
    this.clear('location');
    await this.device.locate();
    if (this.device.found()) this.update({ place: '' });
  }
}
