# Oggio design system

Extracted from [docs/mocks](../mocks/README.md) on 13 December 2026 and updated on 15 December 2026 for the Oggio score, the Today carousels and the Oggio Admin carousel components. Open [index.html](index.html) locally.

## Foundations

| Page | Covers |
|---|---|
| [Color](foundations/color.html) | Navy ink on pale lilac, a violet accent and one hot pink dot, in light and dark. |
| [Typography](foundations/typography.html) | Fredoka for the brand and headings, DM Sans for everything read. |
| [Spacing](foundations/spacing.html) | A 4px scale with half steps for tight pairs. |
| [Layout](foundations/layout.html) | One readable column, three shells and four breakpoints. |
| [Elevation](foundations/elevation.html) | Mostly flat paper: borders separate, shadows are for things that float. |
| [Shape](foundations/shape.html) | Round and soft: pill controls, generous cards, soft inputs. |
| [Motion](foundations/motion.html) | Short, soft ease-out; nothing moves that does not explain something. |
| [Iconography](foundations/iconography.html) | Outline icons on a 24-unit grid, drawn in the text colour. |
| [Theming](foundations/theming.html) | One set of roles, two themes, system preference respected. |
| [Responsive](foundations/responsive.html) | Mobile first: each breakpoint only adds. |
| [Accessibility](foundations/accessibility.html) | WCAG 2.2 AA is the floor, not a feature. |
| [Content](foundations/content.html) | Plain, warm and specific: one good thing, and why it suits you. |

## Components

