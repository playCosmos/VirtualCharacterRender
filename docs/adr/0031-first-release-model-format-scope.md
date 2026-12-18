# ADR-0031: First commercial release model-format scope — VRM only, FBX deferred

- Status: Proposed
- Date: 2026-12-18
- Supersedes: none (clarifies the runtime boundary already assumed by U2 and the P1 UI contracts)

## Context

The product loads VRM 0.x/1.0 through UniVRM. Every user-facing surface
(Sources panel, native Settings model page, model library, session
checkpointing) currently reports FBX as unsupported rather than pretending an
importer exists. Commercial users of VTuber-adjacent tools frequently expect
FBX avatars (Ready Player Me exports, Booth packages, legacy VRChat-style
assets). Shipping 1.0 without any FBX path is a scope decision with support
and marketing consequences; shipping one hastily adds an unvalidated runtime
adapter to the critical path.

## Decision

Proposed: the first commercial release supports **VRM 0.x and 1.0 only**.

- Keep reporting "FBX unsupported" everywhere until a verified runtime load/
  unload/validation adapter exists (the U2 rule: never treat an Editor import
  or a `.fbx` string as working runtime support).
- Document FBX as a known limitation in the first-run manual and release
  notes, with the recommended conversion path (Blender/UniVRM export to VRM).
- Do not build a partial FBX importer merely to remove the limitation label.

Evidence still required before accepting: owner confirmation of the scope;
beta-stage demand signal (frequency of FBX requests in support feedback);
an estimate of the validated FBX adapter effort against the M2/M3 gates.

## Alternatives

1. **Ship with a basic FBX importer** — rejected for 1.0: rig/material/
   expression mapping quality is unvalidated, and it would consume the same
   physical-acceptance budget already deferred by hardware availability.
2. **Silently omit any FBX mention** — rejected: users discover the gap late;
   an explicit "unsupported" report plus documented conversion path is more
   trustworthy than absence.
3. **Accept third-party VRM conversion as a support procedure only** — kept
   as part of option 1's documentation, not a product feature.

## Consequences

- Positive: one validated model format keeps the M2 evidence matrix bounded;
  no new runtime dependency or asset pipeline before commercial gates pass.
- Cost: some prospective users need an external conversion step; support must
  answer FBX questions with a documented path, not a roadmap promise.
- The remembered-model session (U2) stays VRM-only by construction; no
  migration work is triggered by this decision.

## Validation

- PASS: release notes and first-run manual state the VRM-only scope and the
  conversion path; UI surfaces continue to report FBX as unsupported without
  claiming an importer; no code path accepts `.fbx` as a loadable model.
- FAIL: any user-facing text implies FBX loading works, or a release artifact
  bundles an unvalidated FBX adapter.

## Revisit conditions

Reopen when beta support feedback shows sustained FBX demand, or when a
maintained runtime FBX/UniVRM-compatible adapter can pass the same physical
acceptance gates as VRM (load/unload/validation/restore).