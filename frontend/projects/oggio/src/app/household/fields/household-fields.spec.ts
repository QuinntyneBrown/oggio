// Acceptance Test
// Traces to: L2-012, L2-014, L2-015, L2-016, L2-020, L2-023, L2-065, L2-224, L2-229, L2-230
// Description: Reopen saved answers, edit a whole group and keep the other answers private.
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { FAMILY, type Household, type Step } from '@oggio/api';
import { HouseholdFields, type EditGroup } from './household-fields';

function step(key: string, ...values: string[]): Step {
  return { key, values, kind: 'name', question: key, optional: false, options: null, percent: 100 };
}

const saved: Household = {
  next: null,
  steps: [
    step('name', 'Maya'),
    step('home', 'Me, a partner and kids'),
    step('partner-name', 'Luca'),
    step('partner-age', '38'),
    step('partner-interests', 'Cooking', 'Discontinued'),
    step('child1-name', 'Leo'),
    step('child1-age', '8'),
    step('child1-interests', 'Lego'),
    step('child2-name', 'Ada'),
    step('child2-age', '5'),
    step('child2-interests'),
    step('location', '43.65', '-79.38', 'America/Toronto'),
    step('faith', 'Catholic'),
    step('cars', 'One'),
    step('travel', '25'),
  ],
};

function render(group: EditGroup, household: Household = saved, shortcut = '') {
  const previewLocation = vi.fn(async () => 'Toronto');
  TestBed.configureTestingModule({
    providers: [provideRouter([]), { provide: FAMILY, useValue: { previewLocation } }],
  });
  const fixture = TestBed.createComponent(HouseholdFields);
  fixture.componentRef.setInput('group', group);
  fixture.componentRef.setInput('household', household);
  if (shortcut) fixture.componentRef.setInput('shortcut', shortcut);
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  const field = (selector: string) => element.querySelector<HTMLInputElement>(selector)!;
  function enter(selector: string, value: string) {
    const input = field(selector);
    input.value = value;
    input.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
  }
  function press(text: string) {
    const button = Array.from(element.querySelectorAll('button')).find(
      (button) => button.textContent?.trim() === text || button.getAttribute('aria-label') === text,
    )!;
    button.click();
    fixture.detectChanges();
  }
  return {
    fixture,
    field,
    element,
    enter,
    press,
    fields: fixture.componentInstance,
    previewLocation,
  };
}

afterEach(() => vi.unstubAllGlobals());

it('keeps about answers together and trims the name without editing the source', () => {
  const { fields, enter } = render('about');
  expect(fields.answer()).toEqual({ name: 'Maya', home: 'family' });
  enter('input[type=text]', '  ');
  expect(fields.valid()).toBe(false);
  enter('input[type=text]', '  June  ');
  expect(fields.answer()).toEqual({ name: 'June', home: 'family' });
  expect(saved.steps[0].values).toEqual(['Maya']);
});

it('retains retired interests until removed and permits no interests', () => {
  const { fields, press, enter } = render('partner');
  expect(fields.answer()).toEqual({
    name: 'Luca',
    age: 38,
    interests: ['Cooking', 'Discontinued'],
  });
  press('Discontinued');
  press('Cooking');
  enter('[inputmode=numeric]', '121');
  expect(fields.valid()).toBe(false);
  enter('[inputmode=numeric]', '120');
  expect(fields.valid()).toBe(true);
  expect(fields.answer()).toEqual({ name: 'Luca', age: 120, interests: [] });
});

it('starts a new partner at 18 and a new child at zero', () => {
  const { fields, fixture, press, enter } = render('partner', { next: 'partner', steps: [] });
  enter('input[enterkeyhint=next]', 'Sam');
  expect(fields.valid()).toBe(false);
  press('One year older');
  expect(fields.answer()).toEqual({ name: 'Sam', age: 18, interests: [] });
  fixture.componentRef.setInput('group', 'children');
  fixture.detectChanges();
  enter('input[enterkeyhint=next]', 'Bea');
  expect(fields.valid()).toBe(true);
  expect(fields.answer()).toEqual({ children: [{ name: 'Bea', age: 0, interests: [] }] });
});

it('opens a rejected child and preserves the other child when corrected', () => {
  const { fields, fixture, enter, field } = render('children');
  fixture.componentRef.setInput('errors', { 'children[0].age': ['Enter an age from 0 to 17.'] });
  fixture.detectChanges();
  expect(field('[inputmode=numeric]').value).toBe('8');
  expect(field('[inputmode=numeric]').getAttribute('aria-invalid')).toBe('true');
  enter('[inputmode=numeric]', '9');
  expect(fields.errors()).toEqual({});
  expect(fields.answer()).toEqual({
    children: [
      { name: 'Leo', age: 9, interests: ['Lego'] },
      { name: 'Ada', age: 5, interests: [] },
    ],
  });
});

it('edits one name without changing siblings, ages or interests', () => {
  const { fields, fixture, enter } = render('child-name');
  fixture.componentRef.setInput('childIndex', 2);
  fixture.detectChanges();
  enter('input[type=text]', 'Ana');
  expect(fields.answer()).toEqual({
    children: [
      { name: 'Leo', age: 8, interests: ['Lego'] },
      { name: 'Ana', age: 5, interests: [] },
    ],
  });
});

