# 27 · About you

Enter your first name and who’s at home.

**[Narrated video](27-about-you.mp4) · 05:15.433** · 12 scenes · 813 script words

[Slides](slides.html) · [Script](script.md) · [Narration](27-about-you.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:24.159 | [01](slides.html#1) · [About you](script.md#the-journey) | A first name and one choice shape the next question | [Setup · First name](../../mocks/pages/setup-about/empty.html) · Phone, empty |
| 00:24.159–00:47.850 | [02](slides.html#2) · [Maya’s household](script.md#the-journey) | Choosing a partner and kids puts the partner first | [Setup · Who’s at home](../../mocks/pages/setup-about/default.html) · Tablet, default |
| 00:47.850–01:12.735 | [03](slides.html#3) · [A name for the greeting](script.md#the-experience) | The visible label stays when the example disappears | [Setup · First name](../../mocks/pages/setup-about/default.html) · Phone, default |
| 01:12.735–01:37.078 | [04](slides.html#4) · [Four complete answers](script.md#the-experience) | One choice describes everyone at home | [Setup · Who’s at home](../../mocks/pages/setup-about/default.html) · Phone, default |
| 01:37.078–02:02.111 | [05](slides.html#5) · [Keep the spelling visible](script.md#design-system) | Read only while saving · Editable after a rejection | [Text field](../../design-system/components/text-field.html) · Component |
| 02:02.111–02:28.584 | [06](slides.html#6) · [The whole card selects](script.md#design-system) | One column on phones · Two columns from 576 pixels | [Option card](../../design-system/components/option-card.html) · Component |
| 02:28.584–02:57.425 | [07](slides.html#7) · [Save the first name](script.md#implementation) | Trim outside spaces and check for at least one letter | [Choose a household shape](../../detailed-designs/household/record-household-members/diagrams/sequence-choose-a-household-shape.png) · [UML](../../detailed-designs/household/record-household-members/diagrams/sequence-choose-a-household-shape.puml) |
| 02:57.425–03:24.061 | [08](slides.html#8) · [Follow the people at home](script.md#implementation) | The saved choice determines which questions apply | [Rebuild the path](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-rebuild-the-path.png) · [UML](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-rebuild-the-path.puml) |
| 03:24.061–03:49.540 | [09](slides.html#9) · [A blank first answer](script.md#exceptions) | Explain what to enter before sending a request | [Setup · First name](../../mocks/pages/setup-about/invalid.html) · Phone, invalid |
| 03:49.540–04:18.093 | [10](slides.html#10) · [An unfamiliar choice](script.md#exceptions) | Only the four household options are valid | [Setup · Who’s at home](../../mocks/pages/setup-about/invalid.html) · Phone, invalid |
| 04:18.093–04:44.293 | [11](slides.html#11) · [Check every route](script.md#acceptance) | Verify the next question for each household shape | [Setup · Who’s at home](../../mocks/pages/setup-about/default.html) · Desktop, default |
| 04:44.293–05:15.426 | [12](slides.html#12) · [Questions that fit](script.md#acceptance) | A parent with kids goes straight to the first child | [Setup · Child’s name](../../mocks/pages/setup-children/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 8 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-012 · First name](../../specs/L2.md#l2-012-first-name) | [Record household members](../../detailed-designs/household/record-household-members/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [09](slides.html#9) · 3 → [10](slides.html#10) · 4 → [11](slides.html#11) · 5 → [09](slides.html#9) |
| [L2-013 · Who's at home](../../specs/L2.md#l2-013-whos-at-home) | [Record household members](../../detailed-designs/household/record-household-members/README.md#requirements) | 1 → [06](slides.html#6) · 2 → [10](slides.html#10) · 3 → [10](slides.html#10) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
