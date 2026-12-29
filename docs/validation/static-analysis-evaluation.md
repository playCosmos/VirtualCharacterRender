# Static analysis tooling evaluation — decision record

Repository: playCosmos/VirtualCharacterRender
Branch: `feature/u3-toolkit-only-retirement-20261119`
Evaluated SHA: `bb959a8e` (2026-12-21 KST).
Question raised during commercial-readiness work: should the repository adopt
`.editorconfig` severity tuning and/or Roslyn analyzers before M3/M4?

## Current state (verified on the audited SHA)

```bash
ls .editorconfig unity/.editorconfig        # -> neither exists
grep -rn "analyzer" .github/workflows/*.yml # -> no analyzer steps
grep -n -i "analyzer\|lint\|static analysis" docs/COMMERCIAL_READINESS_PLAN.md
# -> no plan-level requirement; issue tracker has no open static-analysis item
```

The repository's existing quality gates are structural and behavioral:

- `tools/validate-repository-structure.py` (repository lint, CI-required)
- P0–P13 Unity Editor source-free validation chain + reproducibility pins
- U3 legacy-UI retirement audit (`--strict-p1 --strict-global`)
- EditMode NUnit regression layer in CI (64 tests green on the pinned editor;
  see `docs/EDITMODE_TESTS.md`)

## Evidence considered

1. **Quality policy #1** (`docs/COMMERCIAL_READINESS_PLAN.md`): every fix must
   link to a reproducible failure, demonstrated risk or contractual
   requirement — "avoid speculative refactors and new dependencies for their
   own sake." No defect class has been observed that the current gates miss
   and an analyzer would catch.
2. **Editor-version drift is real in this repository**: `GetInstanceID()` is
   warning-level on the pinned 6000.3.25f1 but error-level obsolete on a local
   6000.6.x open (CS0619 across ~8 files). Compiler/analyzer diagnostics are
   therefore pin-sensitive; any analyzer baseline tuned outside the pinned
   editor produces noise or false confidence at the boundary. CI's pinned
   editor remains authoritative, exactly as documented for test-framework
   versions in `docs/EDITMODE_TESTS.md`.
3. **Zero-dependency posture**: ADR-0032 (Proposed) commits 1.0 to no new
   runtime/service dependencies; an analyzer NuGet package would be the first
   build-time dependency and deserves the same scrutiny. `.editorconfig`
   tuning of Unity's *built-in* analyzers adds no dependency, but also no
   demonstrated catch yet.

## Decision

**Defer.** Do not add `.editorconfig` severity rules or analyzer packages for
1.0. Record this evaluation so the question is not relitigated without new
evidence (same pattern as ADR-0031/0032: decision + revisit conditions).

## Revisit conditions

Adopt incrementally when either trigger fires:

1. A reproducible defect class slips through P0–P13, repository validation and
   the EditMode layer that a specific analyzer rule would have caught — file
   it with the failing example attached (quality policy #1).
2. The M4 RC tooling review explicitly requires a baseline.

If adopted later, preferred order:

1. `.editorconfig` severity tuning for Unity's built-in analyzers only
   (zero new dependencies; consistent with ADR-0032), validated on the pinned
   editor in CI before merging.
2. Only then consider an analyzer package, via its own ADR.

Never tune severities against a non-pinned editor alone — the CS0619 drift
above is the standing example of why.