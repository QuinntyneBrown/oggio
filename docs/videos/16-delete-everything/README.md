# 16 · Delete everything

Confirm, then erase your household’s answers, location, plans and drafts.

**[Narrated video](16-delete-everything.mp4) · 05:17.433** · 12 scenes · 814 script words

[Slides](slides.html) · [Script](script.md) · [Narration](16-delete-everything.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:22.959 | [01](slides.html#1) · [Delete everything](script.md#the-journey) | A permanent choice with a clear point of confirmation | [Delete household](../../mocks/dialogs/delete-household/default.html) · Phone, default |
| 00:22.959–00:46.718 | [02](slides.html#2) · [Before sharing a browser](script.md#the-journey) | Your data explains who can see the family’s answers | [Household](../../mocks/pages/household/default.html) · Desktop, default |
| 00:46.718–01:12.397 | [03](slides.html#3) · [Check whose data will go](script.md#the-experience) | Maya, Luca, Leo and Ada · Plans, location and picks | [Delete household](../../mocks/dialogs/delete-household/default.html) · Tablet, default |
| 01:12.397–01:38.094 | [04](slides.html#4) · [One decision in progress](script.md#the-experience) | Cancel exits before the request · Both actions lock while deleting | [Delete household](../../mocks/dialogs/delete-household/busy.html) · Phone, busy |
| 01:38.094–02:03.941 | [05](slides.html#5) · [A deliberate first step](script.md#design-system) | Place the destructive action beside the privacy explanation | [Button](../../design-system/components/button.html) · Component |
| 02:03.941–02:30.023 | [06](slides.html#6) · [Keep the decision accessible](script.md#design-system) | Move focus inside and announce waiting or failure | [Dialog](../../design-system/components/dialog.html) · Component |
| 02:30.023–02:58.069 | [07](slides.html#7) · [Remove the saved household](script.md#implementation) | The session identifies the private row, its answers and its plans | [Erase the private row](../../detailed-designs/privacy/delete-a-household/diagrams/sequence-erase-the-private-row.png) · [UML](../../detailed-designs/privacy/delete-a-household/diagrams/sequence-erase-the-private-row.puml) |
| 02:58.069–03:26.946 | [08](slides.html#8) · [Clear this browser’s state](script.md#implementation) | Expire the cookie and clear drafts after server confirmation | [Acknowledge deletion](../../detailed-designs/onboarding/restart-setup/diagrams/sequence-acknowledge-deletion.png) · [UML](../../detailed-designs/onboarding/restart-setup/diagrams/sequence-acknowledge-deletion.puml) |
| 03:26.946–03:53.059 | [09](slides.html#9) · [The household remains](script.md#exceptions) | Keep the dialog open for another attempt | [Delete household](../../mocks/dialogs/delete-household/failed.html) · Dark phone, failed |
| 03:53.059–04:18.792 | [10](slides.html#10) · [A temporary confirmation](script.md#exceptions) | Welcome explains the result once, above the introduction | [Welcome](../../mocks/pages/welcome/deleted.html) · Phone, deleted |
| 04:18.792–04:46.324 | [11](slides.html#11) · [Check Cancel and confirm](script.md#acceptance) | Zero requests on Cancel · One request during a slow deletion | [Confirm deletion](../../detailed-designs/privacy/delete-a-household/diagrams/sequence-confirm-deletion.png) · [UML](../../detailed-designs/privacy/delete-a-household/diagrams/sequence-confirm-deletion.puml) |
| 04:46.324–05:17.420 | [12](slides.html#12) · [A clean first visit](script.md#acceptance) | Old access has expired and the next household can start fresh | [Welcome](../../mocks/pages/welcome/default.html) · Desktop, default |

## Requirements and detailed designs

This journey covers 8 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-004 · Deleted confirmation](../../specs/L2.md#l2-004-deleted-confirmation) | [Restart setup](../../detailed-designs/onboarding/restart-setup/README.md#requirements) | 1 → [10](slides.html#10) · 2 → [10](slides.html#10) |
| [L2-070 · Delete confirmation](../../specs/L2.md#l2-070-delete-confirmation) | [Delete a household](../../detailed-designs/privacy/delete-a-household/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [04](slides.html#4) · 3 → [09](slides.html#9) |
| [L2-071 · Delete everything](../../specs/L2.md#l2-071-delete-everything) | [Delete a household](../../detailed-designs/privacy/delete-a-household/README.md#requirements) | 1 → [07](slides.html#7) · 2 → [08](slides.html#8) · 3 → [12](slides.html#12) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
