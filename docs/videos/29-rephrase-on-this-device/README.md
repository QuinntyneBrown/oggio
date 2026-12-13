# 29 · Rephrase on this device

Request different wording without sending family details off your device.

**[Music preview](29-rephrase-on-this-device.preview.mp4) · 05:34.000** · 12 scenes · 811 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:28.550 | [01](slides.html#1) · [Rephrase on this device](script.md#the-journey) | A new explanation without sending family details away | [Today](../../mocks/pages/today/default.html) · Phone, default |
| 00:28.550–00:57.100 | [02](slides.html#2) · [Ada’s trip after ballet](script.md#the-journey) | Storytime at eleven · Six minutes by car | [Today](../../mocks/pages/today/one.html) · Desktop, one |
| 00:57.100–01:24.050 | [03](slides.html#3) · [A change to one sentence](script.md#the-experience) | The other pick and the library facts stay in place | [Today](../../mocks/pages/today/rephrased.html) · Tablet, rephrased |
| 01:24.050–01:51.800 | [04](slides.html#4) · [When English is unavailable](script.md#the-experience) | The standard wording works on its own | [Check readiness](../../detailed-designs/rephrasing/offer-on-device-rephrasing/diagrams/sequence-check-readiness.png) · [UML](../../detailed-designs/rephrasing/offer-on-device-rephrasing/diagrams/sequence-check-readiness.puml) |
| 01:51.800–02:19.150 | [05](slides.html#5) · [The reason beside the facts](script.md#design-system) | Keep the listing link prominent and verification separate | [Pick card](../../design-system/components/pick-card.html) · Component |
| 02:19.150–02:45.700 | [06](slides.html#6) · [A warning without a detour](script.md#design-system) | Announce a failed rewrite and leave the card available | [Toast](../../design-system/components/toast.html) · Component |
| 02:45.700–03:13.050 | [07](slides.html#7) · [Leave the code until needed](script.md#implementation) | Load the local implementation only when the visitor asks | [Check deferred loading](../../detailed-designs/performance/enforce-bundle-budgets/diagrams/sequence-check-deferred-loading.png) · [UML](../../detailed-designs/performance/enforce-bundle-budgets/diagrams/sequence-check-deferred-loading.puml) |
| 03:13.050–03:41.600 | [08](slides.html#8) · [Check again on activation](script.md#implementation) | Use the installed model and release the session afterward | [Activate local wording](../../detailed-designs/rephrasing/offer-on-device-rephrasing/diagrams/sequence-activate-local-wording.png) · [UML](../../detailed-designs/rephrasing/offer-on-device-rephrasing/diagrams/sequence-activate-local-wording.puml) |
| 03:41.600–04:07.750 | [09](slides.html#9) · [One short line of text](script.md#exceptions) | 135 characters at most · Keep the same digits in order | [Validate a reply](../../detailed-designs/rephrasing/validate-rephrased-reasons/diagrams/sequence-validate-a-reply.png) · [UML](../../detailed-designs/rephrasing/validate-rephrased-reasons/diagrams/sequence-validate-a-reply.puml) |
| 04:07.750–04:36.300 | [10](slides.html#10) · [When the reply falls short](script.md#exceptions) | A missing travel word or a six second timeout keeps the original | [Today message](../../mocks/notifications/today-toast/warning.html) · Dark phone, warning |
| 04:36.300–05:03.650 | [11](slides.html#11) · [Check what stays local](script.md#acceptance) | No model download and no outbound request for a rewrite | [Today](../../mocks/pages/today/rephrasing.html) · Desktop, rephrasing |
| 05:03.650–05:34.000 | [12](slides.html#12) · [Same outing, fresh wording](script.md#acceptance) | A revised explanation leaves Maya’s plans and picks intact | [Today](../../mocks/pages/today/rephrased.html) · Dark phone, rephrased |

## Requirements and detailed designs

This journey covers 5 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-073 · Rephrase availability](../../specs/L2.md#l2-073-rephrase-availability) | [Offer on-device rephrasing](../../detailed-designs/rephrasing/offer-on-device-rephrasing/README.md#requirements) | 1 → [07](slides.html#7) · 2 → [07](slides.html#7) · 3 → [08](slides.html#8) |
| [L2-074 · Rephrase safeguards](../../specs/L2.md#l2-074-rephrase-safeguards) | [Validate rephrased reasons](../../detailed-designs/rephrasing/validate-rephrased-reasons/README.md#requirements) | 1 → [09](slides.html#9) · 2 → [10](slides.html#10) |

Music · [Lofi Vibes](https://pixabay.com/music/beautiful-plays-lofi-vibes-113884/) by chill_background on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
