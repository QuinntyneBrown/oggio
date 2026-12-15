# 07 · Change an answer

Review every answer on the Household screen and change any of them.

**[Narrated video](07-change-an-answer.mp4) · 05:15.467** · 12 scenes · 844 script words

[Slides](slides.html) · [Script](script.md) · [Narration](07-change-an-answer.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:23.148 | [01](slides.html#1) · [Change an answer](script.md#the-journey) | Correct one detail and see it reflected in the next picks | [Household](../../mocks/pages/household/default.html) · Phone, default |
| 00:23.148–00:47.925 | [02](slides.html#2) · [Maya’s family at a glance](script.md#the-journey) | People, preferences, area and travel share one summary | [Household](../../mocks/pages/household/default.html) · Desktop, default |
| 00:47.925–01:14.652 | [03](slides.html#3) · [Revisit a preference](script.md#the-experience) | Skipping this question removes the saved choice | [Setup · Faith](../../mocks/pages/setup-faith/default.html) · Phone, default |
| 01:14.652–01:39.516 | [04](slides.html#4) · [An area Maya recognises](script.md#the-experience) | Keep the saved point or enter a new place | [Setup · Where you live](../../mocks/pages/setup-location/saved.html) · Phone, saved |
| 01:39.516–02:04.857 | [05](slides.html#5) · [A single stop per answer](script.md#design-system) | Read the label and value together | [Row link](../../design-system/components/row-link.html) · Component |
| 02:04.857–02:31.852 | [06](slides.html#6) · [Space for a smaller household](script.md#design-system) | Keep the summary and data controls in one readable column | [Household](../../mocks/pages/household/edge.html) · Phone, edge |
| 02:31.852–02:57.758 | [07](slides.html#7) · [What belongs on each row?](script.md#implementation) | Build the summary from the applicable saved answers | [Inspect saved rows](../../detailed-designs/household/view-and-edit-a-household/diagrams/sequence-inspect-saved-rows.png) · [UML](../../detailed-designs/household/view-and-edit-a-household/diagrams/sequence-inspect-saved-rows.puml) |
| 02:57.758–03:25.165 | [08](slides.html#8) · [Return to Household](script.md#implementation) | A successful edit checks for newly required questions | [Change a saved answer](../../detailed-designs/household/view-and-edit-a-household/diagrams/sequence-change-a-saved-answer.png) · [UML](../../detailed-designs/household/view-and-edit-a-household/diagrams/sequence-change-a-saved-answer.puml) |
| 03:25.165–03:52.009 | [09](slides.html#9) · [From one person to a family](script.md#exceptions) | Collect the child’s details before returning to the summary | [Setup · Who’s at home](../../mocks/pages/setup-about/default.html) · Tablet, default |
| 03:52.009–04:19.475 | [10](slides.html#10) · [When someone leaves](script.md#exceptions) | Clear answers that no longer apply once the edit is saved | [Household](../../mocks/pages/household/edge.html) · Dark phone, edge |
| 04:19.475–04:47.009 | [11](slides.html#11) · [Check the return path](script.md#acceptance) | Continue saves the new choice · Back leaves it unchanged | [Household](../../mocks/pages/household/default.html) · Tablet, default |
| 04:47.009–05:15.450 | [12](slides.html#12) · [The next pick follows the edit](script.md#acceptance) | A revised travel limit or age changes eligibility immediately | [Today](../../mocks/pages/today/one.html) · Dark phone, one |

## Requirements and detailed designs

This journey covers 5 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-064 · Household screen rows](../../specs/L2.md#l2-064-household-screen-rows) | [View and edit a household](../../detailed-designs/household/view-and-edit-a-household/README.md#requirements) | 1 → [02](slides.html#2) · 2 → [05](slides.html#5) |
| [L2-065 · Edit from Household](../../specs/L2.md#l2-065-edit-from-household) | [View and edit a household](../../detailed-designs/household/view-and-edit-a-household/README.md#requirements) | 1 → [11](slides.html#11) · 2 → [09](slides.html#9) · 3 → [12](slides.html#12) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
