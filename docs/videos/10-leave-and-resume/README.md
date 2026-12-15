# 10 · Leave and resume

Return to a welcome-back screen and carry on from the saved question.

**[Narrated video](10-leave-and-resume.mp4) · 05:15.467** · 12 scenes · 853 script words

[Slides](slides.html) · [Script](script.md) · [Narration](10-leave-and-resume.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:24.123 | [01](slides.html#1) · [Leave and resume](script.md#the-journey) | Return to the first unfinished question in the same browser | [Welcome](../../mocks/pages/welcome/resume.html) · Phone, resume |
| 00:24.123–00:50.107 | [02](slides.html#2) · [Welcome back, Maya](script.md#the-journey) | The quoted question shows exactly where setup paused | [Welcome](../../mocks/pages/welcome/resume.html) · Desktop, resume |
| 00:50.107–01:15.177 | [03](slides.html#3) · [Carry on](script.md#the-experience) | The earlier answers are still there when Maya returns | [Setup · Faith](../../mocks/pages/setup-faith/default.html) · Phone, default |
| 01:15.177–01:41.575 | [04](slides.html#4) · [A pause while typing](script.md#the-experience) | A draft survives a refresh in this tab | [Setup · First name](../../mocks/pages/setup-about/default.html) · Tablet, default |
| 01:41.575–02:06.870 | [05](slides.html#5) · [A familiar place to return](script.md#design-system) | Give Carry on the strongest emphasis | [Welcome screen](../../design-system/components/welcome-screen.html) · Component |
| 02:06.870–02:33.430 | [06](slides.html#6) · [Back at the right question](script.md#design-system) | The heading and progress confirm where the family is | [Onboarding shell](../../design-system/components/onboarding-shell.html) · Component |
| 02:33.430–02:58.768 | [07](slides.html#7) · [Read the saved journey](script.md#implementation) | The same question key drives the greeting and destination | [Inspect a returning session](../../detailed-designs/onboarding/welcome-and-resume-a-household/diagrams/sequence-inspect-a-returning-session.png) · [UML](../../detailed-designs/onboarding/welcome-and-resume-a-household/diagrams/sequence-inspect-a-returning-session.puml) |
| 02:58.768–03:25.962 | [08](slides.html#8) · [Wait for a successful save](script.md#implementation) | Advance once and clear only the submitted draft | [Submit an answer](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-submit-an-answer.png) · [UML](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-submit-an-answer.puml) |
| 03:25.962–03:53.350 | [09](slides.html#9) · [Keep the unfinished answer](script.md#exceptions) | A failed request leaves the draft available for correction | [Setup · First name](../../mocks/pages/setup-about/error.html) · Phone, error |
| 03:53.350–04:19.140 | [10](slides.html#10) · [When the read fails](script.md#exceptions) | Offer recovery without assuming the household is gone | [Unavailable](../../mocks/pages/unavailable/default.html) · Tablet, default |
| 04:19.140–04:47.503 | [11](slides.html#11) · [After setup is complete](script.md#acceptance) | A return visit opens Today with the saved household | [Today](../../mocks/pages/today/default.html) · Desktop, default |
| 04:47.503–05:15.460 | [12](slides.html#12) · [Ready to carry on](script.md#acceptance) | Saved answers outlast the tab · Unsent edits stay local | [Welcome](../../mocks/pages/welcome/resume.html) · Dark phone, resume |

## Requirements and detailed designs

This journey covers 12 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-002 · Resume state](../../specs/L2.md#l2-002-resume-state) | [Welcome and resume a household](../../detailed-designs/onboarding/welcome-and-resume-a-household/README.md#requirements) | 1 → [02](slides.html#2) · 2 → [03](slides.html#3) · 3 → [04](slides.html#4) · 4 → [11](slides.html#11) |
| [L2-006 · Save each answer and resume](../../specs/L2.md#l2-006-save-each-answer-and-resume) | [Save and restore answers](../../detailed-designs/onboarding/save-and-restore-answers/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [03](slides.html#3) · 3 → [10](slides.html#10) · 4 → [11](slides.html#11) |
| [L2-008 · Drafts](../../specs/L2.md#l2-008-drafts) | [Save and restore answers](../../detailed-designs/onboarding/save-and-restore-answers/README.md#requirements) | 1 → [04](slides.html#4) · 2 → [12](slides.html#12) · 3 → [12](slides.html#12) · 4 → [04](slides.html#4) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
