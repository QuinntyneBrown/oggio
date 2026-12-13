# 15 · Change a plan

Update a weekly plan’s details and see picks follow.

**[Music preview](15-change-a-plan.preview.mp4) · 05:36.800** · 12 scenes · 818 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:26.550 | [01](slides.html#1) · [Change a plan](script.md#the-journey) | Move a weekly lesson and keep the rest of its details | [Add or change a plan](../../mocks/dialogs/plan-editor/edit.html) · Phone, edit |
| 00:26.550–00:53.100 | [02](slides.html#2) · [A later swim for Leo](script.md#the-journey) | Tuesday stays the same · Move the class from four to five | [Plans](../../mocks/pages/plans/default.html) · Tablet, default |
| 00:53.100–01:20.850 | [03](slides.html#3) · [Find the right lesson](script.md#the-experience) | Swimming, Leo and Plant Recreation Centre are already filled in | [Add or change a plan](../../mocks/dialogs/plan-editor/edit.html) · Desktop, edit |
| 01:20.850–01:48.200 | [04](slides.html#4) · [One revised row](script.md#the-experience) | Save both clock values and check Tuesday’s order | [Plan message](../../mocks/notifications/plan-toast/info.html) · Phone, info |
| 01:48.200–02:15.950 | [05](slides.html#5) · [Details that stay put](script.md#design-system) | The saved participant and weekday remain selected | [Add or change a plan](../../mocks/dialogs/plan-editor/edit.html) · Detail, edit |
| 02:15.950–02:43.700 | [06](slides.html#6) · [Let Maya know it worked](script.md#design-system) | See week opens Ahead after the change is confirmed | [Toast](../../design-system/components/toast.html) · Component |
| 02:43.700–03:12.650 | [07](slides.html#7) · [Keep the identifier](script.md#implementation) | Replace only the selected commitment after a successful save | [Replace an existing plan](../../detailed-designs/plans/create-and-edit-weekly-plans/diagrams/sequence-replace-an-existing-plan.png) · [UML](../../detailed-designs/plans/create-and-edit-weekly-plans/diagrams/sequence-replace-an-existing-plan.puml) |
| 03:12.650–03:40.400 | [08](slides.html#8) · [Reserve the new interval](script.md#implementation) | Allow travel on each side of the lesson for the whole family | [Calculate a conflict](../../detailed-designs/recommendations/reserve-time-around-plans/diagrams/sequence-calculate-a-conflict.png) · [UML](../../detailed-designs/recommendations/reserve-time-around-plans/diagrams/sequence-calculate-a-conflict.puml) |
| 03:40.400–04:08.150 | [09](slides.html#9) · [When both clocks say five](script.md#exceptions) | Keep the draft while the end time is corrected | [Add or change a plan](../../mocks/dialogs/plan-editor/invalid.html) · Phone, invalid |
| 04:08.150–04:37.100 | [10](slides.html#10) · [Two overlapping edits](script.md#exceptions) | Preserve the first write and let the second editor review | [Compete for one version](../../detailed-designs/privacy/resolve-concurrent-edits/diagrams/sequence-compete-for-one-version.png) · [UML](../../detailed-designs/privacy/resolve-concurrent-edits/diagrams/sequence-compete-for-one-version.puml) |
| 04:37.100–05:05.250 | [11](slides.html#11) · [An edit at the limit](script.md#acceptance) | Thirty entries before the change and thirty afterwards | [Plans](../../mocks/pages/plans/limit.html) · Desktop, limit |
| 05:05.250–05:36.800 | [12](slides.html#12) · [Picks follow the new hour](script.md#acceptance) | Check that Tuesday’s outing leaves time to get back | [Ahead](../../mocks/pages/ahead/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 13 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-025 · Plan fields and validation](../../specs/L2.md#l2-025-plan-fields-and-validation) | [Create and edit weekly plans](../../detailed-designs/plans/create-and-edit-weekly-plans/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [05](slides.html#5) · 3 → [09](slides.html#9) · 4 → [09](slides.html#9) · 5 → [09](slides.html#9) |
| [L2-026 · Plans API](../../specs/L2.md#l2-026-plans-api) | [Create and edit weekly plans](../../detailed-designs/plans/create-and-edit-weekly-plans/README.md#requirements) | 1 → [07](slides.html#7) · 2 → [10](slides.html#10) · 3 → [10](slides.html#10) · 4 → [10](slides.html#10) |
| [L2-029 · Plan change messages](../../specs/L2.md#l2-029-plan-change-messages) | [Create and edit weekly plans](../../detailed-designs/plans/create-and-edit-weekly-plans/README.md#requirements) | 1 → [06](slides.html#6) · 2 → [06](slides.html#6) · 3 → [06](slides.html#6) · 4 → [12](slides.html#12) |

Music · [Lofi Vibes](https://pixabay.com/music/beautiful-plays-lofi-vibes-113884/) by chill_background on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
