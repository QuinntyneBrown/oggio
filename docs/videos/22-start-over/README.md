# 22 · Start over

Discard an unfinished setup and begin again.

**[Music preview](22-start-over.preview.mp4) · 05:32.000** · 12 scenes · 806 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:26.950 | [01](slides.html#1) · [Start over](script.md#the-journey) | A fresh household begins with an empty first name | [Welcome](../../mocks/pages/welcome/resume.html) · Phone, resume |
| 00:26.950–00:54.300 | [02](slides.html#2) · [A shared tablet](script.md#the-journey) | Maya’s saved answers and unfinished drafts both matter | [Welcome](../../mocks/pages/welcome/resume.html) · Desktop, resume |
| 00:54.300–01:21.650 | [03](slides.html#3) · [Recognize the stopping point](script.md#the-experience) | The quoted question helps identify the setup | [Welcome](../../mocks/pages/welcome/resume.html) · Phone, resume |
| 01:21.650–01:49.000 | [04](slides.html#4) · [A hint in an empty field](script.md#the-experience) | The example name disappears as soon as someone types | [Setup · First name](../../mocks/pages/setup-name/empty.html) · Phone, empty |
| 01:49.000–02:16.750 | [05](slides.html#5) · [Two choices on return](script.md#design-system) | Carry on has priority · Start over stays within reach | [Welcome screen](../../design-system/components/welcome-screen.html) · Component |
| 02:16.750–02:44.500 | [06](slides.html#6) · [Keep the error visible](script.md#design-system) | A failed deletion leaves the original setup available | [Alert](../../design-system/components/alert.html) · Component |
| 02:44.500–03:12.250 | [07](slides.html#7) · [Wait for the deletion](script.md#implementation) | The server expires the cookie and removes the record | [Erase the private row](../../detailed-designs/privacy/delete-a-household/diagrams/sequence-erase-the-private-row.png) · [UML](../../detailed-designs/privacy/delete-a-household/diagrams/sequence-erase-the-private-row.puml) |
| 03:12.250–03:39.600 | [08](slides.html#8) · [Clear drafts before creation](script.md#implementation) | Remove every draft key and preserve unrelated entries | [Replace an unfinished household](../../detailed-designs/onboarding/restart-setup/diagrams/sequence-replace-an-unfinished-household.png) · [UML](../../detailed-designs/onboarding/restart-setup/diagrams/sequence-replace-an-unfinished-household.puml) |
| 03:39.600–04:07.350 | [09](slides.html#9) · [A failed first request](script.md#exceptions) | Keep both actions available for recovery | [Welcome](../../mocks/pages/welcome/error.html) · Dark phone, error |
| 04:07.350–04:35.100 | [10](slides.html#10) · [A different destination](script.md#exceptions) | Deletion from Household has its own one-time confirmation | [Welcome](../../mocks/pages/welcome/deleted.html) · Phone, deleted |
| 04:35.100–05:01.650 | [11](slides.html#11) · [Test the request order](script.md#acceptance) | Hold the delete response and check the drafts are still there | [Welcome](../../mocks/pages/welcome/resume.html) · Tablet, resume |
| 05:01.650–05:32.000 | [12](slides.html#12) · [A clean first question](script.md#acceptance) | After a reload the old household’s answers stay gone | [Setup · First name](../../mocks/pages/setup-name/empty.html) · Dark phone, empty |

## Requirements and detailed designs

This journey covers 2 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-003 · Start over](../../specs/L2.md#l2-003-start-over) | [Restart setup](../../detailed-designs/onboarding/restart-setup/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [06](slides.html#6) |

Music · [Galaxy](https://pixabay.com/music/beats-lo-fi-hip-hop-galaxy-132921/) by Alex-Productions on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
