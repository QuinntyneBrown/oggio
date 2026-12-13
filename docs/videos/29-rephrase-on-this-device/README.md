# 29 · Rephrase on this device

Request different wording without sending family details off your device.

**[Narrated video](29-rephrase-on-this-device.mp4) · 05:15.467** · 12 scenes · 811 script words

[Slides](slides.html) · [Script](script.md) · [Narration](29-rephrase-on-this-device.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:27.840 | [01](slides.html#1) · [Rephrase on this device](script.md#the-journey) | A new explanation without sending family details away | [Today](../../mocks/pages/today/default.html) · Phone, default |
| 00:27.840–00:54.390 | [02](slides.html#2) · [Ada’s trip after ballet](script.md#the-journey) | Storytime at eleven · Six minutes by car | [Today](../../mocks/pages/today/one.html) · Desktop, one |
| 00:54.390–01:19.810 | [03](slides.html#3) · [A change to one sentence](script.md#the-experience) | The other pick and the library facts stay in place | [Today](../../mocks/pages/today/rephrased.html) · Tablet, rephrased |
| 01:19.810–01:43.421 | [04](slides.html#4) · [When English is unavailable](script.md#the-experience) | The standard wording works on its own | [Check readiness](../../detailed-designs/rephrasing/offer-on-device-rephrasing/diagrams/sequence-check-readiness.png) · [UML](../../detailed-designs/rephrasing/offer-on-device-rephrasing/diagrams/sequence-check-readiness.puml) |
| 01:43.421–02:08.729 | [05](slides.html#5) · [The reason beside the facts](script.md#design-system) | Keep the listing link prominent and verification separate | [Pick card](../../design-system/components/pick-card.html) · Component |
| 02:08.729–02:33.174 | [06](slides.html#6) · [A warning without a detour](script.md#design-system) | Announce a failed rewrite and leave the card available | [Toast](../../design-system/components/toast.html) · Component |
| 02:33.174–03:01.204 | [07](slides.html#7) · [Leave the code until needed](script.md#implementation) | Load the local implementation only when the visitor asks | [Check deferred loading](../../detailed-designs/performance/enforce-bundle-budgets/diagrams/sequence-check-deferred-loading.png) · [UML](../../detailed-designs/performance/enforce-bundle-budgets/diagrams/sequence-check-deferred-loading.puml) |
| 03:01.204–03:28.691 | [08](slides.html#8) · [Check again on activation](script.md#implementation) | Use the installed model and release the session afterward | [Activate local wording](../../detailed-designs/rephrasing/offer-on-device-rephrasing/diagrams/sequence-activate-local-wording.png) · [UML](../../detailed-designs/rephrasing/offer-on-device-rephrasing/diagrams/sequence-activate-local-wording.puml) |
| 03:28.691–03:54.372 | [09](slides.html#9) · [One short line of text](script.md#exceptions) | 135 characters at most · Keep the same digits in order | [Validate a reply](../../detailed-designs/rephrasing/validate-rephrased-reasons/diagrams/sequence-validate-a-reply.png) · [UML](../../detailed-designs/rephrasing/validate-rephrased-reasons/diagrams/sequence-validate-a-reply.puml) |
| 03:54.372–04:20.418 | [10](slides.html#10) · [When the reply falls short](script.md#exceptions) | A missing travel word or a six second timeout keeps the original | [Today message](../../mocks/notifications/today-toast/warning.html) · Dark phone, warning |
| 04:20.418–04:47.080 | [11](slides.html#11) · [Check what stays local](script.md#acceptance) | No model download and no outbound request for a rewrite | [Today](../../mocks/pages/today/rephrasing.html) · Desktop, rephrasing |
| 04:47.080–05:15.455 | [12](slides.html#12) · [Same outing, fresh wording](script.md#acceptance) | A revised explanation leaves Maya’s plans and picks intact | [Today](../../mocks/pages/today/rephrased.html) · Dark phone, rephrased |

## Requirements and detailed designs

This journey covers 5 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-073 · Rephrase availability](../../specs/L2.md#l2-073-rephrase-availability) | [Offer on-device rephrasing](../../detailed-designs/rephrasing/offer-on-device-rephrasing/README.md#requirements) | 1 → [07](slides.html#7) · 2 → [07](slides.html#7) · 3 → [08](slides.html#8) |
| [L2-074 · Rephrase safeguards](../../specs/L2.md#l2-074-rephrase-safeguards) | [Validate rephrased reasons](../../detailed-designs/rephrasing/validate-rephrased-reasons/README.md#requirements) | 1 → [09](slides.html#9) · 2 → [10](slides.html#10) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
