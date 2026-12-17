import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  output,
  signal,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { emailProblem, nameProblem } from '@oggio/api';
import { Alert, Button, Checkbox, DangerLink, FormField, Icon, TextField } from '@oggio/components';
import { type Person, Refused, ShareList } from './share-list';

/** L2-286, L2-287: the household and everyone else, with one editor open at a time. */
@Component({
  selector: 'og-share-people',
  imports: [Alert, Button, Checkbox, DangerLink, FormField, Icon, NgTemplateOutlet, TextField],
  templateUrl: './share-people.html',
  styleUrl: './share-people.scss',
})
export class SharePeople {
  protected readonly list = inject(ShareList);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);
  /** Someone was removed. The page offers to put them back. */
  readonly removed = output<{ name: string; undo: () => Promise<void> }>();

  /** The key of the person being changed, or "add". */
  protected readonly editing = signal('');
  protected readonly name = signal('');
  protected readonly email = signal('');
  protected readonly keep = signal(true);
  protected readonly busy = signal(false);
  protected readonly errors = signal<Record<string, string | undefined>>({});
  protected readonly said = signal('');
  private readonly person = computed(() =>
    [...this.list.family(), ...this.list.others()].find((x) => x.key === this.editing()),
  );
  /** There is nothing to save for someone who has no address and is given none. */
  protected readonly idle = computed(
    () => this.person()?.kind === 'family' && !this.person()?.email && !this.email().trim(),
  );

  protected line(person: Person) {
    if (person.stopped) return 'Doesn’t want these emails';
    return (person.email || 'No email yet') + (person.kind === 'once' ? ' · Just this once' : '');
  }

  protected open(key: string, person?: Person) {
    this.editing.set(key);
    this.name.set(person?.name ?? '');
    this.email.set(person?.email ?? '');
    this.keep.set(true);
    this.errors.set({});
    this.said.set('');
    this.focus('.share-form input');
  }

  protected close() {
    const opener = this.editing();
    this.editing.set('');
    // The button that opened the editor, which a person just removed no longer has.
    this.focus(`[data-opens="${opener}"], [data-opens="add"]`);
  }

  protected async submit(event: Event) {
    event.preventDefault();
    if (this.busy() || this.idle()) return;
    const person = this.person();
    const family = person?.kind === 'family';
    const name = this.name().trim();
    const email = this.email().trim();
    const clearing = family && !email;
    const errors = {
      name: family ? '' : nameProblem(name),
      email: clearing ? '' : emailProblem(email) || this.list.taken(email, person?.key),
    };
    this.errors.set(errors);
    if (errors.name || errors.email) return this.focusError();
    await this.run(async () => {
      if (family) await this.list.saveFamily(person.key, email);
      else if (person) await this.list.savePerson(person.id, name, email);
      else if (this.keep()) await this.list.savePerson(null, name, email);
      else this.list.addOnce(name, email);
      const who = person?.name ?? name;
      this.close();
      this.said.set(
        person ? (clearing ? `Email removed for ${who}` : `${who} saved`) : `${who} added`,
      );
    });
  }

  protected async remove() {
    const person = this.person();
    if (!person || this.busy()) return;
    await this.run(async () => {
      const undo = await this.list.remove(person);
      this.close();
      this.removed.emit({ name: person.name, undo });
    });
  }

  private async run(work: () => Promise<void>) {
    this.busy.set(true);
    this.errors.set({});
    try {
      await work();
    } catch (error) {
      if (!(error instanceof Refused)) throw error;
      // Whoever was being changed may have gone.
      if (this.editing() !== 'add' && !this.person()) this.close();
      this.errors.set(error.fields);
      this.focusError();
    } finally {
      this.busy.set(false);
    }
  }

  private focusError() {
    this.focus('.share-form [aria-invalid]');
  }

  private focus(selector: string) {
    afterNextRender(() => this.host.nativeElement.querySelector<HTMLElement>(selector)?.focus(), {
      injector: this.injector,
    });
  }
}
