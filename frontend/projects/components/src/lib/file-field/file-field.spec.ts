import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormField } from '../form-field/form-field';
import { FileField } from './file-field';

// jsdom has no DataTransfer, so the test stands in for the browser's file list.
function choose(input: HTMLInputElement, names: string[]) {
  let files = names.map((name) => new File(['x'], name));
  Object.defineProperty(input, 'files', { configurable: true, get: () => files });
  Object.defineProperty(input, 'value', { configurable: true, set: () => (files = []) });
  input.dispatchEvent(new Event('change'));
}

it('renders a single-file picker with no extra attributes', async () => {
  const f = TestBed.createComponent(FileField);
  await f.whenStable();
  const input = (f.nativeElement as HTMLElement).querySelector<HTMLInputElement>(
    'input[type=file]',
  )!;
  expect(input.multiple).toBe(false);
  expect(input.disabled).toBe(false);
  expect(input.hasAttribute('accept')).toBe(false);
  expect(input.hasAttribute('aria-describedby')).toBe(false);
});

it('emits the chosen files and clears so the same file can be chosen again', async () => {
  const f = TestBed.createComponent(FileField);
  f.componentRef.setInput('multiple', true);
  f.componentRef.setInput('accept', '.ics,.json');
  f.componentRef.setInput('label', 'Calendar files');
  await f.whenStable();
  const input = (f.nativeElement as HTMLElement).querySelector<HTMLInputElement>('input')!;
  const selected = vi.fn();
  f.componentInstance.selected.subscribe(selected);
  expect(input.multiple).toBe(true);
  expect(input.accept).toBe('.ics,.json');
  expect(input.getAttribute('aria-label')).toBe('Calendar files');
  choose(input, ['a.ics', 'b.json']);
  expect(selected.mock.calls[0][0].map((file: File) => file.name)).toEqual(['a.ics', 'b.json']);
  expect(input.files).toHaveLength(0);
  input.dispatchEvent(new Event('change'));
  expect(selected).toHaveBeenCalledOnce();
});

@Component({
  imports: [FormField, FileField],
  template: `<og-form-field label="Calendar files" help="Up to 8 files" [error]="error()"
    ><og-file-field describedBy="file-info" [disabled]="true"
  /></og-form-field>`,
})
class Host {
  readonly error = signal('');
}

it('takes its name, description and error from the form field', async () => {
  const f = TestBed.createComponent(Host);
  await f.whenStable();
  const host: HTMLElement = f.nativeElement;
  const input = host.querySelector<HTMLInputElement>('input')!;
  expect(host.querySelector('label')!.htmlFor).toBe(input.id);
  expect(input.disabled).toBe(true);
  expect(input.getAttribute('aria-describedby')).toBe(input.id + '-help file-info');
  expect(input.hasAttribute('aria-invalid')).toBe(false);
  f.componentInstance.error.set('Choose a calendar file');
  await f.whenStable();
  expect(input.getAttribute('aria-describedby')).toBe(
    `${input.id}-help ${input.id}-error file-info`,
  );
  expect(input.getAttribute('aria-invalid')).toBe('true');
});
