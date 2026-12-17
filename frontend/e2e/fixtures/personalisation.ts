import type { Personalisation } from '@oggio/api';

const activity = (id: Personalisation['activities'][number]['id'], label: string) => ({
  id,
  label,
});

/** What a household reads before it changes anything on Personalisation. */
export const freshChoices: Personalisation = {
  mode: 'mix',
  level: {},
  only: [],
  priceMax: null,
  timesOfDay: ['morning', 'afternoon', 'evening'],
  setting: 'any',
  discovery: 'balanced',
  mutedOrganisers: [],
  hidden: [],
  travel: 25,
  canUndo: false,
  activities: [
    activity('films', 'Films'),
    activity('nature', 'Nature'),
    activity('animals', 'Animals'),
    activity('arts', 'Arts & crafts'),
    activity('books', 'Books & stories'),
    activity('museums', 'Museums'),
    activity('music', 'Music & dance'),
    activity('theatre', 'Theatre'),
    activity('sport', 'Sport'),
    activity('swimming', 'Swimming'),
    activity('festivals', 'Festivals'),
  ],
};

/** The choices behind the default Household mock: two loves and one hidden event. */
export const mayasChoices: Personalisation = {
  ...freshChoices,
  level: { nature: 'love', animals: 'love', films: 'like' },
  hidden: [
    {
      id: 'e1',
      title: 'Swim',
      reason: 'once',
      detail: 'Just this one',
      at: '2026-06-12T10:00:00Z',
    },
  ],
};
