# EditMode regression tests

Status: **active; first NUnit layer** (2026-12-18). This document defines where
the repository's automated unit tests live, how they run and the conventions
they follow. It complements — never replaces — the P0–P13 source-free Unity
validation chain, native Player smokes and physical hardware acceptance.

## Location and assembly

- `unity/Assets/VCR/Tests/EditMode/` holds EditMode tests in the
  `VCR.Tests.EditMode` assembly (Editor-only platform constraint,
  `UNITY_INCLUDE_TESTS` define constraint).
- The same assembly contains its batch entry point
  `VCR.Tests.Editor.EditModeTestBatch.RunAndExit`, which executes the suite
  through `UnityEditor.TestTools.TestRunner.Api.TestRunnerApi` and exits
  0/1 like every other batch validation in this repository.
- The assembly references only public runtime contracts:
  `VCR.Runtime.Core`, `VCR.Runtime.Application`, `VCR.Runtime.Scene` plus
  `UnityEngine.TestRunner` / `UnityEditor.TestRunner`.
- `com.unity.test-framework` resolves to **1.6.0 as a Unity 6000.3.25f1
  builtin** inside the pinned `packages-lock.json` graph; adding tests does
  **not** change `manifest.json` or require a lock regeneration. Do not add
  new package dependencies for test convenience without an ADR-level review.
  Note: opening the project with a newer editor (for example 6000.6.x) can
  re-resolve it to a different builtin version locally; CI on the pinned
  editor is authoritative, and the batch entry point's API usage was verified
  against the test-framework 1.6 documentation surface.
- Namespace pitfall: inside `VCR.Tests.*`, bare `Application`/`Environment`
  resolve to sibling VCR namespaces, not UnityEngine types — qualify them
  (`UnityEngine.Application.dataPath`).

## Current coverage

| Fixture | Contract under test | Commercial gate relevance |
|---|---|---|
| `BoundedTextFileTests` | Bounded UTF-8 read/validate/atomic-write, BOM handling, backup retention semantics | Foundation of every versioned store (M1 configuration recovery) |
| `RuntimeConfigurationStoreTests` | Versioned config load/save round trip, corrupt primary/backup fail-closed recovery, future-version protection, repair-save clearing | M1 first-run and configuration recovery (#30) |
| `ModelSessionControllerTests` | Remembered-VRM decision table, success-only persistence, explicit unload, CLI precedence, real file probing | U2 model session; VRM restore journeys (#30/#41) |
| `LatestValueBufferTests` | Lock-free latest-value handoff under concurrent producers | Tracking pipeline frame-cost contract (ADR-0014) |
| `EventRuntimeConfigurationStoreTests` | Event-rule persistence defaults, max-command clamping [1,256], corrupt/future/old-version fail-closed, bounds validated before disk write | U1 Events dock Save/Reload; rule-set bound contract (#30) |
| `ModelLibraryStoreTests` | Explicit VRM catalog: absolute-path registration with real-file requirement, duplicate/full guards, backup rotation, manual-backup recovery boundary | U2 model library journeys (#41) |
| `ModelSessionSnapshotStoreTests` | Operator checkpoint metadata, empty-profile vs interrupted-profile semantics, damaged/future-document abort gate, read-only backup preview, references never opened | U2 session checkpoints; evidence reviewability (#30/#41) |

Extend this table in the same commit that adds a fixture. Prefer testing
public runtime services with real temporary files and PlayerPrefs over mocks;
the repository's failure-containment rules are behavioral contracts, not
interface shapes.

## How CI runs them

`.github/workflows/unity-source-free.yml` runs the suite through a second
`game-ci/unity-builder@v4` invocation (`buildMethod:
VCR.Tests.Editor.EditModeTestBatch.RunAndExit`) after the P0–P13 source-free
PASS and before P1 workspace generation, on every trigger of that workflow
(pinned Unity 6000.3.25f1, Windows Mono image).

The builder path is deliberate: `game-ci/unity-test-runner@v4` fails its
file-based Unity Personal license activation with "Code 400 TimeStamp
validation failed" (game-ci/unity-test-runner#336, open) while the builder's
randomized machine-ID activation succeeds on the same secret in the same run.
The batch entry point mirrors `P13BatchValidation`: it writes
`Builds/Validation/editmode-tests.json` (counts, first failure) plus
best-effort NUnit XML `editmode-tests.xml`, then exits 0/1. Execution uses the
documented EditMode-only `runSynchronously` mode — `Execute()` returns only
after every discovered test has finished — so no in-batch watchdog is needed;
the CI step timeout (25 min) remains the outer backstop against a stalled run.

Results are archived as the `vcr-editmode-tests-<run>-<attempt>` artifact with
a 30-day retention, matching the source-free evidence pattern. A failing test
fails the workflow before any Player build starts. Hosted test success is
**S-level evidence only**: it never substitutes for native Player smokes (N)
or physical hardware sessions (G/R).

First green run: Unity P0-P13 validation [run 50298472066](https://github.com/playCosmos/VirtualCharacterRender/actions/runs/50298472066) on source `7d541d74` — `editmode-tests.json` reports **34/34 passed, 0 failed, 0 skipped** on Unity 6000.3.25f1 (artifact `vcr-editmode-tests-50298472066-1`).

Suite expansion record: [run 50702012435](https://github.com/playCosmos/VirtualCharacterRender/actions/runs/50702012435) on source `4802e623` — **64/64 passed, 0 failed, 0 skipped** on Unity 6000.3.25f1 after adding the EventRuntimeConfigurationStore, ModelLibraryStore and ModelSessionSnapshotStore fixtures (30 new tests).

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
7. Keep fixtures plain NUnit: the batch entry point runs EditMode with
   documented `runSynchronously` semantics, which filter out multi-frame
   `[UnityTest]` / `[UnitySetUp]` scaffolding. If such tests are ever needed,
   switch `EditModeTestBatch` to an asynchronous pump mode in the same change.
8. Do not use `Assert.Multiple`: the NUnit build resolved through this
   repository's pinned lock graph does not provide it (compile error CS0117
   observed on a local 6000.6.x open). Use sequential assertions instead.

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