# 20 · Go back

Revisit an earlier question and change your answer.

**[Narrated video](20-go-back.mp4) · 05:15.433** · 12 scenes · 807 script words

[Slides](slides.html) · [Script](script.md) · [Narration](20-go-back.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:23.130 | [01](slides.html#1) · [Go back](script.md#the-journey) | Correct a saved answer on the family’s own question path | [Setup · Partner’s age](../../mocks/pages/setup-partner-age/default.html) · Phone, default |
| 00:23.130–00:46.968 | [02](slides.html#2) · [One step back for Luca](script.md#the-journey) | Revisit age, correct it to 38 and return to interests | [Setup · Partner’s interests](../../mocks/pages/setup-partner-interests/default.html) · Desktop, default |
| 00:46.968–01:12.313 | [03](slides.html#3) · [What comes before faith?](script.md#the-experience) | A single adult goes back to the household choice | [Setup · Who’s at home](../../mocks/pages/setup-home/default.html) · Tablet, default |
| 01:12.313–01:36.721 | [04](slides.html#4) · [Back from the first question](script.md#the-experience) | Return to Welcome and put focus on the destination | [Setup · First name](../../mocks/pages/setup-name/default.html) · Phone, default |
| 01:36.721–02:04.950 | [05](slides.html#5) · [Compact progress](script.md#design-system) | Count visible questions and reserve the final step for completion | [Progress bar](../../design-system/components/progress-bar.html) · Component |
| 02:04.950–02:31.448 | [06](slides.html#6) · [A wider view of setup](script.md#design-system) | At 992 pixels the panel shows completed, active and upcoming sections | [Stepper](../../design-system/components/stepper.html) · Component |
| 02:31.448–02:59.392 | [07](slides.html#7) · [Follow the saved path](script.md#implementation) | The server supplies the order for the previous question | [Move back](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-move-back.png) · [UML](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-move-back.puml) |
| 02:59.392–03:24.603 | [08](slides.html#8) · [After a correction](script.md#implementation) | Save the answer and resume at its immediate successor | [Rebuild the path](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-rebuild-the-path.png) · [UML](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-rebuild-the-path.puml) |
| 03:24.603–03:49.898 | [09](slides.html#9) · [When a branch disappears](script.md#exceptions) | Clear later children’s answers and drafts when the loop ends early | [Setup · Another child](../../mocks/pages/setup-child-more/default.html) · Phone, default |
| 03:49.898–04:17.875 | [10](slides.html#10) · [A late location reply](script.md#exceptions) | Leaving the question prevents a later result from saving | [Setup · Where you live](../../mocks/pages/setup-location/locating.html) · Dark phone, locating |
| 04:17.875–04:43.706 | [11](slides.html#11) · [Four ways to reach faith](script.md#acceptance) | Check Back for every household choice and screen size | [Setup · Faith](../../mocks/pages/setup-faith/default.html) · Desktop, default |
| 04:43.706–05:15.433 | [12](slides.html#12) · [Only the right questions remain](script.md#acceptance) | Corrections persist and removed details stay gone after reload | [Setup · Who’s at home](../../mocks/pages/setup-home/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 8 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-007 · Revisiting answers](../../specs/L2.md#l2-007-revisiting-answers) | [Navigate setup questions](../../detailed-designs/onboarding/navigate-setup-questions/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [09](slides.html#9) · 3 → [09](slides.html#9) · 4 → [10](slides.html#10) |
| [L2-009 · Progress and Back](../../specs/L2.md#l2-009-progress-and-back) | [Navigate setup questions](../../detailed-designs/onboarding/navigate-setup-questions/README.md#requirements) | 1 → [05](slides.html#5) · 2 → [06](slides.html#6) · 3 → [04](slides.html#4) · 4 → [04](slides.html#4) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
