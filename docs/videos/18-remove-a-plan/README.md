# 18 · Remove a plan

Confirm removing a weekly plan, with Undo.

**[Music preview](18-remove-a-plan.preview.mp4) · 05:35.200** · 12 scenes · 814 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:26.550 | [01](slides.html#1) · [Remove a plan](script.md#the-journey) | Free a weekly slot with a short chance to bring it back | [Remove plan](../../mocks/dialogs/remove-plan/default.html) · Phone, default |
| 00:26.550–00:51.900 | [02](slides.html#2) · [Swimming season ends](script.md#the-journey) | Leo’s Tuesday lesson is the only plan to remove | [Plans](../../mocks/pages/plans/default.html) · Desktop, default |
| 00:51.900–01:18.450 | [03](slides.html#3) · [Choose the right entry](script.md#the-experience) | Check Leo, Tuesday and the pool before opening confirmation | [Add or change a plan](../../mocks/dialogs/plan-editor/edit.html) · Phone, edit |
| 01:18.450–01:47.000 | [04](slides.html#4) · [A brief chance to undo](script.md#the-experience) | Keep it cancels first · Undo restores after removal | [Plan message](../../mocks/notifications/plan-toast/with-action.html) · Phone, with-action |
| 01:47.000–02:15.150 | [05](slides.html#5) · [A specific question](script.md#design-system) | Name the lesson and the slot that will become available | [Dialog](../../design-system/components/dialog.html) · Component |
| 02:15.150–02:43.300 | [06](slides.html#6) · [An action tied to Swimming](script.md#design-system) | Keep Undo beside the plan it can restore | [Toast](../../design-system/components/toast.html) · Component |
| 02:43.300–03:10.650 | [07](slides.html#7) · [Wait for the server](script.md#implementation) | The saved row stays visible until deletion succeeds | [Confirm removal](../../detailed-designs/plans/remove-and-restore-a-plan/diagrams/sequence-confirm-removal.png) · [UML](../../detailed-designs/plans/remove-and-restore-a-plan/diagrams/sequence-confirm-removal.puml) |
| 03:10.650–03:38.800 | [08](slides.html#8) · [Same lesson, fresh identifier](script.md#implementation) | Recreate the original fields once within 4.5 seconds | [Undo removal](../../detailed-designs/plans/remove-and-restore-a-plan/diagrams/sequence-undo-removal.png) · [UML](../../detailed-designs/plans/remove-and-restore-a-plan/diagrams/sequence-undo-removal.puml) |
| 03:38.800–04:06.550 | [09](slides.html#9) · [When a change fails](script.md#exceptions) | Keep a rejected removal visible and refresh after a failed Undo | [Remove plan](../../mocks/dialogs/remove-plan/failed.html) · Dark phone, failed |
| 04:06.550–04:34.700 | [10](slides.html#10) · [A different rule in setup](script.md#exceptions) | While building the first schedule, remove directly from the editor | [Setup · Weekly plans](../../mocks/pages/setup-plans/default.html) · Tablet, default |
| 04:34.700–05:03.250 | [11](slides.html#11) · [One request at a time](script.md#acceptance) | Test Keep it, a delayed response and two quick Undo presses | [Remove plan](../../mocks/dialogs/remove-plan/busy.html) · Phone, busy |
| 05:03.250–05:35.200 | [12](slides.html#12) · [Tuesday is free again](script.md#acceptance) | Ballet and Mass stay in place while picks can use Leo’s old slot | [Plan message](../../mocks/notifications/plan-toast/with-action.html) · Dark phone, with-action |

## Requirements and detailed designs

This journey covers 4 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-028 · Remove a plan with confirm and Undo](../../specs/L2.md#l2-028-remove-a-plan-with-confirm-and-undo) | [Remove and restore a plan](../../detailed-designs/plans/remove-and-restore-a-plan/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [04](slides.html#4) · 3 → [08](slides.html#8) · 4 → [10](slides.html#10) |

Music · [Galaxy](https://pixabay.com/music/beats-lo-fi-hip-hop-galaxy-132921/) by Alex-Productions on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