it('keeps the correct name and error together after removing an earlier sibling', () => {
  const { fixture, field, fields, press, enter } = render('children');
  const error = ['Enter just a first name.'];
  fixture.componentRef.setInput('errors', { 'children[1].name': error });
  fixture.detectChanges();
  field('button[aria-expanded=false]').click();
  fixture.detectChanges();
  press('Remove Leo');
  expect(field('input[enterkeyhint=next]').value).toBe('Ada');
  expect(fields.errors()).toEqual({ 'children[0].name': error });
  expect(field('input[enterkeyhint=next]').getAttribute('aria-invalid')).toBe('true');
  expect(fields.valid()).toBe(false);
  enter('input[enterkeyhint=next]', 'Ann');
  expect(fields.valid()).toBe(true);
  expect(fields.answer()).toEqual({
    children: [{ name: 'Ann', age: 5, interests: [], previousIndex: 2 }],
  });
});

it('distinguishes a new child from a rename when a saved child leaves in the same edit', () => {
  const { fields, press, enter } = render('children');
  press('Remove Ada');
  const leo = { name: 'Leo', age: 8, interests: ['Lego'] };
  expect(fields.answer()).toEqual({ children: [leo] });
  press('Add another child');
  enter('input[enterkeyhint=next]', 'Emil');
  expect(fields.answer()).toEqual({
    children: [
      { ...leo, previousIndex: 1 },
      { name: 'Emil', age: 0, interests: [], previousIndex: 0 },
    ],
  });
});

it('appends a new child without extra identifiers when no saved child left', () => {
  const { fields, press, enter } = render('children');
  press('Add another child');
  enter('input[enterkeyhint=next]', 'Emil');
  expect(fields.answer()).toEqual({
    children: [
      { name: 'Leo', age: 8, interests: ['Lego'] },
      { name: 'Ada', age: 5, interests: [] },
      { name: 'Emil', age: 0, interests: [] },
    ],
  });
});

it('opens and focuses each new child, stopping at ten', async () => {
  const { fixture, fields, field, press, enter, element } = render('children');
  for (let i = 3; i <= 10; i++) {
    press('Add another child');
    await fixture.whenStable();
    expect(document.activeElement).toBe(field('input[enterkeyhint=next]'));
    expect(fields.valid()).toBe(false);
    enter('input[enterkeyhint=next]', 'New');
  }
  expect(fields.valid()).toBe(true);
  expect(field('og-add-button button').disabled).toBe(true);
  expect(element.querySelectorAll('[aria-expanded]')).toHaveLength(10);
  expect(element.textContent).toContain('You can add up to 10 children.');
});

it.each([
  ['age-1', 'Leo', 'input[inputmode=numeric]'],
  ['interests-2', 'Ada', 'og-chip-group button'],
  ['add', '', 'input[enterkeyhint=next]'],
])(
  'opens and focuses the requested child field for shortcut %s',
  async (shortcut, name, selector) => {
    const { fixture, field, fields } = render('children', saved, shortcut);
    await fixture.whenStable();
    expect(field('input[enterkeyhint=next]').value).toBe(name);
    expect(document.activeElement).toBe(field(selector));
    expect(fields.valid()).toBe(shortcut !== 'add');
  },
);

it('saves a cleared faith as null and allows choosing another', () => {
  const { field, fixture, fields } = render('faith');
  field('input[value=Catholic]').click();
  fixture.detectChanges();
  expect(fields.valid()).toBe(true);
  expect(fields.answer()).toEqual({ faith: null });
  field('input[value=Jewish]').click();
  fixture.detectChanges();
  expect(fields.answer()).toEqual({ faith: 'Jewish' });
});

it('keeps a saved location without resending coordinates or a previous address', () => {
  const { fields, enter, field } = render('location');
  expect(fields.valid()).toBe(true);
  expect(field('input').placeholder).toBe('Saved location');
  expect(fields.answer()).toEqual({});
  enter('input', ' M5V ');
  expect(fields.answer()).toEqual({ place: 'M5V' });
});

function deviceLookup() {
  const getCurrentPosition = vi.fn();
  vi.stubGlobal('navigator', { geolocation: { getCurrentPosition } });
  const location = render('location');
  location.press('Use my location');
  return {
    ...location,
    reply: () =>
      getCurrentPosition.mock.calls[0][0]({ coords: { latitude: 43.65432, longitude: -79.38321 } }),
  };
}

it('rounds once before both preview and save, and forgets the point when typing', async () => {
  const { fixture, fields, field, previewLocation, reply, enter } = deviceLookup();
  expect(fields.valid()).toBe(false);
  expect(field('button').disabled).toBe(true);
  reply();
  await vi.waitFor(() => expect(fields.locating()).toBe(false));
  fixture.detectChanges();
  const point = ['43.65', '-79.38', Intl.DateTimeFormat().resolvedOptions().timeZone];
  expect(previewLocation).toHaveBeenCalledWith(point);
  expect(fields.answer()).toEqual({ point });
  enter('input', 'Ottawa');
  expect(fields.answer()).toEqual({ place: 'Ottawa' });
});

it('ignores device replies that arrive after leaving the group', async () => {
  const { fixture, reply, previewLocation } = deviceLookup();
  fixture.destroy();
  reply();
  await Promise.resolve();
  expect(previewLocation).not.toHaveBeenCalled();
});

it('reuses the travel limit and recalculates reach when switching modes', () => {
  const { fields, field, fixture, element } = render('driving');
  expect(fields.answer()).toEqual({ cars: 1, minutes: 25 });
  expect(element.textContent).toContain('About 10 km each way.');
  field('input[type=radio]').click();
  fixture.detectChanges();
  expect(fields.answer()).toEqual({ cars: 0, minutes: 25 });
  expect(element.textContent).toContain('Home · ~1 km reach');
});
