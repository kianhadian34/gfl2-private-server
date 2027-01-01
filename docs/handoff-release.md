# Release handoff — ElmoSimulator 0.1.40 (2027-01-01)

Everything a fresh session needs to ship, rebuild, install or debug the packaged release. The reasoning behind each
decision is in the audit, **Phases 522–605** of [`audit/06-phases-241-332.md`](audit/06-phases-241-332.md).

## Release history

| Version | Phase | Change |
|---|---|---|
| 0.1.40 | P601–P605 | Eagletta/Agent/Colphne released in `PlanFunctionsData` and added as equal rate-ups on Cecilia's character banner 269001 and weapon banner 270001; installer patches only the selected folder; new `/giveall` chat command (all dolls + 180 Neural Archives + 6 signature-weapon copies) |
| 0.1.39 | P596–P600 | Doll accessories persist across a relaunch (P598, verified in game); the setup window no longer closes on a failed game launch — shell→direct `TryLaunch` fallback + error shown in the window (P600); the three unanswered `CS_*` answered (SupportChip, GuildApplyList, NrtPvpInfo), `SC_RedDotInfo` no longer empty, `SC_LobbyGetGunSetting` marks the 6 deployed dolls (P599); the wizard's resource pin comes from the client's GameConfig and is re-derived at every server start (P600); Crew Deck F3 still open |
| 0.1.38 | P581–P594 | Crew Deck avatar → Commander; weapon Calibrate; Expansion Key Tier 2; Steam pins from `GameConfig.cfg`; wizard Back/repair crash; Common Key Topologization (11130/11131, Topological Component); weapon banner Elite 25 %; banner windows re-extended on start/launch; Steam hand-off off (`SteamAPI_RestartAppIfNecessary` bypass) |
| 0.1.37 | P578 | Krolik poison: `CharolicSR` had no core match → `grassGroup.coreLevel` 0 → client ArgumentOutOfRange; aliases `charolic`→`krolik` (16), `biyoca`→`belka` (18) |
| 0.1.36 | P577 | the build names itself — version in the panel header/title, the wizard, and the server's `Starting host... version` line |
| 0.1.35 | P576 | 0.1.34's natural order re-locked the twice-drawn doll (Asteria 1080) — reverted; conversion stays ahead of the acquisition |
| 0.1.33 | P575 | same doll twice in a pull: the conversion insert shifts the weapon relate indices too |
| 0.1.32 | P574 | the P573 swap also remaps the weapon `relate` index (0.1.31 wrote the weapon's relate onto the conversion) |
| 0.1.31 | P573 | never end a draw's drop list on a duplicate conversion — swap the trailing conversion ahead of the last grant/weapon |
| 0.1.30 | P568 | `Guns.Exp` no longer defaults to 120 — granted dolls were written exp=120 at level 1 and the client treats them as Not Obtained; login resets level-1 dolls to exp 0 |
| 0.1.29 | P567 | revert P564 (`SC_AddIndex` pair) — did not restore new dolls |
| 0.1.28 | P566 | revert P565 (partial SC_Index broke new-doll display + 1 s stall); did NOT restore new dolls |
| 0.1.27 | P565 | probe: partial `SC_Index` for converted dolls — REGRESSION, reverted in 0.1.28 |
| 0.1.26 | P564 | `SC_AddIndex` type 10/13 for newly pulled dolls (from the 2.7 capture) — did not cure the Not-Obtained state |
| 0.1.25 | P563 | Neural Archives cap at V6 (180): copies past it pay Redundant Pieces (90 Elite / 18 Standard, `tran_items { 47: n }`) — cap verified working on 0.1.25; did not cure the Not-Obtained state (P564) |
| 0.1.24 | P561 | reply re-sends `SC_NewGun` for converted dolls (did not cure the refitting-room state — see P563) |
| 0.1.23 | P560 | panel re-reads `setup-state.json` while open; Start server shows "Server starting…" |
| 0.1.22 | P559 | panel layout rebuilt (fact card, inline Extend banners, equal buttons) |
| 0.1.21 | P556–P558 | region from `SelectedServerName`; StaticConfig defaults Global 3.0.5400; probes before the port guard |
| 0.1.20 | P555 | costume grant runs every login (Asteria/Vepley skins) |
| 0.1.19 | P553–P554 | clock pinned 2027-02-01; tables never replaced by a bare run; `-Tables` build guard |
| 0.1.18 | P552 | second rate-up appended when the banner pool lost her |
| 0.1.17 | P549–P551 | one panel state; Stop by port; no second server; banner windows extended at install |
| 0.1.14 | P548 | installer warns when the client table set lags the release |
| 0.1.13 | P547 | panel layout; Launch game waits for the server to listen |
| 0.1.12 | P546 | panel reports start time |
| 0.1.11 | P545 | version pins read from the client and its `config.ini` |
| 0.1.10 | P544 | installer/PG cleanup fixes; uninstaller deletes its folder |
| 0.1.9 | P543 | table set 1229935, banners, clock pin |
| 0.1.8 | P541 | deployment screen opens empty |
| 0.1.7 | P540 | `StageBattle.battle_level` from the stage row |
| 0.1.6 | P537–P539 | wizard polish; gacha path fixed; 228/228 rows parsed |

## 1. Where it stands

| | |
|---|---|
| install | **verified end to end at 0.1.5 from an empty machine** (Phase 536), **0.1.6 installed and played by the operator** (Phase 539); **0.1.21→0.1.24 clean-installed over the HaoPlay 3.0.5388 client after the Phase 557 cleanup**; 0.1.25 clean-installed and played (P563 cap fired); 0.1.26 installed and pulled (P564 did not cure it); 0.1.27 installed — regression (new dolls invisible, 1 s pull stall); 0.1.28 installed — new dolls still invisible; 0.1.29 installed — new dolls still Not Obtained (exp=120); 0.1.30 installed & played on a clean account: grants owned, dupes owned, V6 cap works (P569–P572); 0.1.31 installed: swap fired on 11:40:16 pull (1082 conversion moved ahead of 10331) but wrote the weapon relate onto the conversion; 0.1.32 installed; 255001 pull drew Asteria twice in one pull → conversion insert shifted relates (1080 acq carried relate 2261, a 10431 weapon had none) → client broke; 0.1.33 installed (same-doll-twice clean, Converted-first); 0.1.34 test with natural order re-locked 1080 → reverted; 0.1.35 published on GitHub (v0.1.35, patchnote with all gacha fixes since 0.1.24); 0.1.36 installed — panel/header/log show v0.1.36 — and published (v0.1.36); 0.1.37 installed by the operator and published (v0.1.37); Krolik pulled on 0.1.36 reproduced the poison (core 0 → room collapsed), patched to core 16 in the DB, then fixed for good by the 0.1.37 alias; 0.1.38 built (P581 Crew Deck avatar → Commander); installed by the operator as a Desktop copy (`Desktop\ElmoSimulator-0.1.38`) and developed in place: P581 verified in game (Commander default), P582 Calibrate verified 20:53:11, P583 Expansion Key Tier 2 verified 21:59:14; the Desktop `Server\` carries the three fixes as DLL swaps (`GameServer.dll 0030569c…` + `Database.dll 5e6ce496…` since P583) — **0.1.38 rebuilt at P594 and published 2026-12-30 as v0.1.38** (dist folder + zip); the Desktop install played P581–P594 end to end (Crew Deck, Calibrate, Tier 2, Topologize 3/3, Steam copy login with no hand-off); **0.1.39 built 2027-01-01 at P600 and published as v0.1.39** (dist folder + zip); the Desktop dev install plays the same P598–P600 build (three replies, RedDot, the 6 deployed-doll marks; the SchemeV2/PartyInfo/CharacterInfo probe payloads were reverted before the release build); **2027-01-01 18:22 the Desktop install was replaced by a fresh `ElmoSimulator-0.1.39` on the Darkwinter 3.0.5400 client** (`E:\Exilium Standalone Global\GF2Exilium\GF2 Game`, tables 1245937, res 3.0.5400.15998.31046, binary 3525) — its first `run-server.cmd` pinned the STALE `ELMO_RES_VERSION=3.0.5400.15383.29578` (launcher `config.ini f_ab_v` lags the update) and the client started a 2 GB CDN re-download; pin corrected by hand, zip rebuilt twice the same evening (final 383,178,855 B, sha256 2fb46272…; P600 pin fix in `ReadClientFacts` + per-start re-derive; **0.1.40 built 2027-01-01 at P601–P605 and installed on the `F:\haoplay\GF2Exilium\GF2 Game` copy**: installer patched `intl/PlanFunctionsData.bytes` (76 rows to 1800000000) and `intl/GachaData.bytes` (banner 269001 f22/f27 + 270001 f23/f29, backups beside them); Desktop `ElmoSimulator-0.1.40` server has `GameServer.dll 131805fe…`; `GachaBannerTable` parses 269001 rate-up dolls `[1082,1081,1083,1084]` and 270001 rate-up weapons `[10823,10813,10833,10843]`; server-side `PickElite` 200k simulation gives 12.5 % per doll / 6.25 % standards and 18.75 % per weapon / 3.125 % standards; operator confirmed in game that all characters and all weapons are on their specified banners (2027-01-01); **0.1.40 published as v0.1.40 (2027-01-01)** |
| artifact | `dist\ElmoSimulator-0.1.40\` (540 MB) and `dist\ElmoSimulator-0.1.40.zip` (**387,126,822 B**, 382 entries, `testzip` clean, `ElmoSimulator-0.1.40/` prefix, `sha256 237d2a01fddaccd6…`) — rebuilt 2027-01-01 at P605 (`/giveall`, installer patchers, multi-rate-up gacha) |
| exe | `ElmoSimulator.exe`, 162,519,671 B single self-contained WPF file, `sha256 c2ddd0d4c467f3d8…`; `Server\ElmoSimulator.GameServer.dll` carries P563 (archives capped at V6, 180), P568 (`Guns.Exp` default 120 removed), P573–P575 (drop-list swap, relate remap, same-doll-twice insert), P577 (`Starting host... version` line), P578 (core aliases `charolic`→`krolik`, `biyoca`→`belka`), P581 (`SC_LobbyAvatarInfo` → Commander `MPFFENCOPFP` 0), P582–P583 (weapon Calibrate, Expansion Key Tier 2), P585–P586 (Steam pins from `GameConfig.cfg`; wizard `Release()` crash), P587–P591 (Common Key Topologization, `TopologizeCount`), P592 (weapon banner Elite 25 %), P593 (banner windows re-extended on start/launch), P594 (Steam restart bypass in install and launch) — P596–P599 (the three replies + `SC_RedDotInfo` + the 6 deployed-doll marks), P600 (launch guard + `TryLaunch`), P601–P605 (future-doll `PlanFunctionsData` release + installer patches; Cecilia banner 269001/270001 multi-rate-up; `/giveall`); this build: `ElmoSimulator.GameServer.dll 131805fe…`, `ElmoSimulator.Database.dll 3a2acc1c…`; the self-signed certificate prompt + Defender exclusion are the only user prompts |
| patcher payload | `goon.dll` (`sha256 8f6825f8…`) + `launcher.exe` (`sha256 6feba0b0…`, rebuilt P594 — same injector, watch now logs to `%LOCALAPPDATA%\ElmoSimulator\launcher.log`) |
| dependency payload | `payload\PostgreSQL\postgresql-16.15-server-only.zip` (42 MB, pruned), `payload\Tables\tables-1229935.zip` (218 MB), `payload\sql\starter-account.sql` (+ `seed-stage-records.sql`) |
| shipped config | `Server\appsettings.json` connection string and both thumbprints **blank** — that blank *is* the "not installed" signal. Verified by reading it back **from inside the zip** |
| not shipped | `run-server.cmd` and `Data\mod-lock-plans.json` are install-owned; 0.1.4's zip carried a `run-server.cmd` because it captured an installed tree |
| shipped server table | `Server\Resources\Tables\us\GachaData.bytes` is the fallback; `run-server.cmd` sets `ELMO_GACHA_TABLE` to the client's own region table (`SelectedServerName`, e.g. `intl\GachaData.bytes` — P551/P556) so both sides read the same windows |

## 2. Build and run

```
scripts\build-release.ps1 -Version 0.1.40 -Tables 1229935   # or a new version; never build over a running install
dist\ElmoSimulator-0.1.40\ElmoSimulator.exe   # wizard when not installed, panel afterwards, --setup forces the wizard
Server\run-server.cmd                          # from the panel's Start server; log at Server\logs\server.log
```

The script builds the folder, not the archive. Zip it **after** the build and before anyone installs from it, with the
base directory included so the layout matches 0.1.4:

```powershell
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory("dist\ElmoSimulator-0.1.40",
    "dist\ElmoSimulator-0.1.40.zip", [System.IO.Compression.CompressionLevel]::Optimal, $true)
```

The build script publishes the server and the app, prunes the PostgreSQL archive, zips the tables, overlays the gacha
rows from `artifacts\GachaData.1229935-cecilia.bytes`, blanks install-owned config, copies
`payload\sql`, and writes the README. Headless switches: `--check`, `--resolve`, `--prereq`, `--install-postgres`,
`--prune-postgres`, `--register-uninstall`, `--uninstall`, `--uninstall-postgres`, `--reset-starter`, `--page`,
`--patch-gacha`, `--banners`, `--write-script`, `--dump-costumes`, `--grant-costumes`.

**Patch notes.** The release body is the version's section of [`patch-notes.md`](patch-notes.md) — the ledger that is
added to as each change is verified (Fixed / Internal / Known not-changed). At publish time: rebuild + zip, refresh
the hashes above, mark the section published there, then `gh release create v<ver> … --notes-file` with that section.

## 3. Architecture in one screen

| piece | what it is |
|---|---|
| `ElmoSimulator.exe` | WPF app: `MainWindow` (wizard) and `PanelWindow` (panel) over `ElmoSimulator.Shared` (`InstallerService`, `PostgresPortable`, `Theme`, `Headless`) |
| `Server\` | self-contained ASP.NET server; tables come from `Resources\Tables`, unpacked by `EnsureTables` at install and before every start |
| `payload\` | patcher pair, pruned PostgreSQL, table archive, starter SQL |
| database | private PostgreSQL 16.15 under `%LOCALAPPDATA%\ElmoSimulator\postgres`, trust auth on 127.0.0.1, port = first free of 5432–5435, remembered in `setup-state.json` |
| account | created by the SDK server on first sign-in; `AccountService.CreateAccount` applies the starter snapshot for uid 1 (campaign progress, 25 items, 698 stage records) so the tutorial does not replay |
| clock | `ELMO_SERVER_TIME=1801483200` (2027-02-01 12:00 UTC) written into the generated `run-server.cmd` — the banner calendar and doll release gates are pinned, not the host clock; the server logs it at boot |

## 4. Open items

| item | state |
|---|---|
| `DisplayVersion` was hardcoded `0.1.0` | **fixed (P537, shipped in 0.1.6)** — `InstallerService.ReleaseVersion` reads the assembly's informational version and `build-release.ps1` passes `-p:Version=$Version`; Apps & Features shows `0.1.6` |
| **the wizard demanded .NET on a machine that needs none** | **fixed (P537)** — the Prerequisites page no longer checks for a machine-wide .NET (server and setup are self-contained) and the generated README says "nothing to install". Cosmetic in 0.1.5: it never gated **Next** |
| Microsoft false-positive submission | pending; submit `82b307e0…` (launcher) as incorrectly detected |
| code signing | **declined** (Phase 529); the installer's Defender exclusion is the supported path |
| 50/50 guarantee (`GachaProgress.SsrUp`) | instrumented in Phase 522 §4; the `Gacha pick:` lines stay in the log until a second occurrence is captured |
| HaoPlay 3.0.5388 (launcher) | recognised (`0x05525000` → `haoplay-3.0.5388`), pins from `config.ini` (bucket `30356`, region `intl` from `SelectedServerName`), installed and played by the operator (0.1.21–0.1.24) |
| **Steam installs** | **fixed (P585/P586), verified in game 2026-12-30 08:32** — a Steam client has no launcher `config.ini`, so the pins used to fall back to `ELMO_RES_VERSION=3.0.5388.15383.29764` / `ELMO_BINARY_VERSION=3.0.5388.3378`, older than the Steam client (`GameConfig.cfg`: CodeRes `3.0.5388.0.15706`, CacheRes `3.0.5388.0.30356`, DownlodBinaryData `3.0.5388.3440`), and the client downloaded the 15383/29764 pack (2.78 GB) before handing to Steam. `ReadClientFacts` now reads `GameConfig.cfg` → `3.0.5388.15706.30356` / `3.0.5388.3440`. Flow on a Steam client: the copy's Start hands off (`steam://run/3308670`) to the registered `C:\…\Steam\…\EXILIUM` (left unmodified on disk — the launcher's watch injects `goon.dll`), and Start pressed in that Steam window signs in (`CS_Login`). The wizard also no longer crashes going Back / re-running (P586). Shipped in 0.1.38. |
| Steam 3.0.5388 login | played end to end 08:32 (copy → SDK Steam hand-off → Steam window → Start → `CS_Login`). The first (copy) window always exits at Start; the Steam window is the one to play in |
| `NEP2.dll` (NetEase Protect) | present in the HaoPlay client (`GF2_Exilium.exe` references it) — injection past it worked in the operator's session; untested on a cold NEP2 state |
| client exceptions on repeated map pushes | our pull reply re-sends `SC_Items` / `SC_CountSection` / `SC_GunWeapons` / `SC_GetGachaCumulativeInfo`; the client's log shows `Key already exists in map` ×136 and duplicate weapon-id adds (2069, 2138) — the push batch is not retail's shape; uninvestigated |
| duplicate copy past the archive cap | P563 pays 90/18 Redundant Pieces once `grade*30 + held >= 180`; whether retail also follows the 8th-copy rule separately is not pinned |
| uninstaller can hang | seen once (first `--uninstall --yes` blocked >300 s after removing PostgreSQL and the My-store cert; a second run completed in 5 s) — cause not pinned |
| **Unlock on a not-obtained doll** | **open (P578)** — `Unlock` sends `CS_GunUpgrade {gunId}`, the Fortify message; `GunHandler.HandleGunUpgrade` has no ownership check, so it spent 30 archives and set grade 1 on locked Colphne (`GunUpgrade: doll 1009 -> grade 1 (spent 30 archives 4009)`). Retail's request unlocks the doll; needs the `!owned` branch |
| **unresolved Imagoform core poisons the roster** | **fixed class (P578)** — a doll whose `CoreForDoll` is 0 goes out with `grassGroup.coreLevel` 0 (protobuf omits it), and the client throws `ArgumentOutOfRangeException` / `NullReferenceException` in packet dispatch, collapsing the Refitting Room to the archive holders. All 67 now resolve (67/67, no duplicates) |
| Lotta `1041` is in no gacha pool | table fact (P579): no `f22/f23/f27/f29/f30` of the 234 GachaData rows names her; the 4★ disclosure is always the same nine SR dolls. No change made |
| **Crew Deck buttons (Report 2)** | **ON HOLD — investigated in P596, not a 0.1.38 regression** — user ZHIEND, Discord 2026-12-30 20:17: all deck buttons dead, cannot exit to the main menu. Reproduced in game: F1 (Crew Deck builder) opens fine, F2 does nothing, **F3** (a doll-list panel) throws `NullReferenceException at OPONGKPNAGB.FOEFOENFEIL()` in a UI update chain and the deck is then dead. **No button sends the server anything.** P581 exonerated (1071 and 0 give the same NRE), P594 cannot be in play (no `steam_api64.dll` in `F:\EXILIUM`), the lobby family is upstream code never touched here. Suspects: 29116 `SC_LobbyCharacterInfo` (62-entry canned map vs 268 `LobbyGunStoryData` ids), 29163 `SC_LobbyGetGunSetting`, 29519; cafe pair for F2. Details + resume steps: `docs/crew-deck.md` §Report 2 (Phase 596), `audit/06-phases-241-332.md` Phase 596. `CS_LobbyAvatarSwitch` / `ClotheChange` remain echoes; 10002 unresolved |
| **Story cinematic loop (uid 2)** | **OPEN (P597)** — Darkwinter 3.0.5400 player stuck in a cinematic that replays on every skip: their log shows `CS_StageStart { 10183 }` three times 5–6 s apart (`SC_StageStart` answered each time) with **no `CS_StageInto`** ever sent, and only a repeated 842-B `CS_ClientDataUpload` between attempts. 10183 = `SL-1-1`, chapter 1's story-line stage carrying `CutScene_Airship`. What must be found: why the client restarts the stage instead of entering the battle (candidates: the account has no starter snapshot; the story-stage flow needs the 10300 picker step / our `formationId`+`needSyncFormation` are extra vs retail's captured `SC_StageStart`; a client-side failure after the cutscene — needs the player's `Player.log`). Details and the reproduce plan: `audit/06-phases-241-332.md` Phase 597 |
| **`Reset starter account` on a fresh DB steals uid 1** | **OPEN (P597)** — the button inserts `(1,'starter@localhost',…)` so the snapshot has a uid 1; the identity sequence is not advanced, so the player's next login fails on `duplicate key (id)=(1)` and the retry becomes **uid 2**, which never gets `ApplyStarterSnapshot()` (gated on `account.Uid == 1u`) — 14 dolls and 8 stage records instead of the 698-stage baseline. Until fixed: never press Reset starter account before the first login; a full reset is Remove PostgreSQL → Setup / repair. Code: `InstallerService.cs:957–960`, `AccountService.cs:48` |
| **Accessory persistence** | **fixed (P598), verified in game 2026-12-31** — the lobby's `CS_LobbyGunCostumeParts` (29138) was acked and dropped and `CS_LobbySetGun` (29164) had no handler, so a change made there never reached `Guns.CostumeId/CostumeParts`; both now save through `GunHandler.SaveGunCostume`. The client also reads the per-costume accessory map **`SC_Guns.GDJOKNOBNBM`** (`map<costumeId, costumeParts>`, as in retail's steam6 capture), which we sent empty — `BuildRoster` now fills it for dolls with non-zero parts. A relog brings the accessories back (operator check: Koleda 1079, parts 8755). Desktop install carries `GameServer.dll 7b8350e5…`; shipped in 0.1.39+. Audit P598 |
| **Weapon panel Calibrate** | **fixed (P582), verified in game** — `CS_GunWeaponBreak` (11033) had no handler; `GunWeaponHandler.HandleGunWeaponBreak` now consumes an unequipped duplicate of the same weapon definition (`material_uid`), raises `Weapons.BreakTimes` (Calibration Rank, 1..6) and replies `SC_RemoveGunWeapon` + `SC_GunWeaponBreak` (11028) in one message (click 20:53:11: 2121 rank 1→2, dupe 2582 consumed). Carried by the Desktop 0.1.38 `Server\ElmoSimulator.GameServer.dll` (`348df6d7…`); shipped in 0.1.38. `MNIPNBBJPJL` (3) and the items fallback unknown — `docs/refitting-room.md` §1.4 |
| **Expansion Key Tier 2** | **fixed (P583), verified in game** — `CS_GunSpTalentLvUp` (11187) had no handler; `SpTalentKeyData` gives the seven dolls a second tier (Ullrid 921037: `9012:1,2:10000`, battle skill 10370909). Handler spends the cost, stores `Guns.SpTalentLevel` (migration `AddGunSpTalentLevel`) sent as `Gun.NGJCBNLMPHP` (f58), replies `SC_GunSpTalentLvUp`, and the `f12` expansion entry switches to the `…909` skill (`TalentKeyClaims.SpTalentBattleSkill`). Click 21:59:14: tier → 1, 9012 −1, gold −10000. **Battle side unmeasured** (no `StageInto` with the key installed yet). Desktop 0.1.38 `Server\` carries `ElmoSimulator.GameServer.dll 0030569c…` + `ElmoSimulator.Database.dll 5e6ce496…`; **dist not rebuilt** — `docs/neural-helix.md` §14 |
| **Common Key Topologization (Topologize)** | **fixed (P589–P591), verified in game 10:05** — Iliad 2026-11-18 feature: duplicate a gold Common Key with **Topological Components** (item **91075**), up to 3 times (`TalentKeyCopyableCostCsData`: 55 key ids, `max_count = 3`, `item_id = 91075`, `cost = [18, 27, 36]`). Currency granted to every account at login (`LoginHandler.StarterItems`, 9 999; snapshot row 286). **Request `CS_PublicTalentItemTopologize` 11130 { id } → 11131 `{ id = request.Id, new_id = duplicate uid }`** (the pair came from a gap the pre-Iliad proto left, 11129→11135; field 1 must be a key the client already holds — a new uid there threw its `NullReferenceException`). Handler charges `cost[done]` of 91075, stores `PublicTalentKeys.TopologizeCount` (migration `20261230055148`), replies 11131 + `SC_UpdateItem`; `Build` lists one duplicate per step (`TalentKeyClaims.DuplicateId` = `0xB1…`/`0xB2…`/`0xB3…`, `locked = 0`, bypassing the per-stc dedupe). Verified: Own 4, Duplicate badge, full data, `TopologizeCount 3`, 91075 9999→9918. Open: per-duplicate evolution words (state still keyed by key id), same-doll base+duplicate rule. `docs/common-key-topologization.md` |

## 5. Traps that already cost time — do not re-learn them

- **Defender flags `launcher.exe`** as `Trojan:Win32/Bearfoos.A!ml` (unsigned injector). It quarantines the file from the
  game folder, the payload *and* the build's `target\release`. Exclusions needed for all three; the installer offers the
  first two, the build machine needs its own. `Get-MpThreatDetection` before blaming a missing binary.
- **WPF cannot decode the multi-size `.ico`** Pillow writes — `FileFormatException` in the window constructor kills the
  app before any UI exists. The window uses `Assets/app-256.png`; the `.ico` is only the exe's shell resource.
- **`std::fs::canonicalize` returns `\\?\F:\…`.** Passing that to `CreateProcessA` makes the client fail with
  `IOException: Error 123`. Validate canonical, hand the child the plain path.
- **EF's `ExecuteSqlRaw` is a format string.** Seed SQL containing `{` throws `FormatException`; run scripts through a
  `DbCommand`.
- **The client's table copy is length-sensitive; the server's is not.** Patch client tables in place, same byte count.
- **Never zip a release folder a running install is writing to** — the zip captures installed state (and fails on a
  locked `server.log`). Reset the tree, zip, then read the config back **from inside the zip**.
- **PowerShell quirks:** it does not wait for GUI-subsystem exes (`Start-Process -Wait` with one pre-quoted argument
  string), a BOM-less `.ps1` is read as ANSI (an em dash becomes a string delimiter), `-NoExit` keeps an elevated window
  open, and `X509Store.Remove` on `Root` can block — use `certutil -user -delstore`.
- **A dev watchdog or a second launcher defeats any single-instance guard.** Account for every process that can start the
  client, not just the product's own.
- **Resource pins come from the client's `GameConfig.cfg`, never from the launcher's `config.ini` alone — a stale pin
  makes the client re-download 2 GB from the CDN.** Twice: 0.1.38 on Steam (no `config.ini` → build-profile constants older
  than the client) and 0.1.39 on Darkwinter 3.0.5400 (the launcher writes `f_ab_v` only at exit — after the
  3.0.5400.15998.31046 update it still read `3.0.5400.15383.29578` — so the pin told the fresh client its resources were
  wrong). `ReadClientFacts` now builds `ELMO_RES_VERSION` from `GameConfig.cfg` `CodeResVersion` + `CacheResVersion` — the
  fields behind the title-bar `Ver:3.0.5400.15998.31046.3525` — `config.ini` only when GameConfig lacks them; `StartServer`
  re-derives the pins and rewrites `run-server.cmd` at every start so a stale pin cannot survive a restart. Proven with the
  installer's `--write-script` on all three installed clients (Darkwinter, HaoPlay, Steam → expected pins).

## 6. Cleaning up for another install pass

`%LOCALAPPDATA%\ElmoSimulator` (private cluster + state), both `CurrentUser` certificate stores, the desktop shortcut,
the `HKCU\…\Uninstall\ElmoSimulator` key, and `goon.dll`/`launcher.exe`/`.bak-*` in the game folder. Kill the PostgreSQL
cluster **before** deleting its directory, filter processes by path (Steam's client is also `GF2_Exilium.exe`), and
remember that the game's own `LocalCache\Data\Table\us\GachaData.bytes` carries a same-length patch that must survive.

**Last exercised 2026-12-25 for the 0.1.21/0.1.23/0.1.24 clean passes** — it produced a machine the wizard could not distinguish
from a fresh one, and the pass succeeded. Two refinements from doing it:

- **Dump the database first.** `pg_dump -Fc` while the cluster still runs; the account survives the wipe as
  `artifacts/backups/elmosimulator-pre-cleanup-<date>.dump` and can be restored into the new install if wanted.
- **Do not delete the dev certificate.** `2AA9B1C6…` (`CN=127.0.0.1`) is what `ElmoSimulator/appsettings.json` names for
  `scripts\run-server-global-3.0.cmd`; it is not install state and the installer creates its own
  (`CN=ElmoSimulator Localhost`). Removing it breaks the dev server, not the install.
