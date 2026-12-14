# Oggio User Journeys

Journeys are ordered by value to families. Completion is measured against the detailed requirements in [L2](specs/L2.md), which combine the Magic Patterns design with the decisions recorded there. Effort is the total estimate for each journey, in days, including work already done.

| Journey | Description | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [See today's picks](../README.md#reviewing-today) | Find one or two verified outings that suit your family today, in a lead card and a second pick. | L2-032–L2-034, L2-037, L2-044, L2-045, L2-047, L2-050, L2-051 | 100% | 12 |
| [Picks adjust](test-plans/picks-adjust.md) | Get outings that leave time for weekly plans, round-trip travel and a buffer around each plan. | L2-044, L2-049 | 100% | 3 |
| [Go to the event](test-plans/go-to-the-event.md) | Open the original listing to confirm details before leaving. | L2-039, L2-061 | 100% | 0.5 |
| [See why it fits](test-plans/see-why-it-fits.md) | See who each outing suits, how long the trip takes and which plan it follows. | L2-048 | 100% | 1.5 |
| [Nothing today](test-plans/nothing-today.md) | Know when nothing nearby fits, with the real number checked and tomorrow's pick. | L2-035 | 100% | 1.5 |
| [Week ahead](test-plans/week-ahead.md) | Plan the next seven days with a confidence meter and plan tags. | L2-040, L2-041, L2-043 | 100% | 3 |
| [Change an answer](test-plans/change-an-answer.md) | Review every answer on the Household screen and change any of them. | L2-064, L2-065 | 100% | 3 |
| [Add children](test-plans/household-setup.md#about-you-partner-and-children) | Enter each child’s first name, age and interests, one question at a time, for up to 10 children. | L2-014–L2-016 | 100% | 2.5 |
| [Location](test-plans/household-setup.md#faith-location-and-travel) | Enter a city or postal code, or share approximate location, and see where Oggio found you. | L2-019–L2-021 | 100% | 3 |
| [Leave and resume](test-plans/household-setup.md#start-leave-and-resume) | Return to a welcome-back screen and carry on from the saved question. | L2-002, L2-006, L2-008 | 100% | 2.5 |
| [Regular plans](test-plans/weekly-plans.md) | Add weekly plans during setup or finish without any. | L2-030 | 100% | 1 |
| [Travel limit](test-plans/household-setup.md#faith-location-and-travel) | Set car availability and the furthest you’ll travel, from 5 to 60 minutes. | L2-022–L2-024 | 100% | 2 |
| [Add a plan](test-plans/weekly-plans.md) | Add a weekly plan after setup, including who goes and where. | L2-025–L2-027, L2-029, L2-031 | 100% | 2.5 |
| [Check confidence](test-plans/check-confidence.md) | See which days are verified, likely or an early look, and why. | L2-043, L2-050, L2-053 | 100% | 1.5 |
| [Change a plan](test-plans/weekly-plans.md) | Update a weekly plan’s details and see picks follow. | L2-025, L2-026, L2-029 | 100% | 1 |
| [Delete everything](test-plans/household-setup.md#review-privacy-and-delete-everything) | Confirm, then erase your household’s answers, location, plans and drafts. | L2-004, L2-070, L2-071 | 100% | 2 |
| [Add a partner](test-plans/household-setup.md#about-you-partner-and-children) | Enter your partner’s first name, age and interests, one question at a time. | L2-005, L2-012, L2-014, L2-015 | 100% | 1 |
| [Remove a plan](test-plans/weekly-plans.md) | Confirm removing a weekly plan, with Undo. | L2-028 | 100% | 1.5 |
| [Month ahead](test-plans/month-ahead.md) | Preview thirty days on a calendar and open any day. | L2-042 | 100% | 2 |
| [Go back](test-plans/household-setup.md#start-leave-and-resume) | Revisit an earlier question and change your answer. | L2-007, L2-009 | 100% | 1.5 |
| [Start](test-plans/household-setup.md#start-leave-and-resume) | Read what Oggio does and begin without creating an account. | L2-001 | 100% | 2.5 |
| [Start over](test-plans/household-setup.md#start-leave-and-resume) | Discard an unfinished setup and begin again. | L2-003 | 100% | 0.5 |
| [Keep a draft](test-plans/household-setup.md#start-leave-and-resume) | Reload the current question without losing an unfinished answer. | L2-008 | 100% | 0.5 |
| [Finish](test-plans/weekly-plans.md) | Complete setup and land on Today with a welcome message. | L2-030, L2-038 | 100% | 1 |
| [Try again](test-plans/household-setup.md#start-leave-and-resume) | Retry a failed request without starting over. | L2-010, L2-037, L2-077 | 100% | 1 |
| [Review privacy](test-plans/household-setup.md#review-privacy-and-delete-everything) | Check what Oggio stores and who can see it. | L2-066, L2-072 | 100% | 0.5 |
| [About you](test-plans/household-setup.md#about-you-partner-and-children) | Enter your first name and who’s at home. | L2-012, L2-013 | 100% | 1 |
| [Faith](test-plans/household-setup.md#faith-location-and-travel) | Choose a faith from a list or skip it, and get picks that respect it. | L2-017, L2-018, L2-046 | 100% | 2 |
| [Rephrase on this device](test-plans/rephrase-on-this-device.md) | Request different wording without sending family details off your device. | L2-073, L2-074 | 100% | 1.5 |

Cross-cutting work is outside these journeys and has its own requirements:
- brand and dark theme: L2-078–L2-081, L2-109
- layouts by screen size: L2-082–L2-085
- accessibility: L2-086–L2-089
- security: L2-090–L2-096
- performance: L2-097–L2-100
- test traceability: L2-106
