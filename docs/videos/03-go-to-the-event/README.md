# 03 · Go to the event

Open the original listing to confirm details before leaving.

**[Narrated video](03-go-to-the-event.mp4) · 05:15.533** · 12 scenes · 833 script words

[Slides](slides.html) · [Script](script.md) · [Narration](03-go-to-the-event.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:23.556 | [01](slides.html#1) · [Go to the event](script.md#the-journey) | Check the organiser’s details before setting out | [Today](../../mocks/pages/today/one.html) · Phone, one |
| 00:23.556–00:49.474 | [02](slides.html#2) · [Two library branches](script.md#the-journey) | Each pick takes Maya to its own session | [Today](../../mocks/pages/today/default.html) · Desktop, default |
| 00:49.474–01:11.723 | [03](slides.html#3) · [From the pick to the publisher](script.md#the-experience) | The arrow signals an external destination | [Today](../../mocks/pages/today/one.html) · Tablet, one |
| 01:11.723–01:37.313 | [04](slides.html#4) · [Which listing?](script.md#the-experience) | Include the event title in the link’s accessible name | [Today](../../mocks/pages/today/default.html) · Detail, default |
| 01:37.313–02:05.139 | [05](slides.html#5) · [A familiar web link](script.md#design-system) | Enter, copy or open with the browser’s own controls | [Link](../../design-system/components/link.html) · Component |
| 02:05.139–02:31.873 | [06](slides.html#6) · [Credit below the action](script.md#design-system) | Ottawa’s licence and the branch location credit stay together | [Pick card](../../design-system/components/pick-card.html) · Component |
| 02:31.873–03:00.486 | [07](slides.html#7) · [Follow the selected event](script.md#implementation) | The listing supplies a validated web address | [Follow the listing](../../detailed-designs/today/open-an-original-listing/diagrams/sequence-follow-the-listing.png) · [UML](../../detailed-designs/today/open-an-original-listing/diagrams/sequence-follow-the-listing.puml) |
| 03:00.486–03:26.417 | [08](slides.html#8) · [A separate browser tab](script.md#implementation) | Wait for the click · Leave out the referring address | [Today](../../mocks/pages/today/one.html) · Dark phone, one |
| 03:26.417–03:53.014 | [09](slides.html#9) · [Sample only](script.md#exceptions) | Family splash has no public listing to visit | [Today](../../mocks/pages/today/sample.html) · Phone, sample |
| 03:53.014–04:20.197 | [10](slides.html#10) · [A long title still works](script.md#exceptions) | Keep the full link name and the appropriate city credit | [Today](../../mocks/pages/today/edge.html) · Tablet, edge |
| 04:20.197–04:47.989 | [11](slides.html#11) · [Test two destinations](script.md#acceptance) | Only the chosen publisher should receive a request | [Today](../../mocks/pages/today/default.html) · Phone, default |
| 04:47.989–05:15.518 | [12](slides.html#12) · [Back to Maya’s choices](script.md#acceptance) | The organiser opens separately and Today remains available | [Today](../../mocks/pages/today/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 4 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-039 · Listing link](../../specs/L2.md#l2-039-listing-link) | [Open an original listing](../../detailed-designs/today/open-an-original-listing/README.md#requirements) | 1 → [11](slides.html#11) |
| [L2-061 · Attribution on cards](../../specs/L2.md#l2-061-attribution-on-cards) | [Credit sources and explain times](../../detailed-designs/discovery/credit-sources-and-explain-times/README.md#requirements) | 1 → [06](slides.html#6) · 2 → [10](slides.html#10) · 3 → [06](slides.html#6) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
