import type { Page } from '@playwright/test';

export const storyId = 'ab12'.repeat(16);
export const story = {
  kind: 'event',
  id: storyId,
  title: 'Animal tales storytime',
  when: 'Sat 13 June · 11:00 AM – 11:45 AM',
  where: 'Rockcliffe Park branch, Ottawa Public Library',
  factLabel: 'Cost',
  fact: 'Free',
  image: '/images/charlie-brown-christmas.jpg' as string | null,
  hasLink: true,
};
export const film = {
  ...story,
  kind: 'film',
  id: '24',
  title: 'The Lighthouse Fox',
  when: 'In theatres from Sat 11 July',
  where: 'Theatres near you',
  factLabel: 'Film',
  fact: 'PG · 1h 34m',
  image: null,
  hasLink: false,
};

interface Relative {
  member: string;
  name: string;
  age: number | null;
  id: string | null;
  email: string | null;
  stopped: boolean;
}
interface Person {
  id: string;
  name: string;
  email: string;
  stopped: boolean;
}

/** The share API in memory. `answer` is what the next send gets back in place of 202. */
export async function shareApi(page: Page, { available = true } = {}) {
  const relative = (member: string, name: string, age: number | null, email: string | null) => ({
    member,
    name,
    age,
    id: email && member + '-id',
    email,
    stopped: false,
  });
  const api = {
    event: story as typeof story | { status: number; detail: string },
    sender: 'Maya',
    family: [
      relative('partner', 'Luca', 38, 'luca@example.test'),
      relative('child1', 'Leo', 8, null),
      relative('child2', 'Ada', 5, null),
    ] as Relative[],
    people: [
      { id: 'rosa-id', name: 'Nonna Rosa', email: 'rosa@example.test', stopped: false },
      { id: 'priya-id', name: 'Priya', email: 'priya@example.test', stopped: false },
    ] as Person[],
    sends: [] as { key: string; body: Record<string, unknown> }[],
    answer: undefined as { status: number; json?: unknown } | undefined,
    wait: Promise.resolve() as Promise<unknown>,
    asked: 0,
  };
  const refuse = (errors: Record<string, string[]>) => ({ status: 400, json: { errors } });
  await page.route(/\/api\/share(\/|$)/, async (route) => {
    const request = route.request();
    const path = new URL(request.url()).pathname.slice('/api/share'.length);
    const method = request.method();
    if (method === 'GET' && !path) {
      api.asked++;
      return route.fulfill({ json: { available } });
    }
    if (method === 'GET' && path === '/people')
      return route.fulfill({
        json: { family: api.family, people: api.people, sender: api.sender },
      });
    if (method === 'GET')
      return 'status' in api.event
        ? route.fulfill({ status: api.event.status, json: { detail: api.event.detail } })
        : route.fulfill({ json: api.event });
    if (method === 'POST' && !path) {
      api.sends.push({ key: request.headers()['idempotency-key'], body: request.postDataJSON() });
      await api.wait;
      return route.fulfill(api.answer ?? { status: 202 });
    }
    const id = path.split('/').at(-1)!;
    if (method === 'DELETE') {
      api.people = api.people.filter((x) => x.id !== id);
      return route.fulfill({ status: 204 });
    }
    const { name, email } = request.postDataJSON() as { name?: string; email: string };
    if (path.startsWith('/family/')) {
      const member = api.family.find((x) => x.member === id)!;
      if (email.includes('refused'))
        return route.fulfill(refuse({ email: ['Check the email address'] }));
      Object.assign(member, { email: email || null, id: email ? id + '-id' : null });
      return route.fulfill({ json: member });
    }
    if (api.people.length >= 50 && method === 'POST')
      return route.fulfill(
        refuse({ email: ['You’ve saved 50 people. Remove one to add another.'] }),
      );
    const person = {
      id: method === 'POST' ? 'new-' + name : id,
      name: name!,
      email,
      stopped: false,
    };
    api.people = [...api.people.filter((x) => x.id !== id), person].sort((a, b) =>
      a.name.localeCompare(b.name),
    );
    return route.fulfill({ json: person });
  });
  return api;
}
