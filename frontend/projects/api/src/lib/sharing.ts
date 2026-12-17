import { HttpClient } from '@angular/common/http';
import { inject, Service, signal } from '@angular/core';
import { firstValueFrom, timeout, type Observable } from 'rxjs';

export type ShareKind = 'event' | 'film';

/** An event as its email will describe it, from Oggio's own record (L2-289). */
export interface SharedEvent {
  kind: ShareKind;
  id: string;
  title: string;
  when: string;
  where: string;
  factLabel: string;
  fact: string;
  image: string | null;
  hasLink: boolean;
}
export interface FamilyContact {
  member: string;
  name: string;
  age: number | null;
  id: string | null;
  email: string | null;
  stopped: boolean;
}
export interface OtherContact {
  id: string;
  name: string;
  email: string;
  stopped: boolean;
}
export interface ShareContacts {
  family: FamilyContact[];
  people: OtherContact[];
  /** The first name the emails will carry. */
  sender: string;
}
export interface ShareRequest {
  kind: ShareKind;
  id: string;
  contacts: string[];
  people: { name: string; email: string }[];
  note: string | null;
}

const patience = 15_000;

/** The share page of an event, or null for one that can't be shared, such as a sample. */
function shareAddress(kind: ShareKind, id: string | number | undefined) {
  const known = kind === 'event' ? /^([\da-f]{16}|[\da-f]{64})$/i : /^-?\d{1,10}$/;
  return known.test(String(id)) ? `/share/${kind}/${id}` : null;
}

/** L2-285 to L2-288: what a family shares, and with whom. */
@Service()
export class SharingClient {
  private readonly http = inject(HttpClient);
  private asking?: Promise<boolean>;
  private readonly on = signal(false);
  /** Whether to offer Share. False until the server says otherwise. */
  readonly available = this.on.asReadonly();

  /** Where an event's Share button goes, or null for no button. */
  address(kind: ShareKind, id: string | number | undefined) {
    return this.on() ? shareAddress(kind, id) : null;
  }

  /** Asks once for each visit. A failed read is asked again by the next screen. */
  check() {
    return (this.asking ??= firstValueFrom(
      this.http.get<{ available: boolean }>('/api/share').pipe(timeout(patience)),
    ).then(
      ({ available }) => {
        this.on.set(available === true);
        return this.on();
      },
      () => {
        this.asking = undefined;
        return false;
      },
    ));
  }

  event(kind: ShareKind, id: string) {
    return this.run(this.http.get<SharedEvent>(`/api/share/${kind}/${id}`));
  }

  contacts() {
    return this.run(this.http.get<ShareContacts>('/api/share/people'));
  }

  /** An empty email removes the address. */
  saveFamily(member: string, email: string) {
    return this.run(this.http.put<FamilyContact>('/api/share/family/' + member, { email }));
  }

  savePerson(id: string | null, name: string, email: string) {
    const body = { name, email };
    return this.run(
      id
        ? this.http.put<OtherContact>('/api/share/people/' + id, body)
        : this.http.post<OtherContact>('/api/share/people', body),
    );
  }

  removePerson(id: string) {
    return this.run(this.http.delete<void>('/api/share/people/' + id));
  }

  /** The key makes a repeat of one request safe after a lost answer. */
  send(request: ShareRequest, key: string) {
    return this.run(
      this.http.post<void>('/api/share', request, { headers: { 'Idempotency-Key': key } }),
    );
  }

  private run<T>(call: Observable<T>) {
    return firstValueFrom(call.pipe(timeout(patience)));
  }
}

const address = /^[^\s@<>"(),:;\\[\]]+@[^\s@<>"(),:;\\[\]]+\.[^\s@.<>"(),:;\\[\]]{2,}$/;
const webAddress = /\/\/|\bwww[.。｡]|[\p{L}\p{N}][.。｡](?:\p{L}{2,}|xn--)/iu;

/** The server has the last word. These answer at once, and cover someone added for one share only. */
export function emailProblem(email: string) {
  return email.length <= 254 && address.test(email) ? '' : 'Check the email address';
}

export function nameProblem(name: string) {
  if (!name) return 'Add a name so you know who it is.';
  if (name.length > 60) return 'Use 60 characters or fewer.';
  return /[<>@/\\:]/.test(name) || webAddress.test(name) ? 'Enter just a name.' : '';
}

export function noteProblem(note: string) {
  return webAddress.test(note.replace(/\p{Cf}/gu, '').normalize('NFKC'))
    ? 'Leave links out of your note. The event’s link is already in the email.'
    : '';
}
