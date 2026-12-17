import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { SharingClient, type ShareContacts } from '@oggio/api';

/** One row of the Share page. */
export interface Person {
  /** Stays the same while the page is open, whatever changes about the person. */
  key: string;
  kind: 'family' | 'saved' | 'once';
  id: string | null;
  name: string;
  /** "Partner" or a child's age. */
  what: string;
  email: string;
  stopped: boolean;
}

/** Thrown with the message for each field the server refused. */
export class Refused extends Error {
  constructor(readonly fields: Record<string, string | undefined>) {
    super('Refused');
  }
}

/** Who can get this share and who has been picked. It belongs to one open Share page. */
@Injectable()
export class ShareList {
  private readonly client = inject(SharingClient);
  private readonly contacts = signal<ShareContacts | undefined>(undefined);
  private readonly once = signal<Person[]>([]);
  private readonly picked = signal<ReadonlySet<string>>(new Set());

  readonly sender = computed(() => this.contacts()?.sender ?? '');
  readonly family = computed<Person[]>(() =>
    (this.contacts()?.family ?? []).map((x) => ({
      key: x.member,
      kind: 'family',
      id: x.id,
      name: x.name,
      what: x.member === 'partner' ? 'Partner' : String(x.age ?? ''),
      email: x.email ?? '',
      stopped: x.stopped,
    })),
  );
  readonly others = computed<Person[]>(() => [
    ...(this.contacts()?.people ?? []).map((x): Person => ({
      ...x,
      key: x.id,
      kind: 'saved',
      what: '',
    })),
    ...this.once(),
  ]);
  private readonly everyone = computed(() => [...this.family(), ...this.others()]);
  readonly chosen = computed(() =>
    this.everyone().filter((x) => x.email && !x.stopped && this.picked().has(x.key)),
  );

  async load() {
    this.contacts.set(await this.client.contacts());
  }

  isPicked(person: Person) {
    return this.chosen().some((x) => x.key === person.key);
  }

  pick(key: string, on = true) {
    this.picked.update((keys) => {
      const next = new Set(keys);
      if (on) next.add(key);
      else next.delete(key);
      return next;
    });
  }

  /** Start again with the same people. */
  clear() {
    this.picked.set(new Set());
  }

  /** The sentence when someone else on the page has this address, whatever its capitals. */
  taken(email: string, except = '') {
    const same = this.everyone().find(
      (x) => x.key !== except && x.email.toLowerCase() === email.toLowerCase(),
    );
    return email && same ? `${same.name} already has this email` : '';
  }

  async saveFamily(member: string, email: string) {
    const saved = await this.saving(() => this.client.saveFamily(member, email));
    this.contacts.update(
      (all) => all && { ...all, family: all.family.map((x) => (x.member === member ? saved : x)) },
    );
    this.pick(member, !!saved.email && !saved.stopped);
  }

  async savePerson(id: string | null, name: string, email: string) {
    const saved = await this.saving(() => this.client.savePerson(id, name, email));
    this.contacts.update((all) => {
      const people = all?.people.filter((x) => x.id !== saved.id) ?? [];
      people.push(saved);
      people.sort((a, b) => a.name.localeCompare(b.name));
      return all && { ...all, people };
    });
    if (!id) this.pick(saved.id);
  }

  addOnce(name: string, email: string) {
    const key = 'once-' + this.once().length;
    this.once.update((all) => [
      ...all,
      { key, kind: 'once', id: null, name, what: '', email, stopped: false },
    ]);
    this.pick(key);
  }

  /** Removes a saved person, and returns how to put them back as they were. */
  async remove(person: Person) {
    const picked = this.isPicked(person);
    await this.saving(() => this.client.removePerson(person.id!));
    this.contacts.update(
      (all) => all && { ...all, people: all.people.filter((x) => x.id !== person.id) },
    );
    return async () => {
      await this.savePerson(null, person.name, person.email);
      const back = this.others().find((x) => x.email === person.email);
      if (back) this.pick(back.key, picked);
    };
  }

  /** The server says these people want no more share emails. */
  stop(emails: string[]) {
    const stopped = new Set(emails.map((x) => x.toLowerCase()));
    const mark = <T extends { email: string | null; stopped: boolean }>(x: T) =>
      stopped.has(x.email?.toLowerCase() ?? '') ? { ...x, stopped: true } : x;
    this.contacts.update(
      (all) => all && { ...all, family: all.family.map(mark), people: all.people.map(mark) },
    );
    this.once.update((all) => all.map(mark));
  }

  private async saving<T>(work: () => Promise<T>) {
    try {
      return await work();
    } catch (error) {
      const answer = error instanceof HttpErrorResponse ? error : undefined;
      const fields = answer?.status === 400 ? answer.error?.errors : undefined;
      if (fields) throw new Refused({ name: fields.name?.[0], email: fields.email?.[0] });
      // The household or the list changed somewhere else, so show it as it is now.
      if (answer?.status === 404 || answer?.status === 409) {
        await this.load().catch(() => undefined);
        throw new Refused({ form: 'This list has changed. Check it and try again.' });
      }
      throw new Refused({ form: 'Couldn’t save this. Please try again.' });
    }
  }
}