| Component | Group | Variants | States | Source mocks |
|---|---|---|---|---|
| [Add to plans button](components/add-to-plans-button.html) | Actions | — | — | pages/today/default, pages/today/adding, pages/today/added |
| [Button](components/button.html) | Actions | Primary, Accent, Secondary, Ghost, Link, Danger, Quiet danger, Icon | Default, Hover, Focus, Active, Disabled, Loading | pages/welcome/default, pages/setup-about/submitting, pages/household/default |
| [Google button](components/google-button.html) | Actions | Google button | Default, Hover, Focus, Disabled | pages/sign-in/default, pages/sign-in/signing-in, pages/sign-up/default |
| [Link](components/link.html) | Actions | Inline, With icon | Default, Hover, Focus, Active, Visited | pages/today/default |
| [Menu](components/menu.html) | Actions | Item, Danger | Default, Hover, Focus, Active, Disabled | core set |
| [Age stepper](components/age-stepper.html) | Inputs | — | — | pages/setup-partner/default, pages/setup-partner/empty, pages/setup-partner/invalid |
| [Appearance switch](components/appearance-switch.html) | Inputs | Compact | Default, Hover, Focus | pages/household/default, pages/today/default, pages/setup-about/default |
| [Checkbox](components/checkbox.html) | Inputs | Single, Already checked, Invalid | Default, Hover, Focus, Active, Disabled, Checked, Indeterminate | core set |
| [Chip row](components/chip-row.html) | Inputs | Chip | Rest, Hover, Chosen | pages/today/default, pages/today/vibe, pages/today/no-match |
| [Date picker](components/date-picker.html) | Inputs | Day, Selected day, Date input, Invalid date | Default, Hover, Focus, Active, Disabled | pages/ahead/month, dialogs/plan-editor/default, dialogs/plan-editor/invalid |
| [Form field](components/form-field.html) | Inputs | With help, With error | Default, Hover, Focus, Active, Disabled, Read-only, Invalid | pages/setup-children/default, pages/setup-location/invalid, pages/setup-children/default |
| [Form layout](components/form-layout.html) | Inputs | Submit | Default, Hover, Focus, Active, Disabled, Submitting | dialogs/plan-editor/default, dialogs/plan-editor/invalid, pages/setup-about/error |
| [Radio group](components/radio-group.html) | Inputs | Radio, Already checked, Invalid | Default, Hover, Focus, Active, Disabled, Checked | pages/setup-about/default, pages/setup-children/default, pages/setup-driving/default |
| [Select](components/select.html) | Inputs | Select | Default, Hover, Focus, Active, Disabled, Invalid | core set |
| [Slider](components/slider.html) | Inputs | Slider | Default, Hover, Focus, Active, Disabled | pages/setup-driving/default, pages/setup-driving/walk |
| [Switch](components/switch.html) | Inputs | Off, Already on | Default, Hover, Focus, Active, Disabled, On | core set |
| [Text field](components/text-field.html) | Inputs | Empty, Filled, Required | Default, Hover, Focus, Active, Disabled, Read-only, Invalid | pages/setup-about/default, pages/setup-location/default, pages/setup-partner/invalid |
| [Textarea](components/textarea.html) | Inputs | Empty, Filled | Default, Hover, Focus, Active, Disabled, Read-only, Invalid | core set |
| [Bottom navigation](components/bottom-navigation.html) | Navigation | Item | Default, Hover, Focus, Active, Current | pages/today/default, pages/plans/default, pages/household/default |
| [Breadcrumb](components/breadcrumb.html) | Navigation | Crumb | Default, Hover, Focus, Active, Current | core set |
| [Footer](components/footer.html) | Navigation | Primary, Skip | Default, Hover, Focus, Active, Disabled, Busy | pages/setup-about/default, pages/setup-faith/default, pages/setup-location/submitting |
| [Pagination](components/pagination.html) | Navigation | Link, Button | Default, Hover, Focus, Active, Current, Disabled | core set |
| [Segmented control](components/segmented-control.html) | Navigation | Segment | Default, Hover, Focus, Active, Current | pages/ahead/default, pages/ahead/month |
| [Sidebar navigation](components/sidebar-navigation.html) | Navigation | Rail link, Nav link | Default, Hover, Focus, Active, Current | pages/today/default, pages/plans/default, pages/household/default |
| [Skip link](components/skip-link.html) | Navigation | Skip link | Default, Hover, Focus, Active | pages/today/default, pages/setup-about/default |
| [Stepper](components/stepper.html) | Navigation | Vertical, Horizontal | Upcoming, Current, Complete | pages/setup-about/default, pages/setup-children/default |
| [Tabs](components/tabs.html) | Navigation | Tab | Default, Hover, Focus, Active, Selected, Disabled | core set |
| [Top bar](components/top-bar.html) | Navigation | Nav link, Menu button, Brand | Default, Hover, Focus, Active, Current / expanded | pages/today/default, pages/plans/default, pages/household/default |
| [Top navigation](components/top-navigation.html) | Navigation | Pill | Rest, Hover, Current | pages/today/default, pages/today/signed-in, pages/plans/default |
| [Accordion](components/accordion.html) | Containers | Closed, Expanded | Default, Hover, Focus, Active | core set |
| [Card](components/card.html) | Containers | Interactive, Selected | Default, Hover | core set |
| [Container, grid and stack](components/container-grid-stack.html) | Containers | — | — | dialogs/plan-editor/default |
| [Dialog](components/dialog.html) | Containers | Confirm, Cancel, Close | Default, Hover, Focus, Active, Disabled, Busy | dialogs/plan-editor/default, dialogs/plan-editor/invalid, dialogs/remove-plan/default |
| [Divider](components/divider.html) | Containers | — | — | pages/setup-location/default, pages/setup-location/invalid |
| [Panel](components/panel.html) | Containers | — | — | pages/ahead/default, pages/household/default, pages/household-edit/default |
| [Tooltip](components/tooltip.html) | Containers | Names an icon button, Describes a button | Hidden, Visible | core set |
| [Alert](components/alert.html) | Data display | Dismiss, Action | Default, Focus | dialogs/plan-editor/failed, dialogs/plan-editor/invalid, pages/sign-in/cancelled |
| [Avatar](components/avatar.html) | Data display | — | — | core set |
| [Badge](components/badge.html) | Data display | — | — | core set |
| [Chip](components/chip.html) | Data display | Choice, Tile | Default, Hover, Focus, Selected, Disabled | dialogs/plan-editor/default, pages/setup-driving/default, pages/setup-children/default |
| [Description list](components/description-list.html) | Data display | — | — | core set |
| [Inline message](components/inline-message.html) | Data display | — | — | pages/plans/limit, pages/plans/loading, pages/setup-about/default |
| [List](components/list.html) | Data display | Interactive row | Default, Hover, Focus | core set |
| [Table](components/table.html) | Data display | Row, With actions | Default, Hover, Selected | core set |
| [Empty state](components/empty-state.html) | Feedback | — | — | pages/plans/empty, pages/ahead/empty, pages/today/empty |
| [Error page](components/error-page.html) | Feedback | — | — | pages/today/error, pages/ahead/error, pages/plans/error |
| [Progress bar](components/progress-bar.html) | Feedback | — | — | core set |
| [Skeleton](components/skeleton.html) | Feedback | — | — | pages/today/loading, pages/plans/loading, pages/household/loading |
| [Spinner](components/spinner.html) | Feedback | — | — | core set |
| [Toast](components/toast.html) | Feedback | Action, Dismiss | Default, Hover, Focus | notifications/plan-toast/success, notifications/plan-toast/with-action, notifications/plan-toast/stacked |
| [Account avatar](components/account-avatar.html) | Oggio | — | — | pages/account/default, pages/account/with-photo, pages/account/loading |
| [Account entry](components/account-entry.html) | Oggio | Phone link | Default, Hover, Focus | pages/account/default, pages/today/signed-in, pages/today/default |
| [Account header](components/account-header.html) | Oggio | — | — | pages/account/default, pages/account/loading |
| [Action bar](components/action-bar.html) | Oggio | Share | Default, Hover, Focus | pages/event/phone, pages/event/sold-out, pages/event/member |
| [Add button](components/add-button.html) | Oggio | Add | Default, Hover, Focus, Disabled | pages/setup-children/default, pages/setup-children/limit, pages/setup-plans/default |
| [App shell](components/app-shell.html) | Oggio | — | — | pages/today/default, pages/today/signed-in, pages/household/default |
| [Auth page](components/auth-page.html) | Oggio | — | — | pages/sign-up/default, pages/sign-up/signing-in, pages/sign-in/cancelled |
| [Brand mark](components/brand-mark.html) | Oggio | — | — | pages/welcome/default, pages/today/default, pages/today/empty |
| [Carousel film card](components/carousel-film.html) | Oggio | Film card, No poster | Default, Hover, Focus | pages/today/mixed, pages/today-carousel/mixed, pages/admin-carousel/tags |
| [Carousel restaurant card](components/carousel-place.html) | Oggio | Restaurant card, No cover | Default, Hover, Focus | pages/today/mixed, pages/today-carousel/mixed, pages/admin-carousel/tags |
| [Child card](components/child-card.html) | Oggio | — | — | pages/setup-children/default, pages/setup-children/empty, pages/setup-children/limit |
| [Chip group](components/chip-group.html) | Oggio | Toggle, Tile | Default, Hover, Focus, Selected, Disabled | pages/setup-partner/default, pages/setup-children/default, pages/setup-faith/default |
| [Choice card](components/choice-card.html) | Oggio | — | — | pages/setup-about/default, pages/setup-driving/default, pages/setup-driving/walk |
| [Collection carousel](components/collection-carousel.html) | Oggio | — | — | pages/collection/default, pages/collection/member |
| [Collection email](components/collection-email.html) | Oggio | — | — | notifications/collection-email/default, notifications/collection-email/generated, notifications/collection-email/confirm |
| [Collection hero](components/collection-hero.html) | Oggio | — | — | pages/collection/default, pages/collection/loading, pages/collection/member |
| [Collection page](components/collection-page.html) | Oggio | — | — | pages/collection/default, pages/collection/member, pages/collection/emails-off |
| [Coming up](components/coming-up.html) | Oggio | Whole week | Default, Hover, Focus | pages/today/default, pages/today/edge |
| [Confidence meter](components/confidence-meter.html) | Oggio | — | — | pages/ahead/default, pages/today/default, dialogs/how-sure/default |
| [Danger link](components/danger-link.html) | Oggio | Remove | Default, Hover, Focus, Disabled | core set |
| [Data panel](components/data-panel.html) | Oggio | — | — | pages/account/default, pages/account/export-requesting, pages/account/export-pending |
| [Day list](components/day-list.html) | Oggio | — | — | pages/ahead/default, pages/ahead/loading, pages/ahead/empty |
| [Day panel](components/day-panel.html) | Oggio | — | — | pages/ahead/month |
| [Device row](components/device-row.html) | Oggio | — | — | pages/account/default, pages/account/devices-many, pages/account/devices-loading |
| [Edit answer](components/edit-answer.html) | Oggio | — | — | pages/household-edit/default, pages/household-edit/about, pages/household-edit/child-name |
| [Email preview](components/email-preview.html) | Oggio | — | — | notifications/morning-email/default, notifications/morning-email/one, notifications/morning-email/likely |
| [Event card](components/event-card.html) | Oggio | Event card | Default, Hover, Focus | pages/today/default, pages/today/edge, pages/today-carousel/default |
| [Event carousel](components/event-carousel.html) | Oggio | Scroll button, Event card | Default, Hover, Focus, Disabled | pages/today/default, pages/today/no-saved, pages/today/no-weekend |
| [Event panel](components/event-panel.html) | Oggio | — | — | pages/event/default, pages/event/member, pages/event/bare |
| [Fact list](components/fact-list.html) | Oggio | — | — | pages/event/default, pages/event/bare, pages/event/edge |
| [Featured pick](components/featured-pick.html) | Oggio | — | — | pages/collection/default |
| [Illustration label](components/illustration-label.html) | Oggio | — | — | pages/event/illustration, pages/collection/illustration |
| [Level picker](components/level-picker.html) | Oggio | Level | Default, Hover, Focus | pages/personalisation/default, pages/personalisation/films-only |
| [Next card](components/next-card.html) | Oggio | Link | Default, Hover, Focus | pages/today/empty |
| [Not interested](components/not-interested.html) | Oggio | ⋯ | Default, Hover, Focus | dialogs/not-interested/default, dialogs/not-interested/reason, pages/personalisation/default |
| [Oggio score](components/oggio-score.html) | Oggio | — | — | pages/score-concept/default, pages/welcome/default, pages/welcome/reviewed |
| [Onboarding shell](components/onboarding-shell.html) | Oggio | Back and Privacy | Default, Hover, Focus | pages/setup-about/default, pages/setup-partner/default, pages/setup-plans/default |
| [Option card](components/option-card.html) | Oggio | Option | Default, Hover, Focus, Selected, Disabled | pages/setup-about/default, pages/setup-children/default, pages/setup-children/limit |
| [Outing list](components/outing-list.html) | Oggio | Card | Default, Hover, Focus | pages/ahead/outings, pages/ahead/outings-scrolled, pages/explore/results |
| [Person fields](components/person-fields.html) | Oggio | — | — | pages/setup-partner/default, pages/setup-children/default, pages/household-edit/partner |
| [Photo gallery](components/photo-gallery.html) | Oggio | Thumbnail, Chosen thumbnail | Default, Hover, Focus | pages/event/default, pages/event/one-photo, pages/event/past |
| [Pick card](components/pick-card.html) | Oggio | — | — | pages/today/default, pages/today/sample, pages/today/edge |
| [Pick strip](components/pick-strip.html) | Oggio | — | — | pages/today/default, pages/today/one, pages/today/menu |
| [Pick summary](components/pick-summary.html) | Oggio | — | — | pages/today/default, pages/welcome/default |
| [Plan fields](components/plan-fields.html) | Oggio | — | — | pages/setup-plans/adding, dialogs/plan-editor/default |
| [Plan pane](components/plan-pane.html) | Oggio | — | — | pages/setup-plans/adding, pages/setup-plans/editing, pages/setup-plans/invalid |
| [Plan row](components/plan-row.html) | Oggio | Change | Default, Hover, Focus, Disabled | pages/plans/default, pages/plans/limit, pages/setup-plans/default |
| [Poster card](components/poster-card.html) | Oggio | — | — | pages/today/default, pages/today/vibe, pages/today/loading |
| [Preference row](components/pref-row.html) | Oggio | Preference row | Default | pages/account/default, pages/account/email-off, pages/account/push-asking |
| [Push notification preview](components/push-notification.html) | Oggio | — | — | notifications/push-notification/default, notifications/push-notification/changed |
| [Reach figure](components/reach-figure.html) | Oggio | — | — | pages/setup-driving/default, pages/setup-driving/walk |
| [Row link](components/row-link.html) | Oggio | Row, Compact | Default, Hover, Focus | pages/household/default, pages/household/edge, pages/household-edit/default |
| [Score breakdown](components/score-breakdown.html) | Oggio | — | — | pages/score-concept/default, pages/score-concept/overridden, pages/score-concept/new |
| [Settings section](components/settings-section.html) | Oggio | — | — | pages/account/default, pages/account/loading |
| [Share sheet](components/share-sheet.html) | Oggio | Tile | Default, Hover, Focus | dialogs/event-share/default, dialogs/event-share/copied, dialogs/event-share/blocked |
| [Signup box](components/signup-box.html) | Oggio | — | — | pages/collection/default, pages/collection/signup-sending, pages/collection/signup-sent |
| [Similar event card](components/similar-card.html) | Oggio | Card, Not interested | Default, Hover, Focus | pages/event/default, pages/event/member, pages/event/also-like-long |
| [Similar events](components/similar-events.html) | Oggio | Scroll button | Default, Hover, Focus, Disabled | pages/event/default, pages/event/member, pages/event/also-like-few |
| [Status banner](components/status-banner.html) | Oggio | — | — | pages/event/sold-out, pages/event/cancelled, pages/event/past |
| [Status pill](components/status-pill.html) | Oggio | — | — | pages/setup-location/located |
| [Week at a glance](components/week-glance.html) | Oggio | — | — | pages/plans/default, pages/plans/limit |
| [Welcome screen](components/welcome-screen.html) | Oggio | — | — | pages/welcome/default, pages/welcome/reviewed, pages/welcome/resume |
| [Account menu](components/account-menu.html) | Oggio Admin | Trigger | Default, Hover, Focus | pages/admin-events/account, pages/admin-events/default, pages/admin-import/default |
| [Activity chart](components/activity-chart.html) | Oggio Admin | — | — | pages/admin-sources/default |
| [Admin back link](components/back-link-admin.html) | Oggio Admin | Link | Default, Hover, Focus | pages/admin-import/default, pages/admin-carousel/default |
| [Admin banner](components/admin-banner.html) | Oggio Admin | — | — | pages/admin-carousels/default, pages/admin-carousels/ai-unavailable, pages/admin-carousel/thin |
| [Admin logo](components/admin-logo.html) | Oggio Admin | — | — | pages/admin-events/default, pages/admin-sign-in/default, pages/admin-import/default |
| [Carousel preview](components/carousel-preview.html) | Oggio Admin | — | — | pages/admin-carousel/default, pages/admin-carousel/personal, pages/admin-carousel/automatic |
| [Carousel row](components/carousel-row.html) | Oggio Admin | Row | Default, Hover, Focus | pages/admin-carousels/default, pages/admin-carousels/live, pages/admin-carousels/drafts |
| [Collection editor](components/collection-editor.html) | Oggio Admin | — | — | pages/admin-collection/default, pages/admin-collection/unsaved, pages/admin-collection/unpublished |
| [Collection row](components/collection-row.html) | Oggio Admin | Name | Default, Hover, Focus | pages/admin-collections/default, pages/admin-collections/scheduled, pages/admin-collections/drafts |
| [Collection source](components/source-panel.html) | Oggio Admin | — | — | pages/admin-carousel/collections, pages/admin-carousels/drafts |
| [Email settings](components/email-settings.html) | Oggio Admin | — | — | pages/admin-collection/email, pages/admin-collection/emails-off, pages/admin-collection/email-unavailable |
| [Event chooser](components/event-chooser.html) | Oggio Admin | Row | Default, Hover, Focus | pages/admin-home-page/default, pages/admin-home-page/results, pages/admin-home-page/paged |
| [Event pick list](components/event-pick-list.html) | Oggio Admin | Move down | Default, Hover, Focus, Disabled | pages/admin-carousel/default, pages/admin-carousel/thin, pages/admin-carousel/suggested |
| [File upload](components/file-upload.html) | Oggio Admin | Choose files | Default, Hover, Focus | pages/admin-import/default, pages/admin-import/dragging, pages/admin-import/accepted |
| [Film feed](components/film-feed.html) | Oggio Admin | — | — | pages/admin-film-feed/default, pages/admin-film-feed/no-key, pages/admin-film-feed/failed |
| [Generate image panel](components/generate-image-panel.html) | Oggio Admin | Option | Default, Hover, Focus, Picked, Disabled | dialogs/admin-generate-image/default, dialogs/admin-generate-image/busy, dialogs/admin-generate-image/results |
| [Hero picker](components/hero-picker.html) | Oggio Admin | — | — | pages/admin-collection/default, pages/admin-collection/new, dialogs/admin-collection-hero/default |
| [Home preview](components/home-preview.html) | Oggio Admin | — | — | pages/admin-home-page/default, pages/admin-home-page/phone, pages/admin-home-page/dino |
| [Image details](components/image-details.html) | Oggio Admin | — | — | pages/admin-event-images/selected, pages/admin-event-images/editing, pages/admin-event-images/invalid |
| [Image gallery](components/image-gallery.html) | Oggio Admin | Photo, Upload, in the split tile | Default, Hover, Focus | pages/admin-event-images/default, pages/admin-event-images/selected, pages/admin-event-images/cover |
| [Import checks](components/import-checks.html) | Oggio Admin | — | — | pages/admin-import/default, pages/admin-import/live, dialogs/admin-import-format/default |
| [Import progress](components/import-progress.html) | Oggio Admin | — | — | pages/admin-import/uploading, pages/admin-import/checking, pages/admin-import/preview |
| [Import stats](components/import-stats.html) | Oggio Admin | — | — | pages/admin-import/success, pages/admin-import/live-success, pages/admin-import/clean |
| [Import table](components/import-table.html) | Oggio Admin | — | — | pages/admin-import/default, pages/admin-import/long, pages/admin-import/filtered |
| [Inline image control](components/inline-image.html) | Oggio Admin | Generate image, Save image, Discard | Default, Hover, Focus, Disabled | pages/admin-events/needs, pages/admin-events/image-generating, pages/admin-events/image-preview |
| [Member row](components/member-row.html) | Oggio Admin | Remove | Default, Hover, Focus | pages/admin-admins/default, pages/admin-admins/read-only, pages/admin-admins/single |
| [More tab](components/more-tab.html) | Oggio Admin | More | Default, Hover, Focus | pages/admin-collections/default, pages/admin-collections/more, pages/admin-sources/default |
| [Page preview](components/page-preview.html) | Oggio Admin | — | — | pages/admin-collection/default, pages/admin-collection/new, pages/admin-collection/emails-off |
| [Publish bar](components/publish-bar.html) | Oggio Admin | — | — | pages/admin-home-page/printmaking, pages/admin-home-page/dino, dialogs/admin-set-home/default |
| [Query suggestion](components/query-suggestion.html) | Oggio Admin | Copy | Default, Hover, Focus | pages/admin-events/ask, pages/admin-events/ask-suggested, pages/admin-events/ask-copied |
| [Role choice](components/role-choice.html) | Oggio Admin | — | — | dialogs/admin-invite/default |
| [Run report](components/run-report.html) | Oggio Admin | — | — | pages/admin-run/default, pages/admin-run/running, pages/admin-run/completed |
| [Score factors](components/score-factors.html) | Oggio Admin | — | — | pages/admin-event-score/default, pages/admin-event-score/seashore, pages/admin-event-score/overridden |
| [Score panel](components/score-panel.html) | Oggio Admin | — | — | pages/admin-event-score/default, pages/admin-event-score/overridden, dialogs/admin-override-score/default |
| [Score swing notice](components/score-swing.html) | Oggio Admin | — | — | pages/admin-event-score/review |
| [Section list](components/section-list.html) | Oggio Admin | Section | Default, Hover, Focus | pages/admin-collection/default, pages/admin-collection/sections, pages/admin-collection/dinosaurs |
| [Source attention](components/source-attention.html) | Oggio Admin | — | — | pages/admin-sources/default, pages/admin-sources/healthy, pages/admin-sources/failed |
| [Source list](components/source-list.html) | Oggio Admin | — | — | pages/admin-sources/default, pages/admin-sources/failed, pages/admin-sources/awaiting-approval |
| [Source wizard](components/source-wizard.html) | Oggio Admin | — | — | pages/admin-add-source/default, pages/admin-add-source/preview, pages/admin-add-source/mapping |
| [Status flag](components/status-flag.html) | Oggio Admin | — | — | pages/admin-import/default, pages/admin-admins/default, pages/admin-sign-in/denied |
| [Suggestion card](components/suggestion-card.html) | Oggio Admin | — | — | pages/admin-carousels/suggested, pages/admin-carousels/suggesting, pages/admin-carousel/suggested |
| [Swipe deck](components/swipe-deck.html) | Oggio Admin | Toggle, Toggle, pressed, Skip, Tag, Undo last swipe | Default, Hover, Focus, Disabled | pages/admin-events/swipe, pages/admin-events/swipe-tags, pages/admin-events/swipe-new-tag |
| [Tag](components/tag.html) | Oggio Admin | — | — | pages/admin-tags/default, pages/admin-tags/leave-out, pages/admin-tags/manage |
| [Tag and query source](components/tag-source.html) | Oggio Admin | — | — | pages/admin-carousel/tags, pages/admin-carousel/tags-unused, pages/admin-carousel/tags-invalid |
| [Tag field](components/tag-field.html) | Oggio Admin | — | — | pages/admin-event-details/default, pages/admin-tags/editing, pages/admin-tags/creating |
| [Tag filter](components/tag-filter.html) | Oggio Admin | — | — | pages/admin-restaurants/tags, pages/admin-events/tags, pages/admin-events/filters |
| [View switch](components/view-switch.html) | Oggio Admin | Not chosen, Chosen | Default, Hover, Focus | pages/admin-events/default, pages/admin-events/swipe, pages/admin-events/loading |

