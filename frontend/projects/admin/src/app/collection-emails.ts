import { Component, computed, inject, input, model, output, resource } from '@angular/core';
import {
  Alert,
  Button,
  FormField,
  Icon,
  RadioGroup,
  Switch,
  Textarea,
  TextField,
} from '@oggio/components';
import type { Problems } from './collection-words';
import { CollectionsApi, type CollectionEmails } from './collections-api';
import { scoreTime } from './score-time';

const number = new Intl.NumberFormat('en-CA');

/** The Email updates tab: whether families can sign up, how often updates go and the next one (L2-339). */
@Component({
  selector: 'og-collection-emails',
  imports: [Alert, Button, FormField, Icon, RadioGroup, Switch, Textarea, TextField],
  styleUrl: './collection-emails.scss',
  template: `
    @let choices = emails();
    @if (!ready()) {
      <p class="banner warning" role="status">
        <og-icon name="alert-triangle" /><span
          ><strong>Email updates can’t go out yet</strong> Oggio’s email delivery, sender and postal
          address need setting up on the server first. Until then the page shows no signup
          box.</span
        >
      </p>
    }
    <div class="switch-row">
      <og-switch
        label="Let families sign up for updates"
        describedby="emails-hint"
        [checked]="choices.on"
        (checkedChange)="set({ on: $event })"
        [disabled]="!ready()"
      />
      <small id="emails-hint"
        >Shows a signup box on the page and sends an HTML email to everyone on the list.</small
      >
    </div>
    @if (!choices.on) {
      <p class="banner">
        <og-icon name="lock" /><span>{{ kept() }}</span>
      </p>
    } @else {
      @if (summary.error()) {
        <og-alert tone="danger"
          >Couldn’t load the email updates. Try again.
          <og-button actions variant="link" (activated)="summary.reload()"
            >Try again</og-button
          ></og-alert
        >
      } @else {
        <dl [attr.aria-busy]="!facts() || null">
          @for (fact of shown(); track fact.name) {
            <div>
              <dt>{{ fact.name }}</dt>
              <dd>
                <strong>{{ fact.value }}</strong>
                @if (fact.more) {
                  <small>{{ fact.more }}</small>
                }
              </dd>
            </div>
          }
        </dl>
      }
      <og-radio-group
        label="Send"
        boxed="column"
        [options]="cadences()"
        [value]="choices.every"
        (valueChange)="every($event)"
      />
      <section class="next" aria-labelledby="next-title">
        <div class="head">
          <h2 id="next-title">Next email</h2>
          <og-button
            variant="secondary"
            size="sm"
            [disabled]="!ready() || !facts()?.new || unsaved()"
            [loading]="testing()"
            (activated)="test.emit()"
            ><og-icon name="send" />{{ testing() ? 'Sending…' : 'Send me a test' }}</og-button
          >
        </div>
        @if (ready() && unsaved()) {
          <p class="note">Save your changes to send a test of them.</p>
        }
        @if (facts(); as now) {
          @if (now.new) {
            <p class="subject">
              <small>Subject</small><strong>{{ subject() }}</strong>
            </p>
            <ol aria-label="Events in the next email">
              @for (event of now.events; track event.id) {
                <li>
                  <img [src]="event.photo" alt="" loading="lazy" />
                  <span class="words">
                    <strong>{{ event.title }}</strong>
                    <small
                      >{{ event.day }} · {{ event.venue
                      }}{{ event.activity ? ' · ' + event.activity : '' }}</small
                    >
                  </span>
                </li>
              }
            </ol>
            @if (now.new > now.events.length) {
              <p class="note">
                The first {{ now.events.length }} of {{ now.new }} go in the email.
              </p>
            }
          } @else {
            <p class="note">Nothing new to send yet. Saved events show here.</p>
          }
        }
        <og-form-field
          data-field="headline"
          label="Headline"
          [optional]="true"
          [counter]="choices.headline.length + ' / 80'"
          [error]="problems().headline ?? ''"
        >
          <og-text-field
            [value]="choices.headline"
            (valueChange)="set({ headline: $event })"
            [maxLength]="80"
            [placeholder]="subject()"
            autocomplete="off"
          />
        </og-form-field>
        <og-form-field
          data-field="mailIntro"
          label="Intro"
          [optional]="true"
          help="Used for the next email only, then cleared."
          [counter]="choices.intro.length + ' / 300'"
          [error]="problems().mailIntro ?? ''"
        >
          <og-textarea
            [value]="choices.intro"
            (valueChange)="set({ intro: $event })"
            [maxLength]="300"
            [rows]="3"
            [placeholder]="tagline()"
          />
        </og-form-field>
      </section>
      <p class="small-print">
        Every email has a one-click unsubscribe and only goes to confirmed addresses.
      </p>
    }
  `,
})
export class CollectionEmailsTab {
  private readonly api = inject(CollectionsApi);
  /** The collection, and the version whose events the next email would list. */
  readonly id = input.required<string>();
  readonly version = input.required<number>();
  readonly name = input.required<string>();
  readonly tagline = input.required<string>();
  /** False until the server can send. */
  readonly ready = input.required<boolean>();
  /** A test is of what is saved, so it waits while changes are not. */
  readonly unsaved = input.required<boolean>();
  readonly testing = input.required<boolean>();
  readonly test = output();
  readonly problems = input.required<Problems>();
  readonly emails = model.required<CollectionEmails>();
  /** The fields that changed, so that what was wrong with them goes. */
  readonly edited = output<string[]>();

