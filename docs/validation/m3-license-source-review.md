# M3 license/security review — source-level evidence ledger

Repository: playCosmos/VirtualCharacterRender
Branch: `feature/u3-toolkit-only-retirement-20261119`
Audited SHA: `4802e6231bcfd9efd00e75871e3db0fc1dbdb391` (2026-12-21 KST).
Companion to `docs/M3_LICENSE_SECURITY_REVIEW.md` (issue #29): this document
gathers **source-level evidence only** for the rows that can be verified from
the pinned repository state. It is not legal approval, and no row below is
marked PASS — each records what was verified, where the license text lives,
and exactly what remains blocked on final artifacts or owner review.

Tool outputs regenerated locally on this SHA (pin verification PASS;
license/distribution audit PENDING by design):

```bash
python3 tools/audit-third-party-dependencies.py --output dependency-inventory.json
python3 tools/generate-m3-sbom.py --output m3-source-sbom.cdx.json
# Local copies: D:\Workspace\VCR-Artifacts\m3-review\ (2026-12-21)
```

## Row-by-row source evidence

### 1. Unity Editor + Player runtime — BLOCKED on owner entitlement check

Not verifiable from source. The owner must confirm the Unity Personal/Pro
entitlement covers distribution of the built Players (CI activates a Personal
license via `UNITY_LICENSE`; see workflow logs). No source action possible.

### 2. URP and builtin packages — evidence gathered; companion-license review pending

Every resolved package in `unity/Library/PackageCache` ships its own license
file, e.g.:

- `com.unity.render-pipelines.universal@9b1eb8be54e0/LICENSE.md` — verified:
  "Unity Companion License for Unity-dependent projects" (© 2020 Unity
  Technologies ApS).
- `com.unity.render-pipelines.universal-config@561422b74439/LICENSE.md` present.

Builtin modules are covered by the Unity platform entitlement rather than a
per-package redistribution grant; the reviewer must confirm Companion License
terms for shipping them inside distributed Players. Status: evidence located,
approval pending.

### 3. UniVRM / UniGLTF / VRM10 (v0.131.2 git pins) — MIT verified; one gap found

| Package | License text location | Identified license | SHA-256 (first 16 hex) |
|---|---|---|---|
| `com.vrmc.gltf@75b3f33fb8d1` | `LICENSE.md` in package root | MIT, © 2018 ousttrue | `d49517e10318ead7` |
| `com.vrmc.univrm@cfe2893c7cc6` | `LICENSE.md` in package root | MIT, © 2020 VRM Consortium | `1576d0834205af0f` |
| `com.vrmc.univrm` → MToon subpackage | `MToon/LICENSE` | MIT, © 2018 Masataka SUMI | (present; hash on request) |
| `com.vrmc.vrm@48d64123d085` (VRM10) | **none found at any depth** | — | — |

**Gap:** the VRM10 package cache contains no license file and its
`package.json` carries no `license` field. The upstream vrm-c/UniVRM
monorepo root license governs; a reviewer must confirm that the monorepo MIT
text applies to the VRM10 subpackage as shipped, and record it in the notice
template before distribution. Status: evidence gathered for two of three;
VRM10 confirmation pending.

### 4. MediaPipe Unity plugin + native/model package (pinned 0.16.3 tarball) — MIT + 30-component notices verified; payload coverage blocked on final archive

- Plugin license: `LICENSE.md` in the extracted package — MIT, © 2021 homuler
  (SHA-256 first 16 hex `60c7ddab66e94444`).
- The plugin ships `Third Party Notices.md` enumerating **30 components**
  including: Abseil (Apache-2.0), Ceres Solver (Custom), Emscripten (MIT),
  FlatBuffers (Apache-2.0), Font Awesome (SIL OFL 1.1), KleidiAI (Apache-2.0),
  libyuv (BSD-3-Clause), MediaPipe itself (Apache-2.0), Protocol Buffers
  (BSD-3-Clause), RE2 (BSD-3-Clause).
- Binaries inside the pinned tarball (source-level enumeration):
  `mediapipe_c.dll`, `libmediapipe_c.so`, `libmediapipe_c.dylib`,
  `Android/mediapipe_android.aar`, `Protobuf/Google.Protobuf.dll`,
  `Protobuf/System.Runtime.CompilerServices.Unsafe.dll`.
- Blocked: confirming every shipped native binary/model is covered by the
  notices file requires the final signed archive payload inventory
  (`tools/generate-m3-payload-inventory.py`), which needs the release ZIPs.

### 5. Ultraleap Unity adapter — Apache-2.0 verified; embedded LeapC binaries need vendor terms

- Adapter license: `unity/Packages/LocalPackages/com.ultraleap.tracking/LICENSE.md`
  — Apache License 2.0 (SHA-256 first 16 hex `2b27b1f1c16b3081`).
- Embedded native libraries found in the bootstrap package:
  `Android/Legacy XR/libs/libLeapCLegacy.so`, `Android/Other/arm64-v8a/libLeapC.so`,
  `MacOS/libLeapC.dylib`, `x86_64/LeapC.dll`, `x64/UltraleapOpenXRUnity.dll`.
- Pending: the Ultraleap SDK license terms for redistributing these LeapC
  binaries (and any user-permission/runtime requirements) must be confirmed
  against the vendor's current SDK EULA; the adapter's Apache-2.0 text does
  not by itself cover the bundled native libraries.

### 6. UniWinC / UniWindowController — MIT verified

`unity/Packages/LocalPackages/com.kirurobo.uniwinc/LICENSE.md` — MIT,
© 2020 Kirurobo (SHA-256 first 16 hex `043c3abaab614d36`). Status: evidence
gathered; approval pending in the restricted ledger.

### 7. Pretendard fonts — SIL OFL 1.1 verified; bundling requirement satisfied at source level

- `unity/Assets/VCR/ThirdParty/Pretendard/LICENSE.txt` — "licensed under the
  SIL Open Font License, Version 1.1" (SHA-256 first 16 hex
  `232a98f3892babd5`). The OFL notice ships inside Assets as required.
