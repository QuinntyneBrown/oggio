# 08 · Add children

Enter each child’s first name, age and interests, one question at a time, for up to 10 children.

**[Narrated video](08-add-children.mp4) · 05:21.000** · 12 scenes · 851 script words

[Slides](slides.html) · [Script](script.md) · [Narration](08-add-children.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:24.537 | [01](slides.html#1) · [Add children](script.md#the-journey) | Give each child their own name, age and interests | [Setup · Child’s name](../../mocks/pages/setup-child-name/default.html) · Phone, default |
| 00:24.537–00:52.255 | [02](slides.html#2) · [Leo is eight and Ada is five](script.md#the-journey) | Both ages matter when the family goes out together | [Household](../../mocks/pages/household/default.html) · Desktop, default |
| 00:52.255–01:17.645 | [03](slides.html#3) · [A question just for Leo](script.md#the-experience) | The saved first name carries into the following questions | [Setup · Child’s age](../../mocks/pages/setup-child-age/default.html) · Phone, default |
| 01:17.645–01:42.612 | [04](slides.html#4) · [Now it’s Ada’s turn](script.md#the-experience) | Yes opens a fresh round of questions for the next child | [Setup · Child’s name](../../mocks/pages/setup-child-name/next.html) · Tablet, next |
| 01:42.612–02:09.336 | [05](slides.html#5) · [One child at a time](script.md#design-system) | The Children section stays current across both rounds | [Setup · Child’s age](../../mocks/pages/setup-child-age/default.html) · Desktop, default |
| 02:09.336–02:35.953 | [06](slides.html#6) · [Several interests can fit](script.md#design-system) | Each choice keeps its own pressed state | [Chip group](../../design-system/components/chip-group.html) · Component |
| 02:35.953–03:01.952 | [07](slides.html#7) · [Separate answers for each child](script.md#implementation) | Keep names, ages and selections with the right person | [Validate a family member](../../detailed-designs/household/record-household-members/diagrams/sequence-validate-a-family-member.png) · [UML](../../detailed-designs/household/record-household-members/diagrams/sequence-validate-a-family-member.puml) |
| 03:01.952–03:29.829 | [08](slides.html#8) · [Fifteen choices](script.md#implementation) | Show nine first and reveal six more on request | [Toggle and submit interests](../../detailed-designs/household/select-interests/diagrams/sequence-toggle-and-submit-interests.png) · [UML](../../detailed-designs/household/select-interests/diagrams/sequence-toggle-and-submit-interests.puml) |
| 03:29.829–03:58.344 | [09](slides.html#9) · [Zero is a valid age](script.md#exceptions) | A child’s age runs from birth through seventeen | [Setup · Child’s age](../../mocks/pages/setup-child-age/invalid.html) · Phone, invalid |
| 03:58.344–04:25.513 | [10](slides.html#10) · [At the tenth child](script.md#exceptions) | Only No is available and the server enforces the limit | [Setup · Another child](../../mocks/pages/setup-child-more/limit.html) · Dark phone, limit |
| 04:25.513–04:51.550 | [11](slides.html#11) · [Check the saved selection](script.md#acceptance) | An interest from More must be visible on return | [Setup · Child’s interests](../../mocks/pages/setup-child-interests/default.html) · Desktop, default |
| 04:51.550–05:21.012 | [12](slides.html#12) · [An outing that fits everyone](script.md#acceptance) | The ages allow storytime and Ada’s interests explain the pick | [Today](../../mocks/pages/today/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 11 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-014 · Ages](../../specs/L2.md#l2-014-ages) | [Record household members](../../detailed-designs/household/record-household-members/README.md#requirements) | 1 → [09](slides.html#9) · 2 → [09](slides.html#9) · 3 → [05](slides.html#5) · 4 → [09](slides.html#9) |
| [L2-015 · Interests](../../specs/L2.md#l2-015-interests) | [Select interests](../../detailed-designs/household/select-interests/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [11](slides.html#11) · 3 → [10](slides.html#10) · 4 → [10](slides.html#10) |
| [L2-016 · Children](../../specs/L2.md#l2-016-children) | [Record household members](../../detailed-designs/household/record-household-members/README.md#requirements) | 1 → [04](slides.html#4) · 2 → [10](slides.html#10) · 3 → [07](slides.html#7) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
