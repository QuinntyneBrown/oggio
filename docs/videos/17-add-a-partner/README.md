# 17 · Add a partner

Enter your partner’s first name, age and interests, one question at a time.

**[Music preview](17-add-a-partner.preview.mp4) · 05:32.800** · 12 scenes · 808 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:26.150 | [01](slides.html#1) · [Add a partner](script.md#the-journey) | Three questions bring a second adult’s interests into the household | [Setup · Partner’s name](../../mocks/pages/setup-partner-name/default.html) · Phone, default |
| 00:26.150–00:53.100 | [02](slides.html#2) · [Maya’s family of four](script.md#the-journey) | The household choice adds partner questions before children | [Setup · Who’s at home](../../mocks/pages/setup-home/default.html) · Desktop, default |
| 00:53.100–01:18.850 | [03](slides.html#3) · [First name, then age](script.md#the-experience) | Luca’s saved name appears in the next question | [Setup · Partner’s age](../../mocks/pages/setup-partner-age/default.html) · Phone, default |
| 01:18.850–01:46.200 | [04](slides.html#4) · [Music, cooking and cycling](script.md#the-experience) | More reveals six additional interests | [Setup · Partner’s interests](../../mocks/pages/setup-partner-interests/more.html) · Tablet, more |
| 01:46.200–02:13.550 | [05](slides.html#5) · [One section, three screens](script.md#design-system) | Your partner stays active as each answer is saved | [Onboarding shell](../../design-system/components/onboarding-shell.html) · Component |
| 02:13.550–02:42.100 | [06](slides.html#6) · [Keep every choice visible](script.md#design-system) | Show previously selected interests even before More opens | [Chip group](../../design-system/components/chip-group.html) · Component |
| 02:42.100–03:10.650 | [07](slides.html#7) · [Who comes next?](script.md#implementation) | The partner branch continues to children or faith | [Choose a household shape](../../detailed-designs/household/record-household-members/diagrams/sequence-choose-a-household-shape.png) · [UML](../../detailed-designs/household/record-household-members/diagrams/sequence-choose-a-household-shape.puml) |
| 03:10.650–03:38.800 | [08](slides.html#8) · [A shared list of 15](script.md#implementation) | The same catalogue connects Luca’s choices to local activities | [Toggle and submit interests](../../detailed-designs/household/select-interests/diagrams/sequence-toggle-and-submit-interests.png) · [UML](../../detailed-designs/household/select-interests/diagrams/sequence-toggle-and-submit-interests.puml) |
| 03:38.800–04:07.750 | [09](slides.html#9) · [Check the first name](script.md#exceptions) | Trim the edges and require a letter within 40 characters | [Setup · Partner’s name](../../mocks/pages/setup-partner-name/invalid.html) · Phone, invalid |
| 04:07.750–04:35.500 | [10](slides.html#10) · [At least one interest](script.md#exceptions) | Explain a rejected choice and preserve the draft | [Setup · Partner’s interests](../../mocks/pages/setup-partner-interests/invalid.html) · Dark phone, invalid |
| 04:35.500–05:02.450 | [11](slides.html#11) · [Reopen Luca’s answers](script.md#acceptance) | Live music, Cooking and Cycling remain selected | [Setup · Partner’s interests](../../mocks/pages/setup-partner-interests/default.html) · Phone, default |
| 05:02.450–05:32.800 | [12](slides.html#12) · [A household that fits](script.md#acceptance) | Each person’s details follow the chosen household | [Household](../../mocks/pages/household/default.html) · Desktop, default |

## Requirements and detailed designs

This journey covers 18 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-005 · Question path](../../specs/L2.md#l2-005-question-path) | [Navigate setup questions](../../detailed-designs/onboarding/navigate-setup-questions/README.md#requirements) | 1 → [12](slides.html#12) · 2 → [07](slides.html#7) · 3 → [12](slides.html#12) · 4 → [07](slides.html#7) · 5 → [07](slides.html#7) |
| [L2-012 · First name](../../specs/L2.md#l2-012-first-name) | [Record household members](../../detailed-designs/household/record-household-members/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [03](slides.html#3) · 3 → [09](slides.html#9) · 4 → [11](slides.html#11) · 5 → [03](slides.html#3) |
| [L2-014 · Ages](../../specs/L2.md#l2-014-ages) | [Record household members](../../detailed-designs/household/record-household-members/README.md#requirements) | 1 → [09](slides.html#9) · 2 → [09](slides.html#9) · 3 → [09](slides.html#9) · 4 → [09](slides.html#9) |
| [L2-015 · Interests](../../specs/L2.md#l2-015-interests) | [Select interests](../../detailed-designs/household/select-interests/README.md#requirements) | 1 → [06](slides.html#6) · 2 → [06](slides.html#6) · 3 → [10](slides.html#10) · 4 → [10](slides.html#10) |

Music · [Lofi Vibes](https://pixabay.com/music/beautiful-plays-lofi-vibes-113884/) by chill_background on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
