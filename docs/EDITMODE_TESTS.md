# EditMode regression tests

Status: **active; first NUnit layer** (2026-12-18). This document defines where
the repository's automated unit tests live, how they run and the conventions
they follow. It complements — never replaces — the P0–P13 source-free Unity
validation chain, native Player smokes and physical hardware acceptance.

## Location and assembly

- `unity/Assets/VCR/Tests/EditMode/` holds EditMode tests in the
  `VCR.Tests.EditMode` assembly (Editor-only platform constraint,
  `UNITY_INCLUDE_TESTS` define constraint).
- The assembly references only public runtime contracts:
  `VCR.Runtime.Core`, `VCR.Runtime.Application`, `VCR.Runtime.Scene` plus
  `UnityEngine.TestRunner` / `UnityEditor.TestRunner`.
- `com.unity.test-framework` 1.4.6 is already resolved inside the pinned
  `packages-lock.json` graph; adding tests does **not** change
  `manifest.json` or require a lock regeneration. Do not add new package
  dependencies for test convenience without an ADR-level review.

## Current coverage

| Fixture | Contract under test | Commercial gate relevance |
|---|---|---|
| `BoundedTextFileTests` | Bounded UTF-8 read/validate/atomic-write, BOM handling, backup retention semantics | Foundation of every versioned store (M1 configuration recovery) |
| `RuntimeConfigurationStoreTests` | Versioned config load/save round trip, corrupt primary/backup fail-closed recovery, future-version protection, repair-save clearing | M1 first-run and configuration recovery (#30) |
| `ModelSessionControllerTests` | Remembered-VRM decision table, success-only persistence, explicit unload, CLI precedence, real file probing | U2 model session; VRM restore journeys (#30/#41) |
| `LatestValueBufferTests` | Lock-free latest-value handoff under concurrent producers | Tracking pipeline frame-cost contract (ADR-0014) |

Extend this table in the same commit that adds a fixture. Prefer testing
public runtime services with real temporary files and PlayerPrefs over mocks;
the repository's failure-containment rules are behavioral contracts, not
interface shapes.

## How CI runs them

`.github/workflows/unity-source-free.yml` runs `game-ci/unity-test-runner@v4`
in EditMode after the P0–P13 source-free PASS and before P1 workspace
generation, on every trigger of that workflow (pinned Unity 6000.3.25f1,
Windows Mono image). Code coverage stays at the action default because
`coverageEnabled: false` is currently broken upstream
(game-ci/unity-test-runner#347: the emitted `--no-coverageEnabled` argument
is rejected by the strict game-ci/cli parser before Unity starts); revisit
when that issue resolves. Test results are archived as the
`vcr-editmode-tests-<run>-<attempt>` artifact with a 30-day retention,
matching the source-free evidence pattern.

A failing test fails the workflow before any Player build starts. Hosted test
success is **S-level evidence only**: it never substitutes for native Player
smokes (N) or physical hardware sessions (G/R).

## Conventions

1. One fixture per runtime contract; name files `<Contract>Tests.cs`.
2. Create a unique temporary directory in `[SetUp]` and delete it recursively
   in `[TearDown]`; never write inside the Unity project during tests.
3. Save and restore any PlayerPrefs keys a test touches (see
   `ModelSessionControllerTests`).
4. Keep tests deterministic: no wall-clock sleeps, no network, no scene
   loading, no reliance on execution order between fixtures.
5. Assert behavior described by the source contract; add a comment naming the
   implementation file so reviewers can trace intent.
6. Every new test must link to a reproducible failure, demonstrated risk or
   contractual requirement (quality policy #1 in
   `COMMERCIAL_READINESS_PLAN.md`); no speculative coverage.

## Running locally

With the pinned editor installed:

```bash
Unity -batchmode -projectPath unity \
  -runTests -testPlatform EditMode \
  -testResults "$PWD/editmode-results.xml" \
  -logFile "$PWD/editmode-unity.log"
```

Exit code 0 means all discovered tests passed. Inspect the XML results for
failures; `editmode-unity.log` contains compiler and test-runner output. A
newer editor (for example 6000.6.x) can compile-check the assembly, but only
the pinned 6000.3.25f1 result is CI evidence.

## Revisit conditions

- If the test suite grows beyond what a warm-Library CI step absorbs
  comfortably, split PlayMode tests into their own gated job.
- If `com.unity.test-framework` ever leaves the resolved lock graph (for
  example after an upstream package update), re-pin it explicitly instead of
  letting resolution drift.