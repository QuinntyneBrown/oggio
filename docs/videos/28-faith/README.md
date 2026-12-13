# 28 · Faith

Choose a faith from a list or skip it, and get picks that respect it.

**[Music preview](28-faith.preview.mp4) · 05:35.200** · 12 scenes · 814 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:26.950 | [01](slides.html#1) · [Faith](script.md#the-journey) | Each family decides whether a preference affects its picks | [Setup · Faith](../../mocks/pages/setup-faith/empty.html) · Phone, empty |
| 00:26.950–00:54.700 | [02](slides.html#2) · [Maya’s Sunday morning](script.md#the-journey) | A saved Mass reserves time on the family calendar | [Setup · Weekly plans](../../mocks/pages/setup-plans/default.html) · Desktop, default |
| 00:54.700–01:22.050 | [03](slides.html#3) · [An optional answer](script.md#the-experience) | Explain the benefit and the way to remove a preference | [Setup · Faith](../../mocks/pages/setup-faith/default.html) · Phone, default |
| 01:22.050–01:49.000 | [04](slides.html#4) · [Nine choices and a way to skip](script.md#the-experience) | Clearing the selected chip leaves Skip available | [Setup · Faith](../../mocks/pages/setup-faith/empty.html) · Dark phone, empty |
| 01:49.000–02:17.150 | [05](slides.html#5) · [One choice at a time](script.md#design-system) | Clear the active chip and check the announced state | [Setup · Faith](../../mocks/pages/setup-faith/default.html) · Detail, default |
| 02:17.150–02:44.900 | [06](slides.html#6) · [An equally reachable skip](script.md#design-system) | The quieter action lets the family continue privately | [Footer](../../design-system/components/footer.html) · Component |
| 02:44.900–03:12.250 | [07](slides.html#7) · [Remove a saved preference](script.md#implementation) | An empty answer completes the question and clears the value | [Save or skip faith](../../detailed-designs/household/record-or-remove-faith/diagrams/sequence-save-or-skip-faith.png) · [UML](../../detailed-designs/household/record-or-remove-faith/diagrams/sequence-save-or-skip-faith.puml) |
| 03:12.250–03:41.200 | [08](slides.html#8) · [A change in score](script.md#implementation) | A title match adds 10 · A travel overlap subtracts 15 | [Apply preference weights](../../detailed-designs/recommendations/score-and-rank-candidates/diagrams/sequence-apply-preference-weights.png) · [UML](../../detailed-designs/recommendations/score-and-rank-candidates/diagrams/sequence-apply-preference-weights.puml) |
| 03:41.200–04:10.150 | [09](slides.html#9) · [Typical worship hours](script.md#exceptions) | Only the specified windows affect a score | [Setup · Faith](../../mocks/pages/setup-faith/default.html) · Tablet, default |
| 04:10.150–04:37.900 | [10](slides.html#10) · [Handle conflicts and failures](script.md#exceptions) | Exclude plan clashes first and preserve failed edits | [Setup · Faith](../../mocks/pages/setup-faith/error.html) · Phone, error |
| 04:37.900–05:05.250 | [11](slides.html#11) · [Compare the same listings](script.md#acceptance) | Hold family and time constant, then vary one preference | [Today](../../mocks/pages/today/default.html) · Desktop, default |
| 05:05.250–05:35.200 | [12](slides.html#12) · [Back to neutral ranking](script.md#acceptance) | After a skip, Household shows Not shared | [Household](../../mocks/pages/household/edge.html) · Dark phone, edge |

## Requirements and detailed designs

This journey covers 12 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-017 · Faith question](../../specs/L2.md#l2-017-faith-question) | [Record or remove faith](../../detailed-designs/household/record-or-remove-faith/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [04](slides.html#4) · 3 → [07](slides.html#7) · 4 → [04](slides.html#4) · 5 → [10](slides.html#10) |
| [L2-018 · Faith data protection](../../specs/L2.md#l2-018-faith-data-protection) | [Record or remove faith](../../detailed-designs/household/record-or-remove-faith/README.md#requirements) | 1 → [12](slides.html#12) · 2 → [07](slides.html#7) · 3 → [12](slides.html#12) |
| [L2-046 · Faith in ranking](../../specs/L2.md#l2-046-faith-in-ranking) | [Score and rank candidates](../../detailed-designs/recommendations/score-and-rank-candidates/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [08](slides.html#8) · 3 → [10](slides.html#10) · 4 → [09](slides.html#9) |

Music · [Galaxy](https://pixabay.com/music/beats-lo-fi-hip-hop-galaxy-132921/) by Alex-Productions on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
