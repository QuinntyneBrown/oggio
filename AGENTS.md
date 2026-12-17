# Oggio — Today, for your family

Oggio recommends one or two local outings that fit your family’s interests and schedule.

*Oggi* means “today” in Italian. The sun in the final *o* represents one outing picked for your family.

## Definition of done

Every issue that changes software must meet the [definition of done](docs/definition-of-done.md) in order. Update the requirements, then the journeys. For UI work, confirm the Magic Patterns designs, then the HTML mocks, then the design system. Then write the detailed design. Implement with ATDD, starting from a failing Playwright or backend acceptance test.

## Testing rules

- The design system does not follow TDD and has no unit tests. This covers [`docs/design-system`](docs/design-system/README.md) and the [`@oggio/components`](frontend/projects/components/README.md) library. Do not add `*.spec.ts` files under `frontend/projects/components`. Check components with the catalog: `npm run test:catalog` from `frontend`.
