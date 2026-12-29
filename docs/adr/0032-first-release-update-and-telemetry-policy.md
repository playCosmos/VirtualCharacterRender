# ADR-0032: First-release update and telemetry policy — manual updates, zero telemetry

- Status: Proposed
- Date: 2026-12-18
- Supersedes: none (implements the privacy boundary already stated in M3)

## Context

The commercial readiness plan requires a user-facing privacy statement with
"no unannounced telemetry, updater or background network service," while most
commercial desktop applications ship some update mechanism. The product also
runs local-only by default: configuration, model library and session
checkpoints live under `Application.persistentDataPath`, diagnostics export is
operator-initiated, and tracking inference stays on-device. A commercial 1.0
must choose an update/telemetry posture that keeps the privacy statement true
without stranding users on stale builds.

## Decision

Proposed: for the first commercial release —

1. **No automatic updater.** Ship a documented manual update path: download
   from the official distribution page, verify the published SHA-256 and
   source identity sidecars (the provenance pattern already used by CI
   artifacts), replace the application, keep user data.
2. **Zero telemetry.** No analytics, crash auto-upload or phone-home service.
   Crash dumps and diagnostic ZIPs are produced locally and shared only after
   explicit operator review (already an M3 privacy rule).
3. **No background network services** beyond the already-declared protocol
   listeners (VMC/OSC/WebSocket) that exist solely because the user enabled a
   tracking/event source.

Evidence still required before accepting: owner confirmation; a support-load
estimate for manual updates at expected install base size; confirmation that
the distribution page can publish verifiable sidecars per release (#28/#29
gates).

## Alternatives

1. **Opt-in update checker with anonymous telemetry** — rejected for 1.0: it
   complicates the privacy statement, adds a network surface to audit and a
   service to maintain before the support process exists.
2. **Full silent auto-update (e.g., packaged installer with background
   service)** — rejected: strongest convenience but heaviest release-engineering
   and privacy burden; revisit if the install base outgrows manual updates.
3. **No update story at all** — rejected: users on stale builds generate
   avoidable support load against unfixed severity-0/1 issues.

## Consequences

- Positive: the privacy statement stays literally true; no new runtime
  dependency, permission prompt or firewall surface for 1.0; release
  verification reuses existing SHA/source sidecar tooling.
- Cost: users must check for updates manually; support must document the
  verify-and-replace procedure per platform (Windows signed archive, macOS
  notarized `.app`).
- Future telemetry, if ever added, requires a new ADR that amends this one and
  an updated privacy statement — never a silent addition.

## Validation

- PASS: release artifacts publish SHA-256/source sidecars; the manual documents
  verify-and-replace on both platforms; no network request is observable in a
  default session except user-enabled protocol listeners (verifiable with a
  local packet capture or listener audit).
- FAIL: any build phones home by default, bundles an updater service, or the
  privacy statement overstates what the product does.

## Revisit conditions

Reopen when support feedback shows manual updates are failing at scale, when
an enterprise channel requires fleet management, or when a future release
introduces licensed services that justify a network presence.