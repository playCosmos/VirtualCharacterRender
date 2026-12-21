# Localization audit — source-level string inventory

Repository: playCosmos/VirtualCharacterRender
Branch: `feature/u3-toolkit-only-retirement-20261119`
Audited SHA: `4802e6231bcfd9efd00e75871e3db0fc1dbdb391` (2026-12-21 KST).
Method: static source audit only. No hardware, no runtime execution; every
claim below is reproducible with the commands shown. This document feeds the
M3-G acceptance item "test localization and keyboard accessibility"
(`docs/COMMERCIAL_READINESS_PLAN.md`) at its source level; physical
confirmation remains a separate evidence class.

## Evidence hierarchy (inherited from u1-ui-parity-audit.md)

- Implemented: user-facing strings exist in source in one language. This is
  NOT a pass for "localized".
- Automated: an EditMode test or repository validator exercises the contract.
- Physical: operator-controlled Windows/macOS GUI sessions, including real
  Korean IME composition. Never inherit this from hosted CI.
- Status labels: Complete / Partial / Missing / Intentional follow the parity
  audit definitions.

## Finding 1 — there is no localization mechanism at all

No string table, translation layer or language switch exists anywhere in
`unity/Assets/VCR`:

```bash
# All empty on the audited SHA:
grep -rn "StringTable\|UiText\|CurrentLanguage\|SetLanguage" \
  unity/Assets/VCR --include="*.cs"
find unity/Assets/VCR \( -name "*.uxml" -o -name "*.uss" \) | wc -l   # 0
grep -rl "[가-힣]" unity/Assets --include="*.cs" | wc -l              # 0
```

The UI is built entirely in code (no `.uxml` documents); every user-facing
string is a hardcoded English C# literal. There are zero Hangul characters
anywhere under `unity/Assets`.

## Finding 2 — string inventory (reproducible counts)

| Surface | Location | Count command | Count | Language state |
|---|---|---|---|---|
| Workspace shell labels/status | `Runtime/UI/WorkspaceToolkitShell*.cs` partials | `grep -rcE '\.text = "' unity/Assets/VCR/Runtime/UI --include="*.cs"` (summed) | 91 assignments | English literals only |
| Tooltips / help text | same tree | `grep -rh "\.tooltip = " ... \| wc -l` | 21 | English literals only |
| Native Settings window labels | `Runtime/UI/DesktopNativeSettingsWindow.cs` (`NewControl` call sites fed by label arrays/callers) | `grep -c "NewControl(" ...` | 5 call sites, all literal-fed | English literals only |
| Error/status messages surfaced in UI | status `.text` assignments and store error strings (e.g. `ModelLibraryStore`, `RuntimeConfigurationStore`) | per-file review | — | English literals only |

Largest concentrations: `WorkspaceToolkitShell.cs` (64),
`WorkspaceToolkitShell.RuntimeLog.cs` (26), `WorkspaceToolkitShell.ModelSession.cs`
(24). Any future translation effort must cover these three files first.

## Finding 3 — Korean IME *input* is supported even though the chrome is English

Text fields handle CJK composition deliberately:

- `WorkspaceToolkitShell.FeatureSearch.cs` guards workspace navigation keys
  during Korean/Japanese/Chinese composition (`IsWorkspaceSearchImeComposing`,
  plus a one-frame commit grace period for the Unity 6 IME quirk where
  `compositionString` clears before the confirming Enter is dispatched).
- The source comment itself records the boundary: "An empty composition
  string is still NOT proof of full platform IME parity; physical
  Windows/macOS composition acceptance remains open."

So a Korean user can type Korean into fields today; they simply read an
English interface. Input support and chrome translation are independent
gaps and must not be conflated in acceptance notes.

## Finding 4 — the M3 plan assumes localization testing but defines no system

`docs/M3_DISTRIBUTION_PLAN.md` (M3-G) lists "Accessible keyboard/DPI/
localization tests" and `docs/M3_PRIVACY_SUPPORT.md` states keyboard
navigation, localization and high-DPI behavior "require final clean-account
GUI tests on both OSes". No document defines what "localized" means for this
product yet — there is no second language to test.

## Assessment against commercial 1.0

| Item | Status | Evidence | Risk if ignored |
|---|---|---|---|
| UI chrome translation (ko or any second language) | Missing | Findings 1–2: zero mechanism, ~135+ English literals | Support and first-run manual must state the interface language explicitly; marketing cannot claim a localized UI |
| Korean IME input into fields | Partial | Finding 3: source guards exist; physical composition acceptance open (#41 parity table) | Silent misfires of workspace shortcuts during composition would be reported as bugs, not features |
| Language decision recorded (ADR-level) | Missing | No ADR covers interface language scope | Scope creep late in M3/M4; inconsistent support answers |

## Recommendation (owner decision required)

Two coherent postures exist; both are acceptable for 1.0, mixing them is not:

1. **English-only 1.0** — document the interface language in the first-run
   manual and release notes as a known limitation (same pattern ADR-0031
   proposes for FBX). Cheapest; keeps the M3 evidence matrix bounded. If this
   posture is chosen, record it as an ADR so the decision is not relitigated
   per release.
2. **Introduce a minimal string table before RC** — extract the three
   hotspot files' literals into one code-owned catalog (no package needed;
   `StringTable` assets or a static dictionary both fit the zero-dependency
   posture of ADR-0032). This is a refactor with real regression surface in
   the largest UI file and should not be started after feature freeze.

Either way, physical Korean IME composition acceptance stays open until a
webcam/macOS session runs it (runbook §1–§2); this audit does not close it.

## Revisit conditions

- When an owner decision on interface-language scope exists (new ADR or an
  amendment to the commercial readiness plan).
- When a second language is actually added: re-run the inventory commands
  above and extend this document with per-surface translation coverage.
- Never mark "localization tested" in M3-G from source evidence alone — the
  parity audit's physical class governs.