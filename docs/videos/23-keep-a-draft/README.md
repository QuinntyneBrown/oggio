# 23 · Keep a draft

Reload the current question without losing an unfinished answer.

**[Narrated video](23-keep-a-draft.mp4) · 05:15.433** · 12 scenes · 809 script words

[Slides](slides.html) · [Script](script.md) · [Narration](23-keep-a-draft.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:24.960 | [01](slides.html#1) · [Keep a draft](script.md#the-journey) | An unfinished answer survives a refresh in the same tab | [Setup · First name](../../mocks/pages/setup-name/default.html) · Phone, default |
| 00:24.960–00:48.829 | [02](slides.html#2) · [Two letters before a pause](script.md#the-journey) | Type M and A · Reload before continuing | [Setup · First name](../../mocks/pages/setup-name/empty.html) · Phone, empty |
| 00:48.829–01:13.010 | [03](slides.html#3) · [Finish the name](script.md#the-experience) | The next two letters complete the restored value | [Setup · First name](../../mocks/pages/setup-name/default.html) · Tablet, default |
| 01:13.010–01:39.860 | [04](slides.html#4) · [Leo changes his mind](script.md#the-experience) | Turn a chip off and check it stays off after refresh | [Setup · Child’s interests](../../mocks/pages/setup-child-interests/default.html) · Phone, default |
| 01:39.860–02:06.418 | [05](slides.html#5) · [A label that stays visible](script.md#design-system) | Restore the answer as an editable value | [Text field](../../design-system/components/text-field.html) · Component |
| 02:06.418–02:30.409 | [06](slides.html#6) · [Hear the selection](script.md#design-system) | Pressed states and check marks should agree | [Chip group](../../design-system/components/chip-group.html) · Component |
| 02:30.409–02:58.963 | [07](slides.html#7) · [One draft per question](script.md#implementation) | Text changes and chip toggles update session storage | [Restore a draft](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-restore-a-draft.png) · [UML](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-restore-a-draft.puml) |
| 02:58.963–03:25.051 | [08](slides.html#8) · [Clearing counts as an edit](script.md#implementation) | An empty draft takes priority over an older answer | [Setup · Child’s interests](../../mocks/pages/setup-child-interests/default.html) · Dark phone, default |
| 03:25.051–03:51.502 | [09](slides.html#9) · [Wait for a successful save](script.md#exceptions) | Clear only the draft for the accepted question | [Submit an answer](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-submit-an-answer.png) · [UML](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-submit-an-answer.puml) |
| 03:51.502–04:19.247 | [10](slides.html#10) · [The answer stays put](script.md#exceptions) | Retry with the value that survived the failed save | [Setup · First name](../../mocks/pages/setup-name/error.html) · Phone, error |
| 04:19.247–04:45.032 | [11](slides.html#11) · [Inspect the pending draft](script.md#acceptance) | A single successful response completes the handoff | [Setup · First name](../../mocks/pages/setup-name/submitting.html) · Desktop, submitting |
| 04:45.032–05:15.436 | [12](slides.html#12) · [A fresh tab remembers progress](script.md#acceptance) | Saved answers survive · Unsent edits end with the tab | [Welcome](../../mocks/pages/welcome/resume.html) · Dark phone, resume |

## Requirements and detailed designs

This journey covers 4 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-008 · Drafts](../../specs/L2.md#l2-008-drafts) | [Save and restore answers](../../detailed-designs/onboarding/save-and-restore-answers/README.md#requirements) | 1 → [02](slides.html#2) · 2 → [11](slides.html#11) · 3 → [04](slides.html#4) · 4 → [12](slides.html#12) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
