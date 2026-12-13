# 07 · Change an answer

Review every answer on the Household screen and change any of them.

**[Music preview](07-change-an-answer.preview.mp4) · 05:47.200** · 12 scenes · 844 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:28.550 | [01](slides.html#1) · [Change an answer](script.md#the-journey) | Correct one detail and see it reflected in the next picks | [Household](../../mocks/pages/household/default.html) · Phone, default |
| 00:28.550–00:56.700 | [02](slides.html#2) · [Maya’s family at a glance](script.md#the-journey) | People, preferences, area and travel share one summary | [Household](../../mocks/pages/household/default.html) · Desktop, default |
| 00:56.700–01:26.450 | [03](slides.html#3) · [Revisit a preference](script.md#the-experience) | Skipping this question removes the saved choice | [Setup · Faith](../../mocks/pages/setup-faith/default.html) · Phone, default |
| 01:26.450–01:53.800 | [04](slides.html#4) · [An area Maya recognises](script.md#the-experience) | Keep the saved point or enter a new place | [Setup · Where you live](../../mocks/pages/setup-location/saved.html) · Phone, saved |
| 01:53.800–02:23.950 | [05](slides.html#5) · [A single stop per answer](script.md#design-system) | Read the label and value together | [Row link](../../design-system/components/row-link.html) · Component |
| 02:23.950–02:52.100 | [06](slides.html#6) · [Space for a smaller household](script.md#design-system) | Keep the summary and data controls in one readable column | [Household](../../mocks/pages/household/edge.html) · Phone, edge |
| 02:52.100–03:21.050 | [07](slides.html#7) · [What belongs on each row?](script.md#implementation) | Build the summary from the applicable saved answers | [Inspect saved rows](../../detailed-designs/household/view-and-edit-a-household/diagrams/sequence-inspect-saved-rows.png) · [UML](../../detailed-designs/household/view-and-edit-a-household/diagrams/sequence-inspect-saved-rows.puml) |
| 03:21.050–03:50.400 | [08](slides.html#8) · [Return to Household](script.md#implementation) | A successful edit checks for newly required questions | [Change a saved answer](../../detailed-designs/household/view-and-edit-a-household/diagrams/sequence-change-a-saved-answer.png) · [UML](../../detailed-designs/household/view-and-edit-a-household/diagrams/sequence-change-a-saved-answer.puml) |
| 03:50.400–04:18.950 | [09](slides.html#9) · [From one person to a family](script.md#exceptions) | Collect the child’s details before returning to the summary | [Setup · Who’s at home](../../mocks/pages/setup-home/default.html) · Tablet, default |
| 04:18.950–04:47.500 | [10](slides.html#10) · [When someone leaves](script.md#exceptions) | Clear answers that no longer apply once the edit is saved | [Household](../../mocks/pages/household/edge.html) · Dark phone, edge |
| 04:47.500–05:17.650 | [11](slides.html#11) · [Check the return path](script.md#acceptance) | Continue saves the new choice · Back leaves it unchanged | [Household](../../mocks/pages/household/default.html) · Tablet, default |
| 05:17.650–05:47.200 | [12](slides.html#12) · [The next pick follows the edit](script.md#acceptance) | A revised travel limit or age changes eligibility immediately | [Today](../../mocks/pages/today/one.html) · Dark phone, one |

## Requirements and detailed designs

This journey covers 5 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-064 · Household screen rows](../../specs/L2.md#l2-064-household-screen-rows) | [View and edit a household](../../detailed-designs/household/view-and-edit-a-household/README.md#requirements) | 1 → [02](slides.html#2) · 2 → [05](slides.html#5) |
| [L2-065 · Edit from Household](../../specs/L2.md#l2-065-edit-from-household) | [View and edit a household](../../detailed-designs/household/view-and-edit-a-household/README.md#requirements) | 1 → [11](slides.html#11) · 2 → [09](slides.html#9) · 3 → [12](slides.html#12) |

Music · [Lofi Vibes](https://pixabay.com/music/beautiful-plays-lofi-vibes-113884/) by chill_background on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
