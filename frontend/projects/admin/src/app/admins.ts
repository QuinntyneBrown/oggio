import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  resource,
  signal,
  viewChild,
} from '@angular/core';
import { FormField as BindField, email, form, maxLength } from '@angular/forms/signals';
import {
  Alert,
  Avatar,
  Button,
  Dialog,
  FormField,
  Icon,
  PageHeading,
  RadioGroup,
  TextField,
} from '@oggio/components';
import { Action, AdminApi } from './admin-api';
import { Feedback } from './feedback';
import { LoadState } from './load-state';
import type { Admin } from './models';

@Component({
  selector: 'og-admins',
  imports: [
    Alert,
    Avatar,
    Button,
    Dialog,
    FormField,
    Icon,
    PageHeading,
    RadioGroup,
    TextField,
    BindField,
    Feedback,
    LoadState,
  ],
  templateUrl: './admins.html',
  styleUrl: './admins.scss',
})
export class Admins {
  private readonly api = inject(AdminApi);
  private readonly injector = inject(Injector);
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');
  private readonly feedback = viewChild.required(Feedback);
  protected readonly session = this.api.session;
  protected readonly owner = computed(() => this.session()?.me?.role === 'Owner');
  protected readonly roster = resource({ loader: () => this.api.admins() });
  protected readonly members = computed(() => (this.roster.hasValue() ? this.roster.value() : []));
  protected readonly inviting = signal(false);
  protected readonly removing = signal<Admin | null>(null);
  protected readonly task = new Action();
  protected readonly roles = [
    {
      value: 'Editor',
      label: 'Editor',
      hint: 'Manages event images and picks the home page event.',
    },
    {
      value: 'Owner',
      label: 'Owner',
      hint: 'Everything an editor can do, plus inviting and removing admins.',
    },
  ];
  private readonly draft = signal({ email: '', role: 'Editor' });
  protected readonly fields = form(this.draft, (s) => {
    email(s.email);
    maxLength(s.email, 254);
  });
  protected readonly canInvite = computed(
    () => !!this.draft().email.trim() && this.fields().valid() && !this.emailError(),
  );
  protected readonly emailError = computed(() => {
    const value = this.draft().email.trim().toLowerCase();
    if (value && this.members().some((member) => member.email.toLowerCase() === value))
      return value + ' is already an admin.';
    return this.fields.email().touched() && this.fields.email().invalid()
      ? 'Enter a valid email address.'
      : '';
  });
  protected start() {
    this.task.error.set('');
    this.fields().reset({ email: '', role: 'Editor' });
    this.inviting.set(true);
  }
  protected requestRemoval(member: Admin) {
    this.task.error.set('');
    this.removing.set(member);
  }
  protected invite() {
    if (!this.canInvite()) return;
    const { email, role } = this.draft();
    return this.task.run(async () => {
      this.roster.set(await this.api.invite(email.trim(), role === 'Owner' ? 'Owner' : 'Editor'));
      this.inviting.set(false);
      this.feedback().show(
        this.session()?.emailInvites
          ? 'Invite sent. They can sign in with Google once they accept.'
          : 'Access granted. Share the sign-in link with them.',
      );
    });
  }
  protected resend(member: Admin) {
    return this.task.run(async () => {
      this.roster.set(await this.api.resend(member.id));
      this.feedback().show('Invite sent again.');
    });
  }
  protected revoke(member: Admin) {
    return this.task.run(async () => {
      this.roster.set(await this.api.revoke(member.id));
      this.removing.set(null);
      // The button that was used went with the row.
      afterNextRender(() => this.title().nativeElement.focus({ preventScroll: true }), {
        injector: this.injector,
      });
      this.feedback().show(
        member.pending ? 'Invitation cancelled.' : member.name + ' can no longer sign in.',
      );
    });
  }
  protected async copy() {
    const link = 'https://admin.oggio.ca/sign-in';
    try {
      await navigator.clipboard.writeText(link);
      this.feedback().show('Sign-in link copied.');
    } catch {
      this.feedback().error('Share this sign-in link with them — ' + link);
    }
  }
}
