# sub-terra MVP2 Windows x64 QA

## Build profiles

| Profile | Define | Development Build | Debugger | Profiler |
| --- | --- | --- | --- | --- |
| Development | `SUBTERRA_BUILD_DEVELOPMENT` | Yes | Yes | Yes |
| QA | `SUBTERRA_BUILD_QA` | Yes | No | Yes |
| Release | `SUBTERRA_BUILD_RELEASE` | No | No | No |

Create each package in Unity with `SubTerra > Phase P > Build Windows`.
The build command uses Windows x64 and includes only Bootstrap, MainMenu, SurfaceBase, and Mine_Demo_Integration. It writes a ZIP, SHA-256 file, `README.txt`, `CHANGELOG.txt`, and `BUILD_MANIFEST.json` below `Builds/Windows-x64`.

## Package provenance

Development, QA and Release keep the original manifest fields and add these strings.

| Field | Evidence |
|---|---|
| `unityVersion`, `unityRevision` | Running editor version and matching changeset from its full version string. |
| `scriptingBackend` | Standalone setting just before the build, checked against the packaged Mono runtime or IL2CPP GameAssembly DLL. Missing, conflicting or mismatched markers yield `unknown`. |
| `gitCommit` | Full repository HEAD at build start, including for a dirty tree. |
| `gitWorktreeState` | `clean`, `dirty` (including untracked, non-ignored files), or `unknown`. |

Missing Git metadata, a failed or timed-out command or invalid HEAD yields `unknown` for both Git fields. An unrecognized editor revision also yields `unknown`. These conditions and dirty trees warn during manifest creation and fail the subsequent package check. A dirty HEAD identifies only a base commit. Review unknown or dirty evidence before distribution. Older manifests may omit all five fields.

## Automatic package check

