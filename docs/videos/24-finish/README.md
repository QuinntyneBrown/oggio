# 24 · Finish

Complete setup and land on Today with a welcome message.

**[Music preview](24-finish.preview.mp4) · 05:34.400** · 12 scenes · 812 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:27.350 | [01](slides.html#1) · [Finish](script.md#the-journey) | Reach Today with every saved plan intact | [Setup · Weekly plans](../../mocks/pages/setup-plans/default.html) · Phone, default |
| 00:27.350–00:55.100 | [02](slides.html#2) · [Three commitments in one week](script.md#the-journey) | Leo swims on Tuesday · Ada dances on Saturday | [Setup · Weekly plans](../../mocks/pages/setup-plans/default.html) · Desktop, default |
| 00:55.100–01:21.250 | [03](slides.html#3) · [One more plan](script.md#the-experience) | The same editor serves setup and later changes | [Add or change a plan](../../mocks/dialogs/plan-editor/default.html) · Phone, default |
| 01:21.250–01:49.800 | [04](slides.html#4) · [An empty week counts](script.md#the-experience) | The main action makes finishing without plans explicit | [Setup · Weekly plans](../../mocks/pages/setup-plans/empty.html) · Phone, empty |
| 01:49.800–02:18.350 | [05](slides.html#5) · [Check the routine](script.md#design-system) | Who goes, when to arrive and where to be | [Plan row](../../design-system/components/plan-row.html) · Component |
| 02:18.350–02:45.300 | [06](slides.html#6) · [A personal welcome](script.md#design-system) | A short announcement leaves Today ready to explore | [Toast](../../design-system/components/toast.html) · Component |
| 02:45.300–03:13.050 | [07](slides.html#7) · [An empty completion marker](script.md#implementation) | Saved plans live separately from the final answer | [Complete the final step](../../detailed-designs/plans/finish-setup-with-plans/diagrams/sequence-complete-the-final-step.png) · [UML](../../detailed-designs/plans/finish-setup-with-plans/diagrams/sequence-complete-the-final-step.puml) |
| 03:13.050–03:40.800 | [08](slides.html#8) · [First arrival on Today](script.md#implementation) | The welcome is queued once and consumed in memory | [Consume pending notices](../../detailed-designs/today/display-daily-picks/diagrams/sequence-consume-pending-notices.png) · [UML](../../detailed-designs/today/display-daily-picks/diagrams/sequence-consume-pending-notices.puml) |
| 03:40.800–04:08.950 | [09](slides.html#9) · [Let the last edit settle](script.md#exceptions) | A pending save keeps Finish from racing ahead | [Setup · Weekly plans](../../mocks/pages/setup-plans/submitting.html) · Phone, submitting |
| 04:08.950–04:36.300 | [10](slides.html#10) · [A later visit](script.md#exceptions) | The plan change notice offers a link to the week | [Today message](../../mocks/notifications/today-toast/info.html) · Phone, info |
| 04:36.300–05:03.650 | [11](slides.html#11) · [Finish with or without plans](script.md#acceptance) | Compare saved plans before and after completing setup | [Setup · Weekly plans](../../mocks/pages/setup-plans/empty.html) · Tablet, empty |
| 05:03.650–05:34.400 | [12](slides.html#12) · [Maya is ready for Today](script.md#acceptance) | One welcome, then straight to the picks on reload | [Today message](../../mocks/notifications/today-toast/success.html) · Dark phone, success |

## Requirements and detailed designs

This journey covers 5 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-030 · Plans during setup](../../specs/L2.md#l2-030-plans-during-setup) | [Finish setup with plans](../../detailed-designs/plans/finish-setup-with-plans/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [04](slides.html#4) · 3 → [07](slides.html#7) |
| [L2-038 · Today messages](../../specs/L2.md#l2-038-today-messages) | [Display daily picks](../../detailed-designs/today/display-daily-picks/README.md#requirements) | 1 → [06](slides.html#6) · 2 → [10](slides.html#10) |

Music · [Galaxy](https://pixabay.com/music/beats-lo-fi-hip-hop-galaxy-132921/) by Alex-Productions on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
