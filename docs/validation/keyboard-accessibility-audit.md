# Keyboard accessibility audit — source-level inventory

Repository: playCosmos/VirtualCharacterRender
Branch: `feature/u3-toolkit-only-retirement-20261119`
Audited SHA: `4802e6231bcfd9efd00e75871e3db0fc1dbdb391` (2026-12-21 KST).
Method: static source audit only. Feeds the M3-G acceptance item "test
localization and keyboard accessibility" (`docs/COMMERCIAL_READINESS_PLAN.md`)
at its source level; it extends — never replaces — the physical GUI evidence
required by `docs/validation/u1-ui-parity-audit.md` and
`docs/PHYSICAL_ACCEPTANCE_RUNBOOK.md`.

## Evidence hierarchy

Same classes as the parity audit: Implemented / Automated / Physical /
Blocked, with Complete / Partial / Missing / Intentional status labels.
Source-verified shortcut handling is **Implemented**, not a pass: only an
operator session on real Windows/macOS GUI can confirm traversal order,
focus visibility and screen-reader behavior.

## Finding 1 — keyboard command surface (source-verified)

| Shortcut | Behavior | Source |
|---|---|---|
| Ctrl+K / Cmd+K | Open FeatureSearch | `WorkspaceToolkitShell.FeatureSearch.cs:75` |
| Escape | Close FeatureSearch; cancel tab drag; cancel panel drag | `FeatureSearch.cs:82`, `WorkspaceToolkitShell.cs:2918,3076` |
| Up / Down arrows | Navigate FeatureSearch results | `FeatureSearch.cs:222-226` |
| Return / KeypadEnter | Activate selected FeatureSearch result | `FeatureSearch.cs:238` |
| Ctrl+Left / Ctrl+Right | Reorder the focused dock panel — a keyboard alternative to drag-and-drop | `WorkspaceToolkitShell.cs:2897-2898` |

The IME composition guard (`IsWorkspaceSearchImeComposing` plus a one-frame
commit grace period for the Unity 6 IME quirk) keeps CJK composition keys out
of workspace command handling while composing. This is deliberate, documented
in source, and its physical acceptance remains open (see localization audit,
Finding 3).

## Finding 2 — focus management in the Toolkit shell

- `focusController.focusedElement` is read for GUI probes and to restore the
  pre-search focus after FeatureSearch closes (`_featureSearchPreviousFocus`;
  a dock rebuild intentionally invalidates it rather than persisting a stale
  target). Source: `WorkspaceToolkitShell.cs:2021-2027,2143-2145`,
  `FeatureSearch.cs:28-30,173`.
- No custom `:focus` styling exists in code; the shell relies on UI Toolkit's
  default focus indication. Whether that ring is visible against the dark
  theme at 100%/high DPI is a **physical** question — recorded as open below,
  not assumed either way.

## Finding 3 — native Settings window: real controls, but owner-drawn buttons hide keyboard focus (defect)

`DesktopNativeSettingsWindow.cs` builds a real top-level window with Win32
common controls (`CreateWindowExW`; BUTTON/STATIC/EDIT), so OS-level Tab
traversal and screen-reader exposure apply to the static/edit controls.
Buttons, however, are `BS_OWNERDRAW` (style `0xB`, line 33) and rendered by
`DrawButton` (line 306):

```bash
grep -n "itemState" unity/Assets/VCR/Runtime/UI/DesktopNativeSettingsWindow.cs
# -> only the DrawItem struct field declaration (line 115); never read.
```

Consequences, all source-provable:

1. `WM_DRAWITEM` delivers `ODS_FOCUS` in `itemState`, but `DrawButton` never
   inspects it — **a keyboard-focused button shows no focus indication**.
2. The same applies to press/hotlight states (`ODS_SELECTED`, hot tracking):
   mouse users get no pressed feedback beyond the active-navigation category
   highlight.

Severity assessment: P2 (keyboard-only operators cannot see which Settings
button has focus; mouse-driven operation is unaffected). Fix shape when
accepted: render `DrawFrameControl`/focus rectangle when
`(item.itemState & 0x0010) != 0`, and optionally an inset border for
`ODS_SELECTED`. The macOS path uses the project-owned AppKit bridge in the
same file; its button rendering must be checked for the same gap during the
physical session (the parity audit records only a P/Invoke geometry smoke,
not focus rendering).

## Finding 4 — what source evidence cannot close

| Item | Why it stays open | Required evidence class |
|---|---|---|
| Full Tab traversal order across docks/tabs | UI Toolkit traversal depends on runtime element tree and panel settings | Physical Windows + macOS session (runbook §1–§2) |
| Focus ring visibility vs dark theme, at high DPI | Default theme rendering is a GPU/compositor outcome | Physical observation (#18 GUI transparency family) |
| Screen-reader behavior on Toolkit elements (Narrator/VoiceOver) | UI Toolkit accessibility tree exposure is runtime behavior | Physical session with a screen reader enabled |
| Korean IME composition during search/fields | Documented source guards exist; platform parity explicitly unproven | Physical Windows/macOS composition test (#41) |
| AppKit bridge button focus rendering | Source shows the Win32 gap; the bridge is separately implemented | macOS physical session + bridge source review at fix time |

## Status summary

| Item | Status | Evidence | Risk |
|---|---|---|---|
| Keyboard shortcuts for search/navigation/dock reorder | Implemented (source) | Finding 1 table; hosted Windows GUI previously verified OS-keyboard FeatureSearch per parity audit | P2 — physical re-verification pending |
| IME composition guard | Partial | Source guards + documented Unity 6 quirk handling | P2 — physical composition open |
| Focus restoration after search modal | Implemented (source) | `_featureSearchPreviousFocus` flow | P3 |
| Owner-drawn Settings button focus/press indication | Missing (defect) | Finding 3: `itemState` never read | P2 — tracked as #47; fix before RC if keyboard-only support is claimed |
| Toolkit default focus ring visibility | Blocked (physical) | Finding 4 table | P2 |

## Revisit conditions

- When the owner-drawn focus defect is fixed: re-run the `itemState` grep and
  record the rendering branch added.
- When a physical GUI session runs: attach its observations to this document
  under Finding 4 rather than editing the source-level findings.
- If keyboard-only operation becomes a marketed feature, promote every P2 row
  above to a blocking acceptance item in the M3 ledger.