## Patterns

| Pattern | Covers |
|---|---|
| [Forms](patterns/forms.html) | One group of related questions at a time in setup, one short sheet for a plan. Validation on submit, answers never lost. Changing an answer clears its error. |
| [Feedback and loading](patterns/feedback.html) | Say what is happening next to where it happens: skeletons while reading, a busy button while writing, a toast once it is done. |
| [Empty and error states](patterns/empty-states.html) | Nothing to show is a normal day, not a failure. A failure says what is safe and how to try again. |
| [Navigation and page structure](patterns/navigation.html) | Four destinations, a rail on wide screens and tabs on phones. Setup is a straight line with Back. |
| [Dialogs and overlays](patterns/dialogs.html) | A dialog for a short task or a confirmation: a bottom sheet on phones, centred from tablet up. |
| [Data tables and lists](patterns/tables.html) | Oggio shows its data as lists: plan rows by week, a card per day ahead, and event and member rows in Admin. |
| [Notifications](patterns/notifications.html) | Toasts confirm what just happened. A banner slot is reserved for lasting conditions; no mock uses it yet. |
| [Browsing more events](patterns/browsing.html) | Under today's picks, everything else that is on: carousels to scan sideways, and a page for all of one. |
| [Importing events](patterns/imports.html) | Bring a file of events into Oggio Admin: choose, check, preview, import, and undo if it was wrong. |
| [Content and tone](patterns/content.html) | Warm, plain and honest: short sentences, real reasons, no filler and no hype. |

