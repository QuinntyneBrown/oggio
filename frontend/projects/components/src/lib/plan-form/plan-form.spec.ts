// Acceptance Test
// Traces to: L2-025
// Description: Require a plan name and keep a single person and weekday selected.
import { TestBed } from '@angular/core/testing';
import { PlanForm } from './plan-form';

it('keeps one person and one weekday selected and prevents blank submissions', async () => {
  const fixture = TestBed.createComponent(PlanForm);
  fixture.componentRef.setInput('value', {
    id: '',
    name: ' ',
    day: 'Saturday',
    start: '10:00',
    end: '11:00',
    who: 'Maya',
    where: '',
  });
  fixture.componentRef.setInput('names', ['Maya', 'Leo']);
  await fixture.whenStable();
  const form: HTMLFormElement = fixture.nativeElement.querySelector('form');
  const selected = () =>
    [...form.querySelectorAll<HTMLInputElement>(':checked')].map((input) => input.value);
  expect(selected()).toEqual(['Maya', 'Saturday']);
  expect(form.querySelector<HTMLButtonElement>('button[type="submit"]')!.disabled).toBe(true);
  form.querySelector<HTMLInputElement>('[value="Leo"]')!.click();
  form.querySelector<HTMLInputElement>('[aria-label="Tuesday"]')!.click();
  const name = form.querySelector<HTMLInputElement>('.input')!;
  name.value = 'Swimming';
  name.dispatchEvent(new Event('input'));
  await fixture.whenStable();
  expect(selected()).toEqual(['Leo', 'Tuesday']);
  expect(fixture.componentInstance.value()).toMatchObject({
    name: 'Swimming',
    day: 'Tuesday',
    who: 'Leo',
  });
  expect(form.querySelector<HTMLButtonElement>('button[type="submit"]')!.disabled).toBe(false);
});
