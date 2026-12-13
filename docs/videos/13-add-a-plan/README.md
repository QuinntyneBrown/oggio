# 13 · Add a plan

Add a weekly plan after setup, including who goes and where.

**[Music preview](13-add-a-plan.preview.mp4) · 05:39.600** · 12 scenes · 825 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:25.350 | [01](slides.html#1) · [Add a plan](script.md#the-journey) | Save a new weekly lesson and see which outings still fit | [Plans](../../mocks/pages/plans/empty.html) · Phone, empty |
| 00:25.350–00:52.700 | [02](slides.html#2) · [Ada starts ballet](script.md#the-journey) | Saturday at nine · Studio Mouvement in New Edinburgh | [Plans](../../mocks/pages/plans/default.html) · Desktop, default |
| 00:52.700–01:21.250 | [03](slides.html#3) · [The first invitation](script.md#the-experience) | Show the empty week only after loading succeeds | [Plans](../../mocks/pages/plans/empty.html) · Tablet, empty |
| 01:21.250–01:49.000 | [04](slides.html#4) · [Start with the activity](script.md#the-experience) | Pick Ada, Saturday and the class times, then add the studio | [Add or change a plan](../../mocks/dialogs/plan-editor/default.html) · Phone, default |
| 01:49.000–02:17.550 | [05](slides.html#5) · [One short editor](script.md#design-system) | Keep the activity label visible and save disabled until filled | [Form layout](../../design-system/components/form-layout.html) · Component |
| 02:17.550–02:46.100 | [06](slides.html#6) · [Who goes and when?](script.md#design-system) | One participant choice and one weekday per plan | [Add or change a plan](../../mocks/dialogs/plan-editor/edit.html) · Detail, edit |
| 02:46.100–03:14.650 | [07](slides.html#7) · [The first save](script.md#implementation) | The server checks the fields and assigns a new identifier | [Create a commitment](../../detailed-designs/plans/create-and-edit-weekly-plans/diagrams/sequence-create-a-commitment.png) · [UML](../../detailed-designs/plans/create-and-edit-weekly-plans/diagrams/sequence-create-a-commitment.puml) |
| 03:14.650–03:43.200 | [08](slides.html#8) · [See the week ahead](script.md#implementation) | A confirmed Ballet entry links directly to the forecast | [Plan message](../../mocks/notifications/plan-toast/success.html) · Phone, success |
| 03:43.200–04:10.550 | [09](slides.html#9) · [Check the interval](script.md#exceptions) | Until must be later than From on the same day | [Add or change a plan](../../mocks/dialogs/plan-editor/invalid.html) · Dark phone, invalid |
| 04:10.550–04:38.700 | [10](slides.html#10) · [Thirty weekly slots](script.md#exceptions) | At the limit, existing entries can still change | [Plans](../../mocks/pages/plans/limit.html) · Desktop, limit |
| 04:38.700–05:06.850 | [11](slides.html#11) · [Read the saved week](script.md#acceptance) | Order by weekday from Monday, then by start time | [Load the agenda](../../detailed-designs/plans/list-weekly-plans/diagrams/sequence-load-the-agenda.png) · [UML](../../detailed-designs/plans/list-weekly-plans/diagrams/sequence-load-the-agenda.puml) |
| 05:06.850–05:39.600 | [12](slides.html#12) · [Saturday has room for both](script.md#acceptance) | Ballet stays on the schedule and the outing follows it | [Ahead](../../mocks/pages/ahead/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 17 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-025 · Plan fields and validation](../../specs/L2.md#l2-025-plan-fields-and-validation) | [Create and edit weekly plans](../../detailed-designs/plans/create-and-edit-weekly-plans/README.md#requirements) | 1 → [04](slides.html#4) · 2 → [05](slides.html#5) · 3 → [09](slides.html#9) · 4 → [09](slides.html#9) · 5 → [09](slides.html#9) |
| [L2-026 · Plans API](../../specs/L2.md#l2-026-plans-api) | [Create and edit weekly plans](../../detailed-designs/plans/create-and-edit-weekly-plans/README.md#requirements) | 1 → [07](slides.html#7) · 2 → [07](slides.html#7) · 3 → [11](slides.html#11) · 4 → [12](slides.html#12) |
| [L2-027 · Plans tab list](../../specs/L2.md#l2-027-plans-tab-list) | [List weekly plans](../../detailed-designs/plans/list-weekly-plans/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [11](slides.html#11) · 3 → [03](slides.html#3) |
| [L2-029 · Plan change messages](../../specs/L2.md#l2-029-plan-change-messages) | [Create and edit weekly plans](../../detailed-designs/plans/create-and-edit-weekly-plans/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [08](slides.html#8) · 3 → [08](slides.html#8) · 4 → [08](slides.html#8) |
| [L2-031 · Plan limit](../../specs/L2.md#l2-031-plan-limit) | [Create and edit weekly plans](../../detailed-designs/plans/create-and-edit-weekly-plans/README.md#requirements) | 1 → [10](slides.html#10) |

Music · [Lofi Vibes](https://pixabay.com/music/beautiful-plays-lofi-vibes-113884/) by chill_background on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
