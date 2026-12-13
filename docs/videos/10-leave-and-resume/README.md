# 10 · Leave and resume

Return to a welcome-back screen and carry on from the saved question.

**[Music preview](10-leave-and-resume.preview.mp4) · 05:50.800** · 12 scenes · 853 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:28.550 | [01](slides.html#1) · [Leave and resume](script.md#the-journey) | Return to the first unfinished question in the same browser | [Welcome](../../mocks/pages/welcome/resume.html) · Phone, resume |
| 00:28.550–00:55.900 | [02](slides.html#2) · [Welcome back, Maya](script.md#the-journey) | The quoted question shows exactly where setup paused | [Welcome](../../mocks/pages/welcome/resume.html) · Desktop, resume |
| 00:55.900–01:24.050 | [03](slides.html#3) · [Carry on](script.md#the-experience) | The earlier answers are still there when Maya returns | [Setup · Faith](../../mocks/pages/setup-faith/default.html) · Phone, default |
| 01:24.050–01:54.200 | [04](slides.html#4) · [A pause while typing](script.md#the-experience) | A draft survives a refresh in this tab | [Setup · First name](../../mocks/pages/setup-name/default.html) · Tablet, default |
| 01:54.200–02:22.750 | [05](slides.html#5) · [A familiar place to return](script.md#design-system) | Give Carry on the strongest emphasis | [Welcome screen](../../design-system/components/welcome-screen.html) · Component |
| 02:22.750–02:54.100 | [06](slides.html#6) · [Back at the right question](script.md#design-system) | The heading and progress confirm where the family is | [Onboarding shell](../../design-system/components/onboarding-shell.html) · Component |
| 02:54.100–03:21.450 | [07](slides.html#7) · [Read the saved journey](script.md#implementation) | The same question key drives the greeting and destination | [Inspect a returning session](../../detailed-designs/onboarding/welcome-and-resume-a-household/diagrams/sequence-inspect-a-returning-session.png) · [UML](../../detailed-designs/onboarding/welcome-and-resume-a-household/diagrams/sequence-inspect-a-returning-session.puml) |
| 03:21.450–03:52.000 | [08](slides.html#8) · [Wait for a successful save](script.md#implementation) | Advance once and clear only the submitted draft | [Submit an answer](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-submit-an-answer.png) · [UML](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-submit-an-answer.puml) |
| 03:52.000–04:20.550 | [09](slides.html#9) · [Keep the unfinished answer](script.md#exceptions) | A failed request leaves the draft available for correction | [Setup · First name](../../mocks/pages/setup-name/error.html) · Phone, error |
| 04:20.550–04:49.100 | [10](slides.html#10) · [When the read fails](script.md#exceptions) | Offer recovery without assuming the household is gone | [Unavailable](../../mocks/pages/unavailable/default.html) · Tablet, default |
| 04:49.100–05:19.250 | [11](slides.html#11) · [After setup is complete](script.md#acceptance) | A return visit opens Today with the saved household | [Today](../../mocks/pages/today/default.html) · Desktop, default |
| 05:19.250–05:50.800 | [12](slides.html#12) · [Ready to carry on](script.md#acceptance) | Saved answers outlast the tab · Unsent edits stay local | [Welcome](../../mocks/pages/welcome/resume.html) · Dark phone, resume |

## Requirements and detailed designs

This journey covers 12 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-002 · Resume state](../../specs/L2.md#l2-002-resume-state) | [Welcome and resume a household](../../detailed-designs/onboarding/welcome-and-resume-a-household/README.md#requirements) | 1 → [02](slides.html#2) · 2 → [03](slides.html#3) · 3 → [04](slides.html#4) · 4 → [11](slides.html#11) |
| [L2-006 · Save each answer and resume](../../specs/L2.md#l2-006-save-each-answer-and-resume) | [Save and restore answers](../../detailed-designs/onboarding/save-and-restore-answers/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [03](slides.html#3) · 3 → [10](slides.html#10) · 4 → [11](slides.html#11) |
| [L2-008 · Drafts](../../specs/L2.md#l2-008-drafts) | [Save and restore answers](../../detailed-designs/onboarding/save-and-restore-answers/README.md#requirements) | 1 → [04](slides.html#4) · 2 → [12](slides.html#12) · 3 → [12](slides.html#12) · 4 → [04](slides.html#4) |

Music · [Galaxy](https://pixabay.com/music/beats-lo-fi-hip-hop-galaxy-132921/) by Alex-Productions on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
