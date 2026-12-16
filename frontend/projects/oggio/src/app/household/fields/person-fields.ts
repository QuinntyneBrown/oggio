import { Component, computed, input, model, output, signal } from '@angular/core';
import { form, FormField } from '@angular/forms/signals';
import { ChipGroup, FormField as Field, InlineMessage } from '@oggio/components';
import { interests, validAge, type Person } from './answers';

@Component({
  selector: 'og-person-fields',
  imports: [Field, FormField, ChipGroup, InlineMessage],
  host: { class: 'og-ui' },
  styleUrl: './person-fields.scss',
  templateUrl: './person-fields.html',
})
export class PersonFields {
  readonly person = model.required<Person>();
  readonly prefix = input.required<string>();
  readonly errors = input.required<Record<string, string[]>>();
  readonly edited = output<string>();
  protected readonly fields = form(this.person);
  protected readonly partner = computed(() => this.prefix() === 'partner');
  protected readonly min = computed(() => (this.partner() ? 18 : 0));
  protected readonly max = computed(() => (this.partner() ? 120 : 17));
  protected readonly ageBlurred = signal(false);
  protected readonly spokenAge = signal('');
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
    if (!this.ageBlurred() || validAge(this.person().age, this.partner())) return '';
    return 'Enter an age from ' + this.min() + ' to ' + this.max() + '.';
  });
  protected typeAge(value: string) {
    this.ageBlurred.set(false);
    this.spokenAge.set('');
    this.person.update((person) => ({ ...person, age: value }));
    this.edited.emit(this.prefix() + '.age');
  }
  protected step(direction: number) {
    const current = this.person().age;
    const age =
      current && Number.isFinite(+current)
        ? Math.min(this.max(), Math.max(this.min(), Math.trunc(+current) + direction))
        : this.min();
    this.typeAge(String(age));
    this.spokenAge.set(String(age));
  }
  protected choose(interests: string[]) {
    this.person.update((person) => ({ ...person, interests }));
    this.edited.emit(this.prefix() + '.interests');
  }
}