- Pending reviewer checks: Reserved Font Name handling for any modified font
  builds and embedding terms in the final archive (payload inventory).

### 8. Project-owned native code — first-party claim holds at source level

```bash
find unity/Assets \( -name "*.dll" -o -name "*.dylib" -o -name "*.so" \) \
  | grep -v Library   # -> zero results on the audited SHA
```

No third-party binary is bundled under `unity/Assets` itself; all native
binaries enter through the pinned bootstrap packages (rows 4–5). Notarization
entitlements and the absence of stray binaries in the *final* archive remain
blocked on the signed release.

### 9. User/third-party VRM models, textures, animations — out of source scope

Per-asset author licenses; no bundled sample models were found under
`unity/Assets` beyond fonts (row 7). The first-run manual must state that
user-supplied models carry their own license obligations.

### 10. OBS and optional external software — not bundled

No OBS binaries or installers exist in the repository; OBS remains a separate
user-provided application. Release notes must not imply a bundled OBS license.

### 11. Native plugins and transitive libraries (final archive) — BLOCKED on signed release

Source-level enumeration is complete for rows 4–5. The authoritative list is
the shipped-payload inventory over the two verified final ZIPs; regenerate
after signing/stapling per `docs/M3_LICENSE_SECURITY_REVIEW.md`.

## Summary of what remains blocked (hardware/artifact-gated)

1. Final signed archive payload inventory + `THIRD_PARTY_NOTICES.txt`
   generation (`build-m3-notices.py`) — needs release ZIPs (#28 signing).
2. Unity entitlement confirmation (row 1) and Companion License review
   (row 2) — owner action.
3. VRM10 monorepo license confirmation (row 3 gap) — reviewer action.
4. Ultraleap SDK EULA coverage for bundled LeapC binaries (row 5) — vendor
   terms check.

Everything above is source-provable and was re-verified on SHA `4802e623`;
re-run the listed commands after any dependency pin change.