The Windows build menu requires PowerShell 7.4+ (`pwsh` on the editor's PATH) and `tools/check-windows-package.ps1`. After writing the ZIP and its SHA-256 file, the gate runs the checker with `-BuildReceipt` and the absolute ZIP path. Only exit 0, empty error output and a single `PASS <channel> <buildId> <sha256>` line matching the newly computed digest pass. The gate never permits a missing checksum.

Keep `<archive>.zip.check.json` alongside the ZIP and checksum. It records the channel, build ID, filename, SHA-256, UTC start and finish times, status, exit code (-1 if unavailable), captured output and diagnostics. It stays outside the ZIP. Treat diagnostics as internal because errors can contain local paths.

- QA and Release throw a build failure on any non-pass, including partial checks, invalid receipts, tool errors and timeouts (120 seconds for the process and 5 seconds for output). Development logs a warning and leaves the package unverified.
- A reused build directory or failure to save evidence stops all profiles. Existing files are retained. Do not distribute an archive without a passing record. Resolve the cause and use a fresh build ID.
- To investigate, run the read-only check below on that ZIP. For the next authorized Windows build, compare the record with the ZIP name, manifest, checker output and independently computed SHA-256. A manual recheck does not replace the original record.

## Read-only Windows package check

Run from the repository root with PowerShell 7.4 or later. No Unity installation or modules are required. Replace the example path with the original package filename.

```powershell
pwsh -NoProfile -File tools/check-windows-package.ps1 -Zip ./sub-terra-windows-x64-Qa-20260922-070019.zip
pwsh -NoProfile -File tools/check-windows-package.test.ps1
```

Keep the gate's `.zip.sha256` (one hexadecimal SHA-256 digest) next to the ZIP. The checker reads the archive directory and root `BUILD_MANIFEST.json` (UTF-8, up to 64 KiB) without extracting files. It hashes the ZIP when the sidecar is present. When the original `Windows-x64/<channel>/<buildId>/` layout is present, both directory names must also agree. A loose manifest cannot substitute for the embedded one.

- **0 PASS** — the filename `sub-terra-windows-x64-<Development|Qa|Release>-<yyyyMMdd-HHmmss>.zip` matches the channel and UTC build ID. All seven original fields and five provenance fields pass format checks, the tree is clean, the checksum matches, and exactly one nonempty runtime marker agrees with the declared backend. The root must contain nonempty `sub-terra.exe`, `UnityPlayer.dll`, `README.txt` and `CHANGELOG.txt`.
- **1 FAIL** — resolve the reported issue before distribution. This includes missing legacy evidence, `unknown`, `dirty`, malformed or duplicate manifest fields, unsafe or duplicate ZIP paths, checksum problems and missing or conflicting runtime markers. Mono uses `MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll`. IL2CPP uses root `GameAssembly.dll`.
- **2 PARTIAL** — with `-AllowMissingChecksum`, an otherwise valid archive lacking its sidecar can be inspected. A present but invalid digest still fails.

Keep the result with the channel, build ID and an independently recorded checksum. Compare the reported HEAD and editor version/revision with the build log and review the matching [Player notices](WINDOWS_PLAYER_NOTICES.md). The check does not authenticate the sidecar, decompress every entry, inspect DLL contents, verify Git history, prove a successful Unity build or establish legal compliance. Old packages without provenance still need matching logs.

### Required evidence before distribution

Keep the original ZIP, `.zip.sha256` and `.zip.check.json` together. Use the original filename in place of this example.

```powershell
pwsh -NoProfile -File tools/check-windows-package.ps1 -Zip ./sub-terra-windows-x64-Qa-20260922-070019.zip -RequireEvidence
```

Only exit **0** with `PASS (evidence verified)` passes this step. Exit **1** blocks distribution. There is no partial result. The normal ZIP check above does not read the record. The gate uses `-BuildReceipt` before writing the record. Neither that switch nor `-AllowMissingChecksum` can be combined with `-RequireEvidence`.

The checker reads the adjacent UTF-8 record (up to 64 KiB) without rewriting any files. It accepts the current unversioned 11-field `PackageCheck` schema only. Missing, extra or duplicate fields fail. It compares the archive name, manifest channel and ID, checksum and freshly computed ZIP SHA-256 with the record and its captured PASS line. Status must be `passed`, exit code numeric zero, and error and diagnostic output blank. UTC timestamps must use the gate's round-trip format and satisfy build ID time ≤ start ≤ finish ≤ current UTC. Check the machine clock before investigating a timestamp failure.

The record has no separate Unity or schema version. Unity version, revision, backend and Git evidence are checked inside the hashed ZIP. Compare them with independent build records. A matching set is unsigned and cannot establish authenticity if all files were replaced together. Keep failed evidence and obtain the original matching files for investigation.

### Automated regression checks

[Windows package checks](../.github/workflows/windows-package.yml) runs on relevant pull requests, pushes to `main` or `develop`, and manual dispatch. Run the same command from the repository root with the build gate source available.

```powershell
pwsh -NoProfile -File tools/check-windows-package.test.ps1 -CheckBuildGate
```

The extra switch compares the flat C# `BuildManifest` field names and types with the fixture before running the CLI cases. Update the fixture and checker together when that contract changes. The suite checks expected exit codes (including deliberate failures) and diagnostics. An unexpected result fails the job.

CI uses small temporary ZIPs. No archived QA or Release ZIP was available for this check. Passing does not verify Unity serialization, a real package, distribution contents or legal compliance. Run the required evidence check on each actual candidate.

## Required Windows QA

Record the package SHA-256 and `BUILD_MANIFEST.json` before testing. Run the same steps on the development PC and on a separate Windows x64 PC without Unity installed.

1. Start a new game from Bootstrap/MainMenu.
2. Complete the documented 40m demo route using normal input only.
3. Return normally, sell/upgrade at Surface Base, then exit the process fully.
   - **Surface sell (prompt-B 39 / 102)**: Economy panel lists owned items only; select row → qty default 1 → preview credits = unit price × qty; Sell Selected reduces stack and increases gold; Sell All sells positive **non-rare mineral stacks only** under one busy span. Rare items, including engine fuel, remain in cargo. With rare items only, Sell All is disabled while selected sale remains available. Mine inventory must **not** expose sell buttons.
   - After layout refresh: menu `SubTerra/UI/Build Prompt-B Sell Panel Layout (SurfaceBase only)` if sell list/qty/action controls are missing under EconomyPanel.
4. Relaunch the same package and use Continue; verify world changes, facilities, progress, cargo settlement, and checkpoint state restore.
5. Check `%USERPROFILE%/AppData/LocalLow/DefaultCompany/sub-terra/Player.log` for new fatal errors.
6. Start with a temporary save directory fixture and verify migration/corrupt-save recovery before using a real player save.

## Prompt-B 102 engine fuel acceptance route

Use a backed-up disposable QA save slot and normal input from Bootstrap. Record the tested build hash, resolution, result, and any failure for every row. These are acceptance checks, not a record of tests already passed.

| Step | Action | Expected result |
| --- | --- | --- |
| 1 | Start a new game, mine common minerals, return and sell/upgrade | Core route works without debug tools; sell actions are available at Surface Base only |
| 2 | Approach the 36m seal before deep-zone unlock | The seal blocks progress; a locked resource cannot be mined and the HUD explains the deep-zone lock |
| 3 | Unlock the deep zone and approach the 38m sealed glyph | Gray stone replaces the purple X marker |
| 4 | Let Digger-Bot scan the glyph | Cyan point light and awakened glyph appear during the active scan pulse; the gray stone returns when the pulse expires. This is a pulse effect, not a permanent radius highlight |
| 5 | Attempt mining with drill level below 2 | Drill-level failure appears; the block and cargo remain unchanged. If normal progression already grants level 2, use the automated mining test for this independent guard |
| 6 | Attempt mining with drill level 2 and no room for 1 fuel unit | Cargo-full failure appears; the block remains and fuel is not granted |
| 7 | Free cargo space and finish mining | The block disappears, engine fuel quantity increases by exactly 1, and inventory shows a rare item with its own icon |
| 8 | Save while carrying the fuel; fully exit and Continue | Fuel quantity, deep unlock, and cargo weight restore. The mined glyph block does not regenerate |
| 9 | Return with both common minerals and fuel; use Sell All | Common minerals sell; fuel quantity stays unchanged. The rare-exclusion notice remains visible after the result |
| 10 | Save at Surface Base before selling fuel; exit and Continue, then re-enter the mine | Fuel survives the surface save and the previously mined glyph block remains absent |
| 11 | Select 1 engine fuel and sell | Fuel decreases by 1; base unit price is 100G and gold increases by the displayed preview. For the exact +100G check use a run without a gold-gain bonus; verify upgraded runs against their preview |
| 12 | Exit and Continue after sale | Sold fuel remains absent, gold persists, and the mined block does not return |
| 13 | Carry or store fuel at an outpost settlement console; try bulk and selected settlement | Bulk settlement preserves rare cargo/storage while selling common minerals; selected fuel settlement fails with a Surface Base instruction and no state change |

Automation covers selected sale, rare exclusion, drill/deep/capacity guards, and file save/load plus destroyed-tile restoration. The full normal-input route, pulse layering, HUD readability, and a separate PC without Unity still require runtime acceptance.

## Performance capture record

Target: Windows x64 QA build, 1920x1080, 60 FPS target. Capture at least 10 seconds of steady state and note the largest spike for each scenario.

| Scenario | CPU frame ms | GC alloc/frame | Peak spike ms | Result/notes |
| --- | ---: | ---: | ---: | --- |
| 40m world generation |  |  |  |  |
| Tilemap collider update |  |  |  |  |
| Structural recalculation/collapse |  |  |  |  |
| Facility power update |  |  |  |  |
| Hazard + HUD overlap |  |  |  |  |
| Save and reload |  |  |  |  |

The MVP target is no sustained frame above 16.7 ms at 60 FPS. Any measured spike, memory growth, or known limitation must be recorded rather than hidden.
