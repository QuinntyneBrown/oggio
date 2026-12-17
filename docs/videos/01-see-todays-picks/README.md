# 01 · See today's picks

See one or two verified outings that fit your family’s day. Swipe or tab to the second pick on a phone. Each card explains why it fits and links to its original listing.

**[Narrated video](01-see-todays-picks.mp4) · 05:47.033** · 12 scenes · 947 script words

[Slides](slides.html) · [Script](script.md) · [Narration](01-see-todays-picks.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:26.068 | [01](slides.html#1) · [See today's picks](script.md#the-journey) | From a library’s listing to Maya’s Saturday morning | [Today](../../mocks/pages/today/default.html) · Phone, default |
| 00:26.068–00:51.618 | [02](slides.html#2) · [An hour after ballet](script.md#the-journey) | Animal tales at eleven · Six minutes from home | [Today](../../mocks/pages/today/default.html) · Tablet, default |
| 00:51.618–01:15.583 | [03](slides.html#3) · [Read the day at a glance](script.md#the-experience) | Local date · Pick count · Time, travel and price | [Today](../../mocks/pages/today/default.html) · Phone, default |
| 01:15.583–01:44.055 | [04](slides.html#4) · [Also good today](script.md#the-experience) | Keep the source and reason within reach | [Today](../../mocks/pages/today/default.html) · Detail, default |
| 01:44.055–02:13.033 | [05](slides.html#5) · [The lead card](script.md#design-system) | 16∶10 on phones · 16∶8 on larger screens | [Pick card](../../design-system/components/pick-card.html) · Component |
| 02:13.033–02:41.493 | [06](slides.html#6) · [A compact alternative](script.md#design-system) | Title and venue first, then a reason to go | [Pick summary](../../design-system/components/pick-summary.html) · Component |
| 02:41.493–03:11.928 | [07](slides.html#7) · [What counts as verified?](script.md#implementation) | A second check confirms the listing’s details | [Compare two observations](../../detailed-designs/recommendations/verify-listings-by-recheck/diagrams/sequence-compare-two-observations.png) · [UML](../../detailed-designs/recommendations/verify-listings-by-recheck/diagrams/sequence-compare-two-observations.puml) |
| 03:11.928–03:43.170 | [08](slides.html#8) · [Who can make it?](script.md#implementation) | Check the whole trip before scoring a match | [Check eligibility](../../detailed-designs/recommendations/filter-unsuitable-activities/diagrams/sequence-check-eligibility.png) · [UML](../../detailed-designs/recommendations/filter-unsuitable-activities/diagrams/sequence-check-eligibility.puml) |
| 03:43.170–04:10.747 | [09](slides.html#9) · [The return trip matters](script.md#exceptions) | Include travel and time reserved around each plan | [Plans](../../mocks/pages/plans/default.html) · Desktop, default |
| 04:10.747–04:41.255 | [10](slides.html#10) · [A failed check](script.md#exceptions) | Retry in place · Keep an empty day distinct | [Today](../../mocks/pages/today/error.html) · Phone, error |
| 04:41.255–05:11.760 | [11](slides.html#11) · [Rank the survivors](script.md#acceptance) | 35 points to qualify · Two picks at most | [Apply preference weights](../../detailed-designs/recommendations/score-and-rank-candidates/diagrams/sequence-apply-preference-weights.png) · [UML](../../detailed-designs/recommendations/score-and-rank-candidates/diagrams/sequence-apply-preference-weights.puml) |
| 05:11.760–05:47.029 | [12](slides.html#12) · [One good thing today](script.md#acceptance) | Every pick needs a fresh check and a source | [Today](../../mocks/pages/today/one.html) · Dark phone, one |

## Requirements and detailed designs

This journey covers 28 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-032 · Today heading and pick count](../../specs/L2.md#l2-032-today-heading-and-pick-count) | [Display daily picks](../../detailed-designs/today/display-daily-picks/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [04](slides.html#4) · 3 → [11](slides.html#11) · 4 → [03](slides.html#3) |
| [L2-033 · Lead pick card](../../specs/L2.md#l2-033-lead-pick-card) | [Display daily picks](../../detailed-designs/today/display-daily-picks/README.md#requirements) | 1 → [05](slides.html#5) |
| [L2-034 · Second pick](../../specs/L2.md#l2-034-second-pick) | [Display daily picks](../../detailed-designs/today/display-daily-picks/README.md#requirements) | 1 → [04](slides.html#4) |
| [L2-037 · Today loading and error](../../specs/L2.md#l2-037-today-loading-and-error) | [Handle quiet days and retries](../../detailed-designs/today/handle-quiet-days-and-retries/README.md#requirements) | 1 → [10](slides.html#10) · 2 → [10](slides.html#10) |
| [L2-044 · Exclusion rules](../../specs/L2.md#l2-044-exclusion-rules) | [Filter unsuitable activities](../../detailed-designs/recommendations/filter-unsuitable-activities/README.md#requirements) | 1 → [09](slides.html#9) · 2 → [09](slides.html#9) · 3 → [09](slides.html#9) · 4 → [12](slides.html#12) · 5 → [09](slides.html#9) · 6 → [09](slides.html#9) · 7 → [08](slides.html#8) |
| [L2-045 · Scoring](../../specs/L2.md#l2-045-scoring) | [Score and rank candidates](../../detailed-designs/recommendations/score-and-rank-candidates/README.md#requirements) | 1 → [11](slides.html#11) · 2 → [11](slides.html#11) · 3 → [11](slides.html#11) |
| [L2-047 · Pick limit and determinism](../../specs/L2.md#l2-047-pick-limit-and-determinism) | [Score and rank candidates](../../detailed-designs/recommendations/score-and-rank-candidates/README.md#requirements) | 1 → [11](slides.html#11) · 2 → [11](slides.html#11) · 3 → [11](slides.html#11) |
| [L2-050 · Confidence labels](../../specs/L2.md#l2-050-confidence-labels) | [Calculate confidence labels](../../detailed-designs/recommendations/calculate-confidence-labels/README.md#requirements) | 1 → [12](slides.html#12) · 2 → [12](slides.html#12) · 3 → [12](slides.html#12) · 4 → [12](slides.html#12) |
| [L2-051 · Verification by recheck](../../specs/L2.md#l2-051-verification-by-recheck) | [Verify listings by recheck](../../detailed-designs/recommendations/verify-listings-by-recheck/README.md#requirements) | 1 → [07](slides.html#7) · 2 → [07](slides.html#7) · 3 → [07](slides.html#7) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
