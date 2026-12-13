# 21 · Start

Read what Oggio does and begin without creating an account.

**[Music preview](21-start.preview.mp4) · 05:34.000** · 12 scenes · 811 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:26.950 | [01](slides.html#1) · [Start](script.md#the-journey) | Maya can see what Oggio offers before sharing a name | [Welcome](../../mocks/pages/welcome/default.html) · Phone, default |
| 00:26.950–00:54.300 | [02](slides.html#2) · [A few minutes before pickup](script.md#the-journey) | No account to create · One round of questions | [Welcome](../../mocks/pages/welcome/default.html) · Dark phone, default |
| 00:54.300–01:21.650 | [03](slides.html#3) · [What happens each morning?](script.md#the-experience) | Nearby listings filtered around people and plans | [Welcome](../../mocks/pages/welcome/default.html) · Phone, default |
| 01:21.650–01:48.600 | [04](slides.html#4) · [A preview of a pick](script.md#the-experience) | Storytime at eleven · Free · Six minutes by car | [Welcome](../../mocks/pages/welcome/default.html) · Desktop, default |
| 01:48.600–02:17.150 | [05](slides.html#5) · [Meet the wordmark](script.md#design-system) | The letters and sun dot share one accessible name | [Brand mark](../../design-system/components/brand-mark.html) · Component |
| 02:17.150–02:45.300 | [06](slides.html#6) · [Room for an example](script.md#design-system) | At 768 pixels the illustration moves beside the action | [Welcome screen](../../design-system/components/welcome-screen.html) · Component |
| 02:45.300–03:12.650 | [07](slides.html#7) · [Read the household first](script.md#implementation) | A missing session leads to the first visit screen | [Inspect a returning session](../../detailed-designs/onboarding/welcome-and-resume-a-household/diagrams/sequence-inspect-a-returning-session.png) · [UML](../../detailed-designs/onboarding/welcome-and-resume-a-household/diagrams/sequence-inspect-a-returning-session.puml) |
| 03:12.650–03:41.200 | [08](slides.html#8) · [One tap opens setup](script.md#implementation) | Create once and follow the first step in the response | [Start a new household](../../detailed-designs/onboarding/welcome-and-resume-a-household/diagrams/sequence-start-a-new-household.png) · [UML](../../detailed-designs/onboarding/welcome-and-resume-a-household/diagrams/sequence-start-a-new-household.puml) |
| 03:41.200–04:09.350 | [09](slides.html#9) · [Time to check progress](script.md#exceptions) | Reserve the layout while the saved journey loads | [Welcome](../../mocks/pages/welcome/loading.html) · Phone, loading |
| 04:09.350–04:35.900 | [10](slides.html#10) · [When startup fails](script.md#exceptions) | Retry the check before choosing a destination | [Unavailable](../../mocks/pages/unavailable/default.html) · Phone, default |
| 04:35.900–05:03.250 | [11](slides.html#11) · [One new household](script.md#acceptance) | Two quick taps still lead to a single first question | [Setup · First name](../../mocks/pages/setup-name/empty.html) · Tablet, empty |
| 05:03.250–05:34.000 | [12](slides.html#12) · [Ready to begin](script.md#acceptance) | The first question receives focus after Get started | [Setup · First name](../../mocks/pages/setup-name/empty.html) · Dark phone, empty |

## Requirements and detailed designs

This journey covers 4 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-001 · First-visit welcome](../../specs/L2.md#l2-001-first-visit-welcome) | [Welcome and resume a household](../../detailed-designs/onboarding/welcome-and-resume-a-household/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [08](slides.html#8) · 3 → [05](slides.html#5) · 4 → [04](slides.html#4) |

Music · [Lofi Vibes](https://pixabay.com/music/beautiful-plays-lofi-vibes-113884/) by chill_background on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
