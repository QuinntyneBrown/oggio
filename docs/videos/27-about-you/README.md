# 27 · About you

Enter your first name and who’s at home.

**[Music preview](27-about-you.preview.mp4) · 05:34.800** · 12 scenes · 813 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:28.550 | [01](slides.html#1) · [About you](script.md#the-journey) | A first name and one choice shape the next question | [Setup · First name](../../mocks/pages/setup-name/empty.html) · Phone, empty |
| 00:28.550–00:55.900 | [02](slides.html#2) · [Maya’s household](script.md#the-journey) | Choosing a partner and kids puts the partner first | [Setup · Who’s at home](../../mocks/pages/setup-home/default.html) · Tablet, default |
| 00:55.900–01:23.250 | [03](slides.html#3) · [A name for the greeting](script.md#the-experience) | The visible label stays when the example disappears | [Setup · First name](../../mocks/pages/setup-name/default.html) · Phone, default |
| 01:23.250–01:49.800 | [04](slides.html#4) · [Four complete answers](script.md#the-experience) | One choice describes everyone at home | [Setup · Who’s at home](../../mocks/pages/setup-home/default.html) · Phone, default |
| 01:49.800–02:17.550 | [05](slides.html#5) · [Keep the spelling visible](script.md#design-system) | Read only while saving · Editable after a rejection | [Text field](../../design-system/components/text-field.html) · Component |
| 02:17.550–02:44.900 | [06](slides.html#6) · [The whole card selects](script.md#design-system) | One column on phones · Two columns from 576 pixels | [Option card](../../design-system/components/option-card.html) · Component |
| 02:44.900–03:13.450 | [07](slides.html#7) · [Save the first name](script.md#implementation) | Trim outside spaces and check for at least one letter | [Choose a household shape](../../detailed-designs/household/record-household-members/diagrams/sequence-choose-a-household-shape.png) · [UML](../../detailed-designs/household/record-household-members/diagrams/sequence-choose-a-household-shape.puml) |
| 03:13.450–03:41.600 | [08](slides.html#8) · [Follow the people at home](script.md#implementation) | The saved choice determines which questions apply | [Rebuild the path](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-rebuild-the-path.png) · [UML](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-rebuild-the-path.puml) |
| 03:41.600–04:08.950 | [09](slides.html#9) · [A blank first answer](script.md#exceptions) | Explain what to enter before sending a request | [Setup · First name](../../mocks/pages/setup-name/invalid.html) · Phone, invalid |
| 04:08.950–04:36.300 | [10](slides.html#10) · [An unfamiliar choice](script.md#exceptions) | Only the four household options are valid | [Setup · Who’s at home](../../mocks/pages/setup-home/invalid.html) · Phone, invalid |
| 04:36.300–05:03.650 | [11](slides.html#11) · [Check every route](script.md#acceptance) | Verify the next question for each household shape | [Setup · Who’s at home](../../mocks/pages/setup-home/default.html) · Desktop, default |
| 05:03.650–05:34.800 | [12](slides.html#12) · [Questions that fit](script.md#acceptance) | A parent with kids goes straight to the first child | [Setup · Child’s name](../../mocks/pages/setup-child-name/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 8 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-012 · First name](../../specs/L2.md#l2-012-first-name) | [Record household members](../../detailed-designs/household/record-household-members/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [09](slides.html#9) · 3 → [10](slides.html#10) · 4 → [11](slides.html#11) · 5 → [09](slides.html#9) |
| [L2-013 · Who's at home](../../specs/L2.md#l2-013-whos-at-home) | [Record household members](../../detailed-designs/household/record-household-members/README.md#requirements) | 1 → [06](slides.html#6) · 2 → [10](slides.html#10) · 3 → [10](slides.html#10) |

Music · [Lofi Vibes](https://pixabay.com/music/beautiful-plays-lofi-vibes-113884/) by chill_background on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
