import { Component, computed, input, model, output, signal } from '@angular/core';
import { form, FormField } from '@angular/forms/signals';
import { ChipGroup, FormField as Field, Icon, TextField } from '@oggio/components';
import { interests, validAge, type Person } from './answers';

@Component({
  selector: 'og-person-fields',
  imports: [Field, FormField, ChipGroup, Icon, TextField],
  host: { class: 'og-ui' },
  styleUrl: './person-fields.scss',
  templateUrl: './person-fields.html',
})
export class PersonFields {
  readonly person = model.required<Person>();
  readonly setup = input(false);
  readonly prefix = input.required<string>();
  readonly errors = input.required<Record<string, string[]>>();
  readonly edited = output<string>();
  protected readonly fields = form(this.person);
  protected readonly partner = computed(() => this.prefix() === 'partner');
  protected readonly min = computed(() => (this.partner() ? 18 : 0));
  protected readonly max = computed(() => (this.partner() ? 120 : 17));
  protected readonly ageBlurred = signal(false);
  protected readonly spoken = signal('');
  protected readonly count = computed(() => {
    const picked = this.person().interests.length;
    return picked ? picked + ' picked' : 'Pick any';
  });
  protected readonly name = computed(() => this.person().name.trim());
  protected readonly ageLabel = computed(
    () => 'How old is ' + (this.name() || (this.partner() ? 'your partner' : 'this child')) + '?',
  );
  protected readonly interestLabel = computed(() =>
    this.name() ? 'What ' + this.name() + ' enjoys' : 'What they enjoy',
  );
  protected readonly choices = computed(() =>
    Array.from(new Set([...interests, ...this.person().originalInterests]), (value) => ({
      value,
      label: value,
    })),
  );
  protected readonly ageError = computed(() => {
    const message = this.errors()[this.prefix() + '.age']?.[0];
    if (message) return message;
    const age = this.person().age;
    if (!this.ageBlurred() || !age || validAge(age, this.partner())) return '';
    return 'Enter an age from ' + this.min() + ' to ' + this.max() + '.';
  });
  protected typeAge(value: string) {
    this.ageBlurred.set(false);
    this.spoken.set('');
    this.person.update((person) => ({ ...person, age: value }));
    this.edited.emit(this.prefix() + '.age');
  }
  /**
   * Keeps an age being typed in focus while "−" or "+" is pressed, as a native number field does.
   * Losing focus can show an error, which would move the button away from the pointer.
   */
  protected hold(press: Event, field: HTMLInputElement) {
    if (document.activeElement === field) press.preventDefault();
  }
  protected step(direction: number) {
    const current = this.person().age;
    const age =
      current && Number.isFinite(+current)
        ? Math.min(this.max(), Math.max(this.min(), Math.trunc(+current) + direction))
        : this.min();
    this.typeAge(String(age));
    // The setup footer already reads a named child's non-zero age.
    if (!this.setup() || this.partner() || !this.name() || !age) this.spoken.set(String(age));
  }
  protected choose(interests: string[]) {
    this.person.update((person) => ({ ...person, interests }));
    // One polite announcement. A named partner's footer includes their count.
    const inFooter = this.setup() && this.partner() && this.name() && interests.length;
    this.spoken.set(inFooter ? '' : this.count());
    this.edited.emit(this.prefix() + '.interests');
  }
}
