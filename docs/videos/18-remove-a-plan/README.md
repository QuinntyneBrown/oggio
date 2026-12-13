# 18 · Remove a plan

Confirm removing a weekly plan, with Undo.

**[Narrated video](18-remove-a-plan.mp4) · 05:15.467** · 12 scenes · 814 script words

[Slides](slides.html) · [Script](script.md) · [Narration](18-remove-a-plan.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:23.197 | [01](slides.html#1) · [Remove a plan](script.md#the-journey) | Free a weekly slot with a short chance to bring it back | [Remove plan](../../mocks/dialogs/remove-plan/default.html) · Phone, default |
| 00:23.197–00:47.677 | [02](slides.html#2) · [Swimming season ends](script.md#the-journey) | Leo’s Tuesday lesson is the only plan to remove | [Plans](../../mocks/pages/plans/default.html) · Desktop, default |
| 00:47.677–01:15.407 | [03](slides.html#3) · [Choose the right entry](script.md#the-experience) | Check Leo, Tuesday and the pool before opening confirmation | [Add or change a plan](../../mocks/dialogs/plan-editor/edit.html) · Phone, edit |
| 01:15.407–01:41.328 | [04](slides.html#4) · [A brief chance to undo](script.md#the-experience) | Keep it cancels first · Undo restores after removal | [Plan message](../../mocks/notifications/plan-toast/with-action.html) · Phone, with-action |
| 01:41.328–02:05.325 | [05](slides.html#5) · [A specific question](script.md#design-system) | Name the lesson and the slot that will become available | [Dialog](../../design-system/components/dialog.html) · Component |
| 02:05.325–02:30.484 | [06](slides.html#6) · [An action tied to Swimming](script.md#design-system) | Keep Undo beside the plan it can restore | [Toast](../../design-system/components/toast.html) · Component |
| 02:30.484–02:58.519 | [07](slides.html#7) · [Wait for the server](script.md#implementation) | The saved row stays visible until deletion succeeds | [Confirm removal](../../detailed-designs/plans/remove-and-restore-a-plan/diagrams/sequence-confirm-removal.png) · [UML](../../detailed-designs/plans/remove-and-restore-a-plan/diagrams/sequence-confirm-removal.puml) |
| 02:58.519–03:26.382 | [08](slides.html#8) · [Same lesson, fresh identifier](script.md#implementation) | Recreate the original fields once within 4.5 seconds | [Undo removal](../../detailed-designs/plans/remove-and-restore-a-plan/diagrams/sequence-undo-removal.png) · [UML](../../detailed-designs/plans/remove-and-restore-a-plan/diagrams/sequence-undo-removal.puml) |
| 03:26.382–03:51.776 | [09](slides.html#9) · [When a change fails](script.md#exceptions) | Keep a rejected removal visible and refresh after a failed Undo | [Remove plan](../../mocks/dialogs/remove-plan/failed.html) · Dark phone, failed |
| 03:51.776–04:18.701 | [10](slides.html#10) · [A different rule in setup](script.md#exceptions) | While building the first schedule, remove directly from the editor | [Setup · Weekly plans](../../mocks/pages/setup-plans/default.html) · Tablet, default |
| 04:18.701–04:46.759 | [11](slides.html#11) · [One request at a time](script.md#acceptance) | Test Keep it, a delayed response and two quick Undo presses | [Remove plan](../../mocks/dialogs/remove-plan/busy.html) · Phone, busy |
| 04:46.759–05:15.456 | [12](slides.html#12) · [Tuesday is free again](script.md#acceptance) | Ballet and Mass stay in place while picks can use Leo’s old slot | [Plan message](../../mocks/notifications/plan-toast/with-action.html) · Dark phone, with-action |

## Requirements and detailed designs

This journey covers 4 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-028 · Remove a plan with confirm and Undo](../../specs/L2.md#l2-028-remove-a-plan-with-confirm-and-undo) | [Remove and restore a plan](../../detailed-designs/plans/remove-and-restore-a-plan/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [04](slides.html#4) · 3 → [08](slides.html#8) · 4 → [10](slides.html#10) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
