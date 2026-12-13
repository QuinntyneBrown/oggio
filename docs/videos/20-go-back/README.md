# 20 · Go back

Revisit an earlier question and change your answer.

**[Music preview](20-go-back.preview.mp4) · 05:32.400** · 12 scenes · 807 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:25.750 | [01](slides.html#1) · [Go back](script.md#the-journey) | Correct a saved answer on the family’s own question path | [Setup · Partner’s age](../../mocks/pages/setup-partner-age/default.html) · Phone, default |
| 00:25.750–00:51.500 | [02](slides.html#2) · [One step back for Luca](script.md#the-journey) | Revisit age, correct it to 38 and return to interests | [Setup · Partner’s interests](../../mocks/pages/setup-partner-interests/default.html) · Desktop, default |
| 00:51.500–01:19.250 | [03](slides.html#3) · [What comes before faith?](script.md#the-experience) | A single adult goes back to the household choice | [Setup · Who’s at home](../../mocks/pages/setup-home/default.html) · Tablet, default |
| 01:19.250–01:46.600 | [04](slides.html#4) · [Back from the first question](script.md#the-experience) | Return to Welcome and put focus on the destination | [Setup · First name](../../mocks/pages/setup-name/default.html) · Phone, default |
| 01:46.600–02:14.750 | [05](slides.html#5) · [Compact progress](script.md#design-system) | Count visible questions and reserve the final step for completion | [Progress bar](../../design-system/components/progress-bar.html) · Component |
| 02:14.750–02:43.300 | [06](slides.html#6) · [A wider view of setup](script.md#design-system) | At 992 pixels the panel shows completed, active and upcoming sections | [Stepper](../../design-system/components/stepper.html) · Component |
| 02:43.300–03:11.850 | [07](slides.html#7) · [Follow the saved path](script.md#implementation) | The server supplies the order for the previous question | [Move back](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-move-back.png) · [UML](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-move-back.puml) |
| 03:11.850–03:38.000 | [08](slides.html#8) · [After a correction](script.md#implementation) | Save the answer and resume at its immediate successor | [Rebuild the path](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-rebuild-the-path.png) · [UML](../../detailed-designs/onboarding/navigate-setup-questions/diagrams/sequence-rebuild-the-path.puml) |
| 03:38.000–04:05.750 | [09](slides.html#9) · [When a branch disappears](script.md#exceptions) | Clear later children’s answers and drafts when the loop ends early | [Setup · Another child](../../mocks/pages/setup-child-more/default.html) · Phone, default |
| 04:05.750–04:34.700 | [10](slides.html#10) · [A late location reply](script.md#exceptions) | Leaving the question prevents a later result from saving | [Setup · Where you live](../../mocks/pages/setup-location/locating.html) · Dark phone, locating |
| 04:34.700–05:00.850 | [11](slides.html#11) · [Four ways to reach faith](script.md#acceptance) | Check Back for every household choice and screen size | [Setup · Faith](../../mocks/pages/setup-faith/default.html) · Desktop, default |
| 05:00.850–05:32.400 | [12](slides.html#12) · [Only the right questions remain](script.md#acceptance) | Corrections persist and removed details stay gone after reload | [Setup · Who’s at home](../../mocks/pages/setup-home/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 8 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-007 · Revisiting answers](../../specs/L2.md#l2-007-revisiting-answers) | [Navigate setup questions](../../detailed-designs/onboarding/navigate-setup-questions/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [09](slides.html#9) · 3 → [09](slides.html#9) · 4 → [10](slides.html#10) |
| [L2-009 · Progress and Back](../../specs/L2.md#l2-009-progress-and-back) | [Navigate setup questions](../../detailed-designs/onboarding/navigate-setup-questions/README.md#requirements) | 1 → [05](slides.html#5) · 2 → [06](slides.html#6) · 3 → [04](slides.html#4) · 4 → [04](slides.html#4) |

Music · [Galaxy](https://pixabay.com/music/beats-lo-fi-hip-hop-galaxy-132921/) by Alex-Productions on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
