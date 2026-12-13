# 26 · Review privacy

Check what Oggio stores and who can see it.

**[Music preview](26-review-privacy.preview.mp4) · 05:33.200** · 12 scenes · 809 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:26.950 | [01](slides.html#1) · [Review privacy](script.md#the-journey) | Find out who can see the family’s saved answers | [Household](../../mocks/pages/household/default.html) · Phone, default |
| 00:26.950–00:55.500 | [02](slides.html#2) · [Lending the tablet](script.md#the-journey) | Anyone using this browser can see the same household | [Household](../../mocks/pages/household/default.html) · Desktop, default |
| 00:55.500–01:23.650 | [03](slides.html#3) · [Read the whole promise](script.md#the-experience) | No account · Browser access · Answers used for picks | [Household](../../mocks/pages/household/default.html) · Phone, default |
| 01:23.650–01:51.400 | [04](slides.html#4) · [A place without the raw text](script.md#the-experience) | Rounded coordinates and a time zone describe the location | [Setup · Where you live](../../mocks/pages/setup-location/saved.html) · Phone, saved |
| 01:51.400–02:19.150 | [05](slides.html#5) · [Review one answer at a time](script.md#design-system) | Each linked row announces its label and value together | [Row link](../../design-system/components/row-link.html) · Component |
| 02:19.150–02:45.700 | [06](slides.html#6) · [A deliberate choice](script.md#design-system) | The quiet danger action opens a separate confirmation | [Button](../../design-system/components/button.html) · Component |
| 02:45.700–03:14.250 | [07](slides.html#7) · [How the browser returns](script.md#implementation) | A protected cookie identifies the household to Oggio | [Render private data](../../detailed-designs/privacy/keep-household-data-private/diagrams/sequence-render-private-data.png) · [UML](../../detailed-designs/privacy/keep-household-data-private/diagrams/sequence-render-private-data.puml) |
| 03:14.250–03:42.400 | [08](slides.html#8) · [How calendars reach Oggio](script.md#implementation) | The scheduled job starts from public sources | [Fetch public data](../../detailed-designs/privacy/keep-household-data-private/diagrams/sequence-fetch-public-data.png) · [UML](../../detailed-designs/privacy/keep-household-data-private/diagrams/sequence-fetch-public-data.puml) |
| 03:42.400–04:09.350 | [09](slides.html#9) · [Opening the listing](script.md#exceptions) | A family chooses when to contact the publisher | [Today](../../mocks/pages/today/one.html) · Tablet, one |
| 04:09.350–04:36.300 | [10](slides.html#10) · [What stays the same](script.md#exceptions) | A smaller household gets the same privacy explanation | [Household](../../mocks/pages/household/edge.html) · Dark phone, edge |
| 04:36.300–05:03.650 | [11](slides.html#11) · [Observe the network](script.md#acceptance) | Only an explicit action opens the publisher’s page | [Follow the listing](../../detailed-designs/today/open-an-original-listing/diagrams/sequence-follow-the-listing.png) · [UML](../../detailed-designs/today/open-an-original-listing/diagrams/sequence-follow-the-listing.puml) |
| 05:03.650–05:33.200 | [12](slides.html#12) · [Review without losing anything](script.md#acceptance) | Cancel returns to Household with every answer intact | [Delete household](../../mocks/dialogs/delete-household/default.html) · Phone, default |

## Requirements and detailed designs

This journey covers 4 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-066 · Your data section](../../specs/L2.md#l2-066-your-data-section) | [View and edit a household](../../detailed-designs/household/view-and-edit-a-household/README.md#requirements) | 1 → [03](slides.html#3) |
| [L2-072 · No profile data to third parties](../../specs/L2.md#l2-072-no-profile-data-to-third-parties) | [Keep household data private](../../detailed-designs/privacy/keep-household-data-private/README.md#requirements) | 1 → [11](slides.html#11) · 2 → [08](slides.html#8) · 3 → [11](slides.html#11) |

Music · [Galaxy](https://pixabay.com/music/beats-lo-fi-hip-hop-galaxy-132921/) by Alex-Productions on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
