# 23 · Keep a draft

Reload the current question without losing an unfinished answer.

**[Music preview](23-keep-a-draft.preview.mp4) · 05:33.200** · 12 scenes · 809 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:28.550 | [01](slides.html#1) · [Keep a draft](script.md#the-journey) | An unfinished answer survives a refresh in the same tab | [Setup · First name](../../mocks/pages/setup-name/default.html) · Phone, default |
| 00:28.550–00:55.900 | [02](slides.html#2) · [Two letters before a pause](script.md#the-journey) | Type M and A · Reload before continuing | [Setup · First name](../../mocks/pages/setup-name/empty.html) · Phone, empty |
| 00:55.900–01:22.850 | [03](slides.html#3) · [Finish the name](script.md#the-experience) | The next two letters complete the restored value | [Setup · First name](../../mocks/pages/setup-name/default.html) · Tablet, default |
| 01:22.850–01:49.400 | [04](slides.html#4) · [Leo changes his mind](script.md#the-experience) | Turn a chip off and check it stays off after refresh | [Setup · Child’s interests](../../mocks/pages/setup-child-interests/default.html) · Phone, default |
| 01:49.400–02:17.550 | [05](slides.html#5) · [A label that stays visible](script.md#design-system) | Restore the answer as an editable value | [Text field](../../design-system/components/text-field.html) · Component |
| 02:17.550–02:44.900 | [06](slides.html#6) · [Hear the selection](script.md#design-system) | Pressed states and check marks should agree | [Chip group](../../design-system/components/chip-group.html) · Component |
| 02:44.900–03:13.050 | [07](slides.html#7) · [One draft per question](script.md#implementation) | Text changes and chip toggles update session storage | [Restore a draft](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-restore-a-draft.png) · [UML](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-restore-a-draft.puml) |
| 03:13.050–03:40.000 | [08](slides.html#8) · [Clearing counts as an edit](script.md#implementation) | An empty draft takes priority over an older answer | [Setup · Child’s interests](../../mocks/pages/setup-child-interests/default.html) · Dark phone, default |
| 03:40.000–04:07.350 | [09](slides.html#9) · [Wait for a successful save](script.md#exceptions) | Clear only the draft for the accepted question | [Submit an answer](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-submit-an-answer.png) · [UML](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-submit-an-answer.puml) |
| 04:07.350–04:34.700 | [10](slides.html#10) · [The answer stays put](script.md#exceptions) | Retry with the value that survived the failed save | [Setup · First name](../../mocks/pages/setup-name/error.html) · Phone, error |
| 04:34.700–05:01.250 | [11](slides.html#11) · [Inspect the pending draft](script.md#acceptance) | A single successful response completes the handoff | [Setup · First name](../../mocks/pages/setup-name/submitting.html) · Desktop, submitting |
| 05:01.250–05:33.200 | [12](slides.html#12) · [A fresh tab remembers progress](script.md#acceptance) | Saved answers survive · Unsent edits end with the tab | [Welcome](../../mocks/pages/welcome/resume.html) · Dark phone, resume |

## Requirements and detailed designs

This journey covers 4 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-008 · Drafts](../../specs/L2.md#l2-008-drafts) | [Save and restore answers](../../detailed-designs/onboarding/save-and-restore-answers/README.md#requirements) | 1 → [02](slides.html#2) · 2 → [11](slides.html#11) · 3 → [04](slides.html#4) · 4 → [12](slides.html#12) |

Music · [Lofi Vibes](https://pixabay.com/music/beautiful-plays-lofi-vibes-113884/) by chill_background on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
