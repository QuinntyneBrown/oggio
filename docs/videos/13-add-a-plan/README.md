# 13 · Add a plan

Add a weekly plan after setup, including who goes and where.

**[Narrated video](13-add-a-plan.mp4) · 05:15.467** · 12 scenes · 825 script words

[Slides](slides.html) · [Script](script.md) · [Narration](13-add-a-plan.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:20.485 | [01](slides.html#1) · [Add a plan](script.md#the-journey) | Save a new weekly lesson and see which outings still fit | [Plans](../../mocks/pages/plans/empty.html) · Phone, empty |
| 00:20.485–00:44.163 | [02](slides.html#2) · [Ada starts ballet](script.md#the-journey) | Saturday at nine · Studio Mouvement in New Edinburgh | [Plans](../../mocks/pages/plans/default.html) · Desktop, default |
| 00:44.163–01:10.436 | [03](slides.html#3) · [The first invitation](script.md#the-experience) | Show the empty week only after loading succeeds | [Plans](../../mocks/pages/plans/empty.html) · Tablet, empty |
| 01:10.436–01:35.806 | [04](slides.html#4) · [Start with the activity](script.md#the-experience) | Pick Ada, Saturday and the class times, then add the studio | [Add or change a plan](../../mocks/dialogs/plan-editor/default.html) · Phone, default |
| 01:35.806–02:01.927 | [05](slides.html#5) · [One short editor](script.md#design-system) | Keep the activity label visible and save disabled until filled | [Form layout](../../design-system/components/form-layout.html) · Component |
| 02:01.927–02:29.027 | [06](slides.html#6) · [Who goes and when?](script.md#design-system) | One participant choice and one weekday per plan | [Add or change a plan](../../mocks/dialogs/plan-editor/edit.html) · Detail, edit |
| 02:29.027–02:57.178 | [07](slides.html#7) · [The first save](script.md#implementation) | The server checks the fields and assigns a new identifier | [Create a commitment](../../detailed-designs/plans/create-and-edit-weekly-plans/diagrams/sequence-create-a-commitment.png) · [UML](../../detailed-designs/plans/create-and-edit-weekly-plans/diagrams/sequence-create-a-commitment.puml) |
| 02:57.178–03:23.106 | [08](slides.html#8) · [See the week ahead](script.md#implementation) | A confirmed Ballet entry links directly to the forecast | [Plan message](../../mocks/notifications/plan-toast/success.html) · Phone, success |
| 03:23.106–03:48.481 | [09](slides.html#9) · [Check the interval](script.md#exceptions) | Until must be later than From on the same day | [Add or change a plan](../../mocks/dialogs/plan-editor/invalid.html) · Dark phone, invalid |
| 03:48.481–04:16.059 | [10](slides.html#10) · [Thirty weekly slots](script.md#exceptions) | At the limit, existing entries can still change | [Plans](../../mocks/pages/plans/limit.html) · Desktop, limit |
| 04:16.059–04:43.008 | [11](slides.html#11) · [Read the saved week](script.md#acceptance) | Order by weekday from Monday, then by start time | [Load the agenda](../../detailed-designs/plans/list-weekly-plans/diagrams/sequence-load-the-agenda.png) · [UML](../../detailed-designs/plans/list-weekly-plans/diagrams/sequence-load-the-agenda.puml) |
| 04:43.008–05:15.464 | [12](slides.html#12) · [Saturday has room for both](script.md#acceptance) | Ballet stays on the schedule and the outing follows it | [Ahead](../../mocks/pages/ahead/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 17 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-025 · Plan fields and validation](../../specs/L2.md#l2-025-plan-fields-and-validation) | [Create and edit weekly plans](../../detailed-designs/plans/create-and-edit-weekly-plans/README.md#requirements) | 1 → [04](slides.html#4) · 2 → [05](slides.html#5) · 3 → [09](slides.html#9) · 4 → [09](slides.html#9) · 5 → [09](slides.html#9) |
| [L2-026 · Plans API](../../specs/L2.md#l2-026-plans-api) | [Create and edit weekly plans](../../detailed-designs/plans/create-and-edit-weekly-plans/README.md#requirements) | 1 → [07](slides.html#7) · 2 → [07](slides.html#7) · 3 → [11](slides.html#11) · 4 → [12](slides.html#12) |
| [L2-027 · Plans tab list](../../specs/L2.md#l2-027-plans-tab-list) | [List weekly plans](../../detailed-designs/plans/list-weekly-plans/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [11](slides.html#11) · 3 → [03](slides.html#3) |
| [L2-029 · Plan change messages](../../specs/L2.md#l2-029-plan-change-messages) | [Create and edit weekly plans](../../detailed-designs/plans/create-and-edit-weekly-plans/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [08](slides.html#8) · 3 → [08](slides.html#8) · 4 → [08](slides.html#8) |
| [L2-031 · Plan limit](../../specs/L2.md#l2-031-plan-limit) | [Create and edit weekly plans](../../detailed-designs/plans/create-and-edit-weekly-plans/README.md#requirements) | 1 → [10](slides.html#10) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
