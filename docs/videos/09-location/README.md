# 09 · Location

Enter a city or postal code, or share approximate location, and see where Oggio found you.

**[Music preview](09-location.preview.mp4) · 05:56.400** · 12 scenes · 867 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:29.750 | [01](slides.html#1) · [Location](script.md#the-journey) | Find nearby outings using a rough area and a time zone | [Setup · Where you live](../../mocks/pages/setup-location/default.html) · Phone, default |
| 00:29.750–00:57.100 | [02](slides.html#2) · [Maya’s area](script.md#the-journey) | A familiar place name confirms the device reading | [Setup · Where you live](../../mocks/pages/setup-location/located.html) · Desktop, located |
| 00:57.100–01:26.050 | [03](slides.html#3) · [A city or a postal prefix](script.md#the-experience) | Start with the least detail the family needs to share | [Setup · Where you live](../../mocks/pages/setup-location/empty.html) · Phone, empty |
| 01:26.050–01:55.800 | [04](slides.html#4) · [Waiting for the browser](script.md#the-experience) | Pause both actions while the device looks for a position | [Setup · Where you live](../../mocks/pages/setup-location/locating.html) · Dark phone, locating |
| 01:55.800–02:25.550 | [05](slides.html#5) · [A useful correction](script.md#design-system) | Keep the unsupported entry visible beside the message | [Setup · Where you live](../../mocks/pages/setup-location/invalid.html) · Detail, invalid |
| 02:25.550–02:56.500 | [06](slides.html#6) · [Found you near Ottawa](script.md#design-system) | Announce the recognised area without moving focus | [Status pill](../../design-system/components/status-pill.html) · Component |
| 02:56.500–03:26.650 | [07](slides.html#7) · [Find the longest match](script.md#implementation) | A full postal code and a prefix can resolve to the same point | [Resolve typed input](../../detailed-designs/household/locate-a-household/diagrams/sequence-resolve-typed-input.png) · [UML](../../detailed-designs/household/locate-a-household/diagrams/sequence-resolve-typed-input.puml) |
| 03:26.650–03:56.400 | [08](slides.html#8) · [Round before sending](script.md#implementation) | Two decimal places for each coordinate plus the named zone | [Use device coordinates](../../detailed-designs/household/locate-a-household/diagrams/sequence-use-device-coordinates.png) · [UML](../../detailed-designs/household/locate-a-household/diagrams/sequence-use-device-coordinates.puml) |
| 03:56.400–04:26.150 | [09](slides.html#9) · [Manual entry stays available](script.md#exceptions) | Declined permission or a ten second wait leads back to typing | [Setup · Where you live](../../mocks/pages/setup-location/denied.html) · Tablet, denied |
| 04:26.150–04:55.500 | [10](slides.html#10) · [A safe route back](script.md#exceptions) | Accept manual entry and ignore a late device reply | [Setup · Where you live](../../mocks/pages/setup-location/unsupported.html) · Phone, unsupported |
| 04:55.500–05:25.250 | [11](slides.html#11) · [Check what reaches storage](script.md#acceptance) | Reject unknown places and keep raw text out of the record | [Setup · Where you live](../../mocks/pages/setup-location/invalid.html) · Desktop, invalid |
| 05:25.250–05:56.400 | [12](slides.html#12) · [A useful saved location](script.md#acceptance) | The family can keep its area without retyping an address | [Setup · Where you live](../../mocks/pages/setup-location/saved.html) · Dark phone, saved |

## Requirements and detailed designs

This journey covers 13 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-019 · City or postal prefix](../../specs/L2.md#l2-019-city-or-postal-prefix) | [Locate a household](../../detailed-designs/household/locate-a-household/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [07](slides.html#7) · 3 → [07](slides.html#7) · 4 → [05](slides.html#5) · 5 → [03](slides.html#3) |
| [L2-020 · Device location](../../specs/L2.md#l2-020-device-location) | [Locate a household](../../detailed-designs/household/locate-a-household/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [04](slides.html#4) · 3 → [06](slides.html#6) · 4 → [09](slides.html#9) · 5 → [09](slides.html#9) · 6 → [10](slides.html#10) |
| [L2-021 · Location minimisation](../../specs/L2.md#l2-021-location-minimisation) | [Locate a household](../../detailed-designs/household/locate-a-household/README.md#requirements) | 1 → [11](slides.html#11) · 2 → [12](slides.html#12) |

Music · [Lofi Vibes](https://pixabay.com/music/beautiful-plays-lofi-vibes-113884/) by chill_background on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