  protected readonly summary = resource({
    params: () => ({ id: this.id(), version: this.version() }),
    loader: ({ params }) => this.api.email(params.id),
  });
  protected readonly facts = computed(() =>
    this.summary.hasValue() ? this.summary.value() : undefined,
  );
  protected readonly cadences = computed(() =>
    [
      { value: 'added', label: 'When events are added', hint: 'At most once a day' },
      { value: 'weekly', label: 'Weekly', hint: 'Thursdays at 17:00' },
      { value: 'monthly', label: 'Monthly', hint: 'First Monday, 08:00' },
    ].map((choice) => ({ ...choice, disabled: !this.ready() })),
  );
  /** Counts and dates only. No email is tracked, so nothing says who read one (criterion 3). */
  protected readonly shown = computed(() => {
    const facts = this.facts();
    const every = this.emails().every;
    const day = (at: string) => scoreTime(at).split(',')[0];
    return [
      {
        name: 'Subscribers',
        value: facts ? number.format(facts.subscribers) : '…',
        more: !facts
          ? ''
          : !facts.subscribers
            ? 'None yet'
            : facts.thisWeek
              ? `+${number.format(facts.thisWeek)} this week`
              : '',
      },
      {
        name: 'Last sent',
        value: !facts ? '…' : facts.lastSent ? day(facts.lastSent) : 'Never',
        more: '',
      },
      {
        name: 'Next',
        value: every === 'added' ? 'When events are added' : facts ? scoreTime(facts[every]) : '…',
        more: '',
      },
    ];
  });
  protected readonly subject = computed(
    () => `${this.facts()?.new ?? 0} new in ${this.name().trim() || 'this collection'}`,
  );
  protected readonly kept = computed(() => {
    const count = this.facts()?.subscribers ?? 0;
    const stay = !count
      ? ''
      : count === 1
        ? 'The 1 subscriber stays on the list. '
        : `The ${number.format(count)} subscribers stay on the list. `;
    return (
      stay +
      'Once you publish, the page loses its signup box and nothing is sent until you turn updates back on.'
    );
  });

  protected every(value: string) {
    this.set({ every: value as CollectionEmails['every'] });
  }
  protected set(change: Partial<CollectionEmails>) {
    this.emails.update((emails) => ({ ...emails, ...change }));
    this.edited.emit(Object.keys(change).map((field) => (field === 'intro' ? 'mailIntro' : field)));
  }
}