## Shared picker review · 16 December 2026

[Event pick list](components/event-pick-list.html) now includes the filter sidebar, removable criteria, query suggestions, numbered choices, readiness and selection tray. The [source design in the mock guide](../mocks/README.md#shared-picker) uses a sun wash. Oggio uses its accent surface and existing contrast pairs. Since 17 December the picker fills the window with `.dialog--full`. No new token is needed. The example score cutoff is optional. Cover descriptions gate Welcome only.

## Tokens

- `tokens/tokens.css` is the source of truth; `tokens/tokens.json` is the DTCG export; `tokens/contrast-pairs.json` lists the checked pairs.
- `assets/components.css` is the product stylesheet. `assets/ds.css` and `assets/ds.js` only style these pages.

## Changing the system

Edit `tokens/tokens.css`, `assets/components.css` or `src/specs/`, then:

```sh
python docs/design-system/src/build.py
python .claude/skills/extracting-design-systems/scripts/tokens_to_json.py docs/design-system/tokens/tokens.css
python .claude/skills/extracting-design-systems/scripts/check_contrast.py docs/design-system/tokens/tokens.css
python .claude/skills/extracting-design-systems/scripts/check_design_system.py docs/design-system
```

The HTML pages and this README are generated; do not edit them by hand. The mocks link the tokens and components directly.

## Drift found in the mocks

| Mock | Issue | Resolution |
|---|---|---|
| Every page below 576px | `@media (min-width: 36rem) { .event …` in `ui.css` was never closed, so household rows, plan rows, month calendar, sheet and toast styling and the welcome additions applied only from 576px. | Brace closed. Phone layouts now match the intended design. |
| setup-travel/submitting | The disabled slider looked enabled. | Disabled style (45% opacity). |
| today/loading | (Caught while porting) `.only-md` must come after component display rules. | Utilities live at the end of `components.css`. |
| none | `.input--sm` and `--lg`, `.dialog__panel--lg` and `.skeleton--circle` were overridden by later rules and did nothing. | Modifiers now follow their base rule. |
| none | `.select` lost the padding that keeps text clear of its arrow. | Restored. |
| none | `.btn--lg` renders the same as the default button since buttons became 48px. | Kept as a marker for the page's main action. |
| none | Primary tints were `color-mix()` in component CSS. | Tokens `--color-bg-rail`, `-rail-hover`, `-row-hover`, `-bar`. |
| ahead/month | Early-look and verified dots were hard to see on the selected day (2.3:1). | All dots on the selected day use the on-accent colour; the day panel names the confidence. |
| submitting states | Disabled toggle chips and option cards looked enabled. | Disabled style (45% opacity). |
| none | `.event` was trapped inside the unclosed media block. | Applies at every width. |
| several | Literal sizes (15px copy, wordmark and welcome title sizes, column widths). | Type, size and layout tokens. |
| none | The two dark blocks differed: the system-preference block missed brand, solid-status and shadow overrides. | Identical blocks. |

## Changelog

**19 December 2026: carousels from tags and queries.** No token changed value and no contrast pair was added (L2-412 to L2-414).

- New [Carousel film card](components/carousel-film.html) and [Carousel restaurant card](components/carousel-place.html), built as `og-carousel-film` and `og-carousel-place`. Both are the event card's box, sizes, focus ring and tokens; their pill is the event card's Free label, now also named `.event-card__kind`.
- New [Tag and query source](components/tag-source.html): the editor parts of a carousel "From tags" or "From a query". `assets/admin.css` gained `.adm-tagchosen`, `.adm-tagpick`, `.adm-show`, `.adm-querysource` and `.adm-previewcount`.
- [Event carousel](components/event-carousel.html) can hold an event, a film and a restaurant in turn. [Carousel row](components/carousel-row.html) names the new kinds and the "Needs a tag" flag.

**19 December 2026: query suggestion.** No token changed value (L2-405).

- New [Query suggestion](components/query-suggestion.html): Ask in plain words, Write query, the suggested query in code type, Copy and Use query.
- `assets/admin.css` gained `.pick-ask-panel`, `.pick-ask-go`, `.pick-suggestion`, `.pick-code` and `.pick-done`. The icon set gained `copy` in the mocks and in `og-icon`. One contrast pair added: success text on the subtle background, 4.61:1 in light.

**18 December 2026: hide similar.** No token changed value and no page moved (L2-404).

- `assets/admin.css` gained the `adm-hide` section: titles to tick with their counts, and the condition they add. The dialog itself is [Dialog](components/dialog.html) with [Checkbox](components/checkbox.html); no component was added.

**18 December 2026: the Swipe view of Admin Events.** No token was added or changed value and no page moved (L2-407 to L2-411).

- Three components added for Oggio Admin: [View switch](components/view-switch.html), the “List” and “Swipe” radio group in the Events heading; [Swipe deck](components/swipe-deck.html), the tag bar, the progress line, the card with its stamps, the message, “Skip”, “Undo last swipe” and “Tag”, and the end of the round; and [Inline image control](components/inline-image.html), “Generate image” on a row and on the card with its preview, “Save image”, “Discard” and its alerts.
- `assets/admin.css` gained the `view-switch`, `swipe-deck` and `inline-image` sections. Every toggle and button in them is 44px high around a 32px pill; “Skip” and “Tag” are 56px. Below 992px the View switch shows its icons alone. On a row the image control is the last item of the tags line, so a row at rest keeps its height.
- The deck’s glow is one custom property, `--swipe-glow`, set from existing colour tokens by `data-glow` on the stage. The plain CSS drawing is what is documented; the graphics of L2-411 read the same tokens.
- One contrast pair added: the tag rule message on the tag bar (`--color-danger-fg` on `--color-bg-subtle`).

**18 December 2026: tag colours.** Twelve tokens added and no page moved (L2-398 to L2-400).

- `--color-tag-{sand,sun,leaf,sky,rose,ink}-bg` and `-fg`, in the light and the dark theme, each pair 4.5:1 or more. [Tag](components/tag.html) gained the Colours variant.
- `assets/admin.css` gained `.adm-tag--{colour}` and the `tag-manage` styles: the Manage tags list, colour swatches, the tag preview and the merge line.

**18 December 2026: tags.** No token changed value and no page moved (L2-391 to L2-395).

- Three components added for Oggio Admin: [Tag](components/tag.html), a staff label shown as a neutral chip; [Tag field](components/tag-field.html), a combobox that suggests tags in use; and [Tag filter](components/tag-filter.html), must-have and leave-out tags with “All of them” or “Any of them”.
- `assets/admin.css` gained the `tag`, `tag-list`, `tag-field`, `tag-filter` and `tag-finder` sections. Admin navigation gained “Tags” after Collections.

**17 December 2026: generated images.** No token changed value and no page moved (L2-363 to L2-367).

- Two components added. For Oggio Admin: [Generate image panel](components/generate-image-panel.html), the prompt, the two options, the change field and the note, at 4:3 for an event and 21:9 for a hero. For families: [Illustration label](components/illustration-label.html), the solid chip on a generated picture.
- [Image gallery](components/image-gallery.html) gained the “Generated” chip and the tile split into “Upload” over “Generate”. [Image details](components/image-details.html) gained the “Made with Nano Banana” box. [Hero picker](components/hero-picker.html) gained “Generate one”, the generating sheet and the chip in the library. [Photo gallery](components/photo-gallery.html) and [Collection hero](components/collection-hero.html) show where the label goes.
- `assets/admin.css` gained the `generate-image-panel` section and `assets/components.css` the `illustration-label` section. The photo gallery’s cover now sits in `.photo-gallery__frame`, so the label can be placed on it.
- `tokens/contrast-pairs.json` gained four pairs: accent text on the subtle and the sheet surfaces, the picked ring on the sheet, and a link in a sheet.
- Eight pages each gained the second do and don’t that `check_spec.py` asks for: [Similar events](components/similar-events.html), [Similar event card](components/similar-card.html), [Source list](components/source-list.html), [Source attention](components/source-attention.html), [Activity chart](components/activity-chart.html), [Source wizard](components/source-wizard.html), [Film feed](components/film-feed.html) and [Run report](components/run-report.html).

**17 December 2026: setup’s answers.** No token changed value and no page moved. The controls were measured against the design.

- [Chip group](components/chip-group.html): faith is now tiles of one size (`.chip-tiles`, `.chip--tile`), with the check at the right. They replace `.chip--lg` and `.chip-grid`, which no mock used.
- [Add button](components/add-button.html): 48px with a pale dashed edge, under the child cards and the weekly plans. Both used a solid tile.
- [Button](components/button.html): a tile has a field’s height and corners, because it stands beside one. [Divider](components/divider.html): “or” loses its rules from MD. [Status pill](components/status-pill.html): it takes the button’s place and size.
- [Choice card](components/choice-card.html), [Child card](components/child-card.html), [Age stepper](components/age-stepper.html), [Slider](components/slider.html) and [Reach figure](components/reach-figure.html): sizes, colours and gaps of the design.

**17 December 2026: Collections.** No token changed value and no page moved.

- Fourteen components added. For Oggio Admin: [More tab](components/more-tab.html), [Collection row](components/collection-row.html), [Collection editor](components/collection-editor.html), [Hero picker](components/hero-picker.html), [Section list](components/section-list.html), [Page preview](components/page-preview.html), [Collection source](components/source-panel.html) and [Email settings](components/email-settings.html). For families: [Collection hero](components/collection-hero.html), [Collection page](components/collection-page.html), [Collection carousel](components/collection-carousel.html), [Featured pick](components/featured-pick.html), [Signup box](components/signup-box.html) and [Collection email](components/collection-email.html). Share on a collection page opens the event page’s [Share sheet](components/share-sheet.html), which now shows a collection’s preview too.
- `assets/admin.css` gained the eight admin sections and `assets/components.css` the six family sections, each named after its component.
- Four shared rules changed:
  - The admin bottom navigation has five tabs: Events, Carousels, Collections, Home page and More. Its columns share the width but never get narrower than their label. This replaces the five-item rule added with Sources.
  - `.toast__body` gained `min-width: 0` and `overflow-wrap: anywhere`, so a long message wraps instead of pushing the close button out of a 320px toast.
  - `.adm-picks` and the children of an editor's form gained `min-width: 0`, so a long caption no longer widens the editor past a 320px screen.
  - `.adm-pending--wrap` lets the collection editor's three buttons keep their labels and wrap on a small phone. The Home page's publish bar is unchanged.
- `tokens/contrast-pairs.json` gained one pair: tab labels on the bottom navigation bar.

| Mock | Issue | Resolution |
|---|---|---|
| admin-collections (phone) | With Collections the admin bar would need six tabs. | Sources and Admins moved under More. |
| admin-collection | The design had no bar for a draft with nothing unsaved. | The bar stays, with Publish only (L2-330). |
| admin-collection-hero | The design's middle crop option was “center”. | “Middle”, to match Top and Bottom. |
| admin-collection/email | The design showed an open rate. | Not built: Oggio's emails carry no tracking (L2-339). |
| collection | The design laid the band at 75% ink over the photo. | The band is solid, so the name keeps its contrast on any picture. |
| collection | The standard focus ring is 1.6:1 on the ink signup box. | Inside the box the ring uses `--color-fg-inverse`. |

**17 December 2026: You may also like.** Two tokens added, `--carousel-card-similar` and `--carousel-card-similar-sm`, for the width of its cards (L1-036).

- Two components added from the [event mocks](../mocks/pages/event/default.html): [Similar events](components/similar-events.html), the row, and [Similar event card](components/similar-card.html).
- The row is the [Event carousel](components/event-carousel.html) with `.carousel--similar`. It replaces “More like this nearby”, so `.event-more__grid` and `.event-mini` are gone.

**17 December 2026: event pages.** No token changed. Six components added from the [event mocks](../mocks/README.md#event-pages) (L1-034).

- [Photo gallery](components/photo-gallery.html), [Fact list](components/fact-list.html), [Status banner](components/status-banner.html), [Action bar](components/action-bar.html), [Event panel](components/event-panel.html) and [Share sheet](components/share-sheet.html).
- [Event card](components/event-card.html) is now one link to the event page, with the organiser’s listing and Share beside it. `.event-link` makes a card’s title that link on a pick, an outing and an Explore result.
- The page layout is the `layout: event page` section of `components.css`. The Admin details page reuses the carousel editor’s form and adds `.adm-fieldset` to `admin.css`.
- Icons added: ban, bus, message-circle and more-horizontal.

**16 December 2026: remaining product styles.** No token or style changed and no page moved.

- Variants added for styles that had no specimen: form group on [Form layout](components/form-layout.html), range scale on [Slider](components/slider.html), grouped answers on [Row link](components/row-link.html) and the side panel on [Welcome screen](components/welcome-screen.html).
- [Layout](foundations/layout.html) lists the page templates.

**16 December 2026: Admin score.** No token, style or existing page changed.

- Three components added: [Score panel](components/score-panel.html), [Score factors](components/score-factors.html) and [Score swing notice](components/score-swing.html).
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Admin roster.** No token, style or existing page changed.

- Two components added: [Member row](components/member-row.html) and [Role choice](components/role-choice.html).
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Home page publishing.** No token, style or existing page changed.

- Three components added: [Home preview](components/home-preview.html), [Event chooser](components/event-chooser.html) and [Publish bar](components/publish-bar.html).
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Event images.** No token, style or existing page changed.

- Two components added: [Image gallery](components/image-gallery.html) and [Image details](components/image-details.html). [File upload](components/file-upload.html) gained the photo drop button and queue.
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Sources.** No token, style or existing page changed.

- Four components added: [Source list](components/source-list.html), [Source attention](components/source-attention.html), [Activity chart](components/activity-chart.html) and [Source wizard](components/source-wizard.html).
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Admin shell pieces.** No token, style or existing page changed.

- Four components added: [Admin logo](components/admin-logo.html), [Account menu](components/account-menu.html), [Status flag](components/status-flag.html) and [Admin back link](components/back-link-admin.html).
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Admin event imports.** No token changed value, no style changed and no page moved.

- Five components added from the import mocks: [File upload](components/file-upload.html), [Import progress](components/import-progress.html), [Import stats](components/import-stats.html), [Import table](components/import-table.html) and [Import checks](components/import-checks.html).
- One pattern added: [Importing events](patterns/imports.html). The dialog, notification, table, feedback and empty-state patterns now cite the import mocks.
- `assets/admin.css` names its import sections. Only comments were added.
- “With errors” and “Duplicate” use the status flag's neutral style.
- [Importing events](patterns/imports.html) also shows the file format help.

**15 December 2026: grouped onboarding components.** No token changed value. The one-question mocks were replaced by seven grouped screens, so every `sources` link to `setup-name`, `setup-home`, `setup-partner-*`, `setup-child-*`, `setup-cars` and `setup-travel` now points to `setup-about`, `setup-partner`, `setup-children`, `setup-driving` or `household-edit`.

- Six components added: [Choice card](components/choice-card.html), [Age stepper](components/age-stepper.html), [Person fields](components/person-fields.html), [Child card](components/child-card.html), [Reach figure](components/reach-figure.html) and [Edit answer](components/edit-answer.html). Their CSS is new sections of `assets/components.css`, with `form-group`, `range-scale` and `answers-group` beside them.
- [Onboarding shell](components/onboarding-shell.html): shows “n/m” after the progress bar below LG and “n of m” below the step list from LG. Only the answers scroll. Tab reaches Skip before Continue. Keep the polite count (`.onboard__live`) mounted before the first update.

**15 December 2026: carousel components extracted.** No token changed value and no page moved.

- Five components added from the carousel mocks: [Event card](components/event-card.html), and in a new group, Oggio Admin: [Carousel row](components/carousel-row.html), [Admin banner](components/admin-banner.html), [Suggestion card](components/suggestion-card.html), [Event pick list](components/event-pick-list.html) and [Carousel preview](components/carousel-preview.html).
- One pattern added: [Browsing more events](patterns/browsing.html), the section under today's picks and its See all page in every state.
- The event card's styles moved out of the Event carousel section of `assets/components.css` into their own `component: event-card` section. No rule changed.
- `assets/admin.css` now names its carousel sections (`component: carousel-row`, `admin-banner`, `suggestion-card`, `event-pick-list`, `carousel-preview`), so admin components get the same token table as the rest. One rule was added: `.adm-row:has(.adm-open[data-state="hover"])`, to show the hover state on a documentation page.
- `src/mockparts.py` lifts each specimen on these pages out of the built mock, so a specimen cannot drift from its mock. Rebuild the mocks before the design system when a carousel mock changes.
- Admin component pages load `assets/admin.css` after `components.css`. Their specimens sit in `.adm` with the app grid switched off.

**15 December 2026: Today carousels.** No existing token changed value and no page moved.

- One component added: [Event carousel](components/event-carousel.html) (the carousel, its wide size, the event card and the See all grid).
- `tokens/tokens.css` gained six tokens for the card widths and image ratio: `--carousel-card`, `-sm`, `-wide`, `-wide-sm`, `-end` and `--carousel-ratio`.
- `assets/components.css` gained the `event-carousel` section, which also holds the “Everything else on today” section and the back link.
- `assets/admin.css` gained the Carousels list, the AI suggestion cards, the carousel editor with its preview, and the Add events sheet. The admin bottom navigation has four tabs.

| Mock | Issue | Resolution |
|---|---|---|
| today/default | The design sets card widths, gaps and image ratios as Tailwind literals. | Carousel tokens and the spacing scale. |
| today/default | The design puts the price in the card's text line and nothing for the score. | The Oggio score sits on the photo's top-right corner, opposite the Free label. |
| today/default | Hidden text inside the scrolling track widened the page. | The track is the containing block for its content. |

**15 December 2026: Oggio score.** No token changed value and no page moved.

- Two components added: [Oggio score](components/oggio-score.html) (mark, badge and the Reviewed by Oggio pill) and [Score breakdown](components/score-breakdown.html) (score card and factor list).
- `assets/components.css` gained the `oggio-score` and `score-breakdown` sections, plus a `concept` section that lays out the score explainer page.
- `assets/admin.css` gained the score column, the event's Images and Score tabs, the score page, the held-change notice and the override sheet. The event list has one more column from LG.
- `tokens/contrast-pairs.json` gained 10 pairs for the marks, the score card, and the code panel.
- Dialogs, tables and lists, and notifications now cite the score mocks as sources.

| Mock | Issue | Resolution |
|---|---|---|
| score-concept | The design's code panel used fixed hex colours for the surface and syntax. | `--color-bg-inverse` and `--color-fg-inverse`; keywords are bold, comments dimmed. |
| admin-events (phone) | Image count and status ran together as “1Published”. | Each is its own item in the summary line. |

## Open issues in the mocks

Not changed; they are behaviour or content decisions.

- Sources shows Failed in the neutral flag, while imports show Failed in red.
- The Add a source steps mark the current step by its fill only.
- The import mocks use sample places in Sussex, England (Hove, Brighton) and prices in pounds; the product is for Ottawa.
- Toasts, including Undo, close after 4.5 s (a WCAG 2.2.1 risk).
- Invalid-field states say focus moves to the message, but `.field__error` cannot take focus.
- Failed remove and delete dialogs put focus on the destructive button.
- Delete household's busy state has no `aria-busy`, unlike Remove plan's.
- Busy buttons hide their "Saving…" label behind the spinner.
- Truncated plan titles and places rely on `title` only.
- Picks use 12-hour times and plan rows 24-hour times.

## Verification

Run on 13 December 2026:

- `check_mocks.py docs/mocks`: 26 screens, 128 mocks, 0 errors.
- Mock screenshots (128 mocks × 360, 768, 1280 px × light, dark) compared pixel by pixel with the old CSS plus the closing brace: the intended differences are the disabled slider, disabled chips and option cards while submitting, and calendar dots on the selected day.
- `check_contrast.py`: every pair passes in both themes.
- `check_design_system.py`: 0 errors, 0 warnings.
- Every documentation page opened at 360 and 1280 px in both themes: no sideways scroll, no failing live contrast ratio, no script errors.

Run on 15 December 2026, after the Oggio score update:

- `check_mocks.py docs/mocks`: 45 screens, 299 mocks, 0 errors, 0 warnings.
- `check_contrast.py`: 142 pairs pass in both themes.
- `check_design_system.py`: 0 errors, 0 warnings.
- The two new component pages and the index opened at 360 and 1280 px in both themes.

## Known limits

- Fonts are named, not shipped; system stacks stand in.
- `select`, `switch`, `table`, `menu`, `tabs`, `breadcrumb`, `pagination` and `tooltip` are core-set components no mock uses yet.
- The Angular app in `frontend/` has not adopted these styles.
- The carousel form layout (`.adm-editor`, `.adm-form`, kind and size choices) and the Add events sheet have no component pages; they compose [Form field](components/form-field.html), [Radio group](components/radio-group.html), [Dialog](components/dialog.html) and the pages above.

## Canadian theatres · December 2026

The [browsing pattern](patterns/browsing.html) adds a location-free film row and a [film detail](../mocks/pages/film/default.html). The [feed preview](../mocks/pages/admin-film-feed/default.html) shares the row. Films is the sixteenth interest. The Canadian design reuses existing colour, spacing and type tokens without changing their values.
