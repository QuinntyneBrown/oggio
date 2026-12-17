---
name: Bug report
about: Report unexpected behaviour, a broken link or an accessibility barrier.
labels: bug
---

<!--
This issue is public. Use a fictional household and remove personal details,
cookies and secrets. For security issues or exposed data, follow SECURITY.md.
-->

## What happened?

<!-- Describe the task, the result you expected and what happened instead. -->

## Steps to reproduce

<!-- Start with the screen or command. Include the smallest example that shows the problem. -->

## Environment

<!--
Include the commit, browser or operating system when relevant.
For a pick, give the local date, time zone, travel limit and sample or live data.
For an accessibility barrier, describe the input method or assistive technology if helpful.
-->

## Definition of done

<!-- Every software change follows docs/definition-of-done.md in this order. Mark UI-only steps N/A, with a reason, when nothing visible changes. -->

- [ ] Requirements added or updated in `docs/specs` with the engineering-requirements skill
- [ ] `docs/journeys.md` updated when work starts (journey, requirements, completion %)
- [ ] UI: designs confirmed in Magic Patterns before anything else starts (link them)
- [ ] UI: HTML mocks in `docs/mocks` match the Magic Patterns designs (writing-html-mocks skill)
- [ ] UI: design system updated with new or changed components (extracting-design-systems skill)
- [ ] Detailed design added or updated in `docs/detailed-designs` (writing-software-design-documents skill)
- [ ] Implemented with the implementing-incrementally skill using ATDD: a failing Playwright or backend acceptance test first, then the code
- [ ] Requirement statuses and `docs/journeys.md` completion updated at the end; `./ci` passes
