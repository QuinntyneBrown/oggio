# Keep fictional listings in tests

## Overview

[DataServices](../../../../backend/src/Oggio.Infrastructure/DataServices.cs)
registers [FeedStore](../../../../backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs)
as the listing provider in every app environment. Discovery writes a snapshot
of each public source. Both Today and Ahead use those snapshots, and an empty
store yields no picks.

## Requirements

[L2-052](../../../specs/L2.md#l2-052-development-samples) requires test data
to stay inside the test boundary. The [development host test](../../../../backend/tests/Oggio.Tests/RealListingsTests.cs)
checks that a legacy setting cannot enable fictional outings.

## Test configuration

[FamilyHost](../../../../backend/tests/Oggio.Tests/FamilyHost.cs) injects
controlled listings and a fixed clock for backend tests. Browser tests
[intercept requests](../../../../frontend/e2e/fixtures/today.ts) inside
Playwright. Neither mechanism populates the running app’s database.
