# Patch notes — the change ledger

The source for the GitHub release body and the "what changed" post. **Newest version first**, one section per
version:

- a **Fixed** list for the player (what they will notice, in the game's own words), with the phase and commit
  that shipped it and the in-game verification time;
- an **Internal** block for what nobody sees (migrations, DLL swaps, release mechanics);
- a **Known not-changed** block so the same question is not answered twice.

Add a line here as every change is verified — do not reconstruct the list at publish time. When the release is
published, mark the section published (date, tag, zip) and leave it in place; the next version starts a new
section above it.

Publishing: rebuild `dist\ElmoSimulator-<ver>` (`scripts/build-release.ps1`, then the zip — see
`handoff-release.md` §2), update the hashes in that document, then `gh release create v<ver> … --notes-file`
with this section's body.

The published GitHub body carries the **Fixed** items only. `Internal` and `Known not-changed` stay in this
ledger; they are never copied into the release notes unless the operator asks for them (operator rule, 0.1.39).

## Discord announcement template (operator, since 0.1.39)

```
@everyone 
**ElmoSimulator <version> is out** — everything since <previous>

**Fixed**
- **<Area>** — <what changed and what the player notices>.
- ...

**Download:** https://github.com/kianhadian34/gfl2-private-server/releases/download/v<version>/ElmoSimulator-<version>.zip

**How to update (as before)**
1. Delete the old ElmoSimulator folder and old ElmoSimulator.exe
2. Extract the <version> zip
3. Install the private server
4. Start the server
5. Launch the game

**Don't touch the GFL2 folder at all.**
```

`**Fixed**` header, then one `- **Area** — sentence.` bullet per change, written the way the player reads it;
player-facing only (no `Internal`, no `Known not-changed`); the download line is the direct release-asset URL
(`/releases/download/v<ver>/ElmoSimulator-<ver>.zip`); the five-step update list and the GFL2-folder warning close
the post. Worked example: the 0.1.38 post.

## 0.1.40 — published 2027-01-01 (tag `v0.1.40` · `dist\ElmoSimulator-0.1.40.zip`, 387,126,822 B)

Covers changes since 0.1.39.

### Fixed

- **Eagletta, Agent and Colphne Doppelgaenger are now available.** The three post-Cecilia dolls were already
  in the client tables, but the client's release timestamps placed them in 2050, so they never rendered.
  The installer and server now move those 76 `PlanFunctionsData` rows to 2027-01-15, making all three
  appear in the Refitting Room, grantable and pullable. (P601; verified in game — operator confirmed all
  three appeared.)
- **Cecilia's Character and Weapon banners now carry four rate-ups each.** Eagletta `1081`, Agent `1083`
  and Colphne Doppelgaenger `1084` join Cecilia `1082` on character banner `269001` (each gets 12.5 % of
  Elite hits; the eight standard elites 6.25 % each), and their signature weapons `10813`, `10833` and
  `10843` join Cecilia's `10823` on weapon banner `270001` (each gets 18.75 % of Elite-weapon hits; the
  other eight 5★ weapons 3.125 % each). (P602/P604; verified in game — operator confirmed all characters and
  all weapons appear on their specified banners; 200k `PickElite` simulation gives 12.5 % / 6.25 % and
  18.75 % / 3.125 %.)
- **New `/giveall` chat command.** Typing `/giveall` in game chat grants every doll (all 67, level 60),
  **180 Neural Archives** for each doll, and **6 total copies of each doll's signature weapon** — one
  equipped/linked copy plus five unlinked spares for Calibration Rank 6. No other items, non-signature
  weapons, mods, skins or costumes are added; rerunning it tops up only what is missing. (P605; verified
  in game 2027-01-01 21:20 — `giveall: 67 dolls, 60 archive(s) set to 180, 43 signature weapon(s) linked,
  287 spare(s) added`; DB confirms 67 dolls, 67 archives at 180, 67 linked signature weapons each with
  5 spares.)
- **Setup patches only the game folder you select.** On install, Start server, Launch game and the panel's
  **Refresh tables** button, the setup now releases the three future dolls and adds their dolls/weapons to
  Cecilia's two banners in that folder's active-region tables (`PlanFunctionsData.bytes` + `GachaData.bytes`),
  with backups beside the files. Already-patched tables are a no-op; no other game folder is touched.
  (P603/P604; headless tests on pristine copies verified.)

### Internal (not part of the release body)

- `ElmoSimulator.Shared/PlanFunctionsPatcher.cs` — in-place 5-byte varint rewrite of the 76 future-doll
  `PlanFunctionsData` rows (2050 placeholder → `1800000000`), idempotent, backup `.pre-future-doll-*.bak`.
- `ElmoSimulator.Shared/GachaRateUpPatcher.cs` — C# port of `gacha-add-banner.py --edit`; rebuilds
  `GachaData.bytes` adding `1081/1083/1084` to row 269001 f22/f27 and `10813/10833/10843` to row 270001
  f23/f29, with byte-identical round-trip guard, backup `.pre-rateup-*.bak`, and verification that only
  those two rows changed.
- `InstallerService.RefreshClientTables` (new) calls `RefreshBanners` + `RefreshFutureDolls` +
  `RefreshRateUpPools`; wired into wizard install, `StartServer`, `LaunchGame`, panel button (renamed
  **Refresh tables**) and headless `--banners`. Scope is the selected `gameFolder` only.
- `GachaBannerTable.RateUpWeapons` parses the full 5★ list from `f29`; `GachaHandler.RateUpsFor` handles
  weapon banners and character banners, `PickElite` excludes every rate-up from the lost-share pool, and
  the pool-repair path now covers missing `f29` weapons in `f23`.
- `ElmoSimulator.GameServer/Commands/GiveAllCommand.cs` — `/giveall`, `CommandSource.Client`; grants doll
  via `GunService.CreateDefault(..., level: 60)`, sets archive item (`GunData.CoreItemId`) count 180,
  ensures linked signature weapon + 5 `GunId=0` spares, and pushes `SC_Guns`, `SC_CountSection`,
  `SC_NewGun`, `SC_LobbyGetGunSetting`, `SC_GunWeapons`, `SC_NewGunWeapon`, `SC_GunWeaponBelong` and
  `SC_Items`.
- Build: `dotnet build ElmoSimulator.sln -c Release -p:Version=0.1.40` → 0 errors; release rebuilt with
  `scripts\build-release.ps1 -Version 0.1.40 -Tables 1229935`; zip 387,126,822 B, 382 entries, sha256
  `237d2a01fddaccd6…`; `Server\ElmoSimulator.GameServer.dll` 645,632 B md5
  `131805fe4c0fab60359add7f87ebba06`.

### Known not-changed (avoid support questions)

- Crew Deck **Report 2** (F3 doll-list panel NRE, deck buttons dead) — still open; not fixed in 0.1.40.
- Story-cinematic loop on the uid 2 account — still open (P597).
- First server start still downloads table set **1245937** because the release payload bundles `1229935`;
  the installer warns when this mismatch exists (P548).
- `/inventory addall` is unchanged (it still adds 999 of every item and only one copy of each weapon);
  use `/giveall` for the requested all-dolls bundle.

## 0.1.39 — published 2027-01-01, rebuilt 18:57 (tag `v0.1.39` · `dist\ElmoSimulator-0.1.39.zip`, 383,178,855 B)

Covers changes since 0.1.38.

### Fixed

- **Doll accessories now stay on after a relaunch.** A doll's Headwear / Top / Legwear choice used to come back
  on the costume's default combination every time the game was restarted. The server now saves the accessory
  state wherever the client sends it — the refitting room, the Crew Deck / lobby outfit change
  (`CS_LobbyGunCostumeParts`) and the deck's doll edit (`CS_LobbySetGun`, which had no handler at all) — and the
  login doll list now carries the per-costume accessory map the client actually reads (`SC_Guns.GDJOKNOBNBM`);
  without that map the saved value was on the wire but ignored. (P598; verified in game 2026-12-31.)
- **The setup window no longer vanishes on a failed game launch.** On the Darkwinter 3.0.5400 standalone one user
  reported pressing *Launch game* and the window closing at once with the game never starting — an exception out
  of the game launch escaped uncaught and took the panel down. Launching now tries the normal shell start, falls
  back to a direct start (`UseShellExecute = false`), writes both attempts to the panel log, and shows the error
  in the window instead of closing. (P600; from a user report — not reproduced here.)
- **The wizard pins the right resource version after a game update.** After a client resource update (seen on
  Darkwinter 3.0.5400) the setup reader took a stale launcher value and the game then re-downloaded 2 GB from the
  CDN trying to match it; it now resolves the resource version against the client's own `GameConfig.cfg`. (P600)

### Internal (not part of the release body)

- `GunHandler.SaveGunCostume` → `internal static` and reused by `LobbyHandler` (which now takes
  `ElmoSimulatorDbContext`); `LobbyHandler.HandleLobbyGunCostumeParts` (29138) saves instead of only acking;
  new `LobbyHandler.HandleLobbySetGun` (29164) saves each `{gunId, costumeId, costumeParts}` and answers an
  empty `SC_LobbySetGun` (its three maps have no retail sample).
- `GunHandler.BuildRoster` fills `SC_Guns.GDJOKNOBNBM[costumeId] = costumeParts` for dolls with non-zero parts —
  the shape retail's own `SC_Guns` has (steam6 capture, id 11101). `SC_Guns`' f3 `IOEOJAFMAMG` (map<uint,Gun>)
  and f4 `EBNELAOPLIE` (map<uint,uint>) remain empty/unread.
- P599 — the only three client requests a session never got an answer for all had empty handlers:
  `CS_SupportChip` (22061, 2× per login/deck entry) → `SC_SupportChip` retail's 881 B payload (steam6);
  `CS_GuildApplyList` (21912) → empty `SC_GuildApplyList` (retail's own reply is 0 B);
  `CS_NrtPvpInfo` (11505) → `SC_NrtPvpInfo` retail's 11 147 B payload (an empty one NREs the client's message
  dispatcher — observed, then gone). `SC_RedDotInfo` (29901) was a 0-byte reply → retail's 68 B map (crewdeck
  capture). Measured: the per-session dispatcher `NullReferenceException` (CFGLMEJGMJM) is gone.
- P599 — `SC_LobbyGetGunSetting` (login push and 29163) marks the first 6 owned dolls as deployed
  (`PFPHNDEDJHN`, `CCBCONIHDAJ { DLFGGGMMBKA, EndTime }`), the slot model retail's reply shows (the list order is
  the slot order; the deck's own tutorial text: "the Dolls in the first 6 slots are considered [Affinity Dolls]").
- P599 — `Connection.cs` diagnostic: `empty-replies.txt` beside the server lists reply names to blank
  (hot-reloaded, inert without the file) — the bistoury that exonerated the lobby payload on the Crew Deck report.
- P600 — `InstallerService.LaunchGame` → `TryLaunch` helper (shell first, then `UseShellExecute = false`, both
- P600 — `InstallerService.ReadClientFacts`: the resource pin is built from the client's own `GameConfig.cfg`
  `CodeResVersion`/`CacheResVersion` (the two fields the client's `Ver:` string is made of: 3.0.5400.15998.31046.3525),
  `config.ini` only when that is missing; `StartServer` re-derives the pins and rewrites `run-server.cmd` at every
  start, so a stale pin cannot survive a restart.
  logged, failure returned as a message); `PanelWindow.LaunchGame` → `LaunchGameCore()` wrapped in try/catch.
- No schema change, no client change.

### Known not-changed (avoid support questions)

- Crew Deck buttons (Report 2) — **still open**: pressing F3 (Doll Deployment) wedges the deck; every lobby reply
  was exonerated by bisect and client-swap (P596/P599), and the crash is a client-side `NullReferenceException`
  inside a screen helper (`ACCCEAGAFKP.EKFEIMLPFKM` on the updated 3.0.5388.15998 client). Not fixed in 0.1.39.
- Story-cinematic loop on a uid 2 account — open, P597.

## 0.1.38 — published 2026-12-30 (tag `v0.1.38` · `dist\ElmoSimulator-0.1.38.zip`, 383,148,908 B)

Covers everything since 0.1.37.

### Fixed

- **Crew Deck — the player avatar is the Commander again.** Entering the Crew Deck spawned the avatar as
  Basti, frozen in a T-pose; the server now names the Commander, who stands and animates as intended.
  (P581, `e24278a`; verified in game 2026-12-29.)
- **Weapons — the Calibrate button works.** The weapon panel's Calibration Preview does something now: it
  consumes one unequipped duplicate of the same weapon, raises the weapon's **Calibration Rank** by one
  (1 → 6) and its skill levels up with it, and the duplicate disappears from the weapon list.
  (P582, `45b855d`; verified in game 20:53.)
- **Neural Helix — the expansion key's Tier 2 works.** Ullrid and six other dolls have a second tier over
  their expansion key; Activate Node on Tier 2 used to spin forever. It now charges 1 × Basic Info Core +
  10,000 Sardis Gold, unlocks the upgraded key effect and is saved.
  (P583, `d5ed99e`; verified in game 21:59.)
- **Steam installs no longer download an old 2 GB pack and jump to Steam.** With no launcher `config.ini`
  the wizard pinned the server to outdated resource/binary versions; the Steam client dutifully fetched
  the older pack, restarted and was relaunched unpatched through Steam. The wizard now reads the client's
  own `GameConfig.cfg` for the resource and binary versions. (P585.)
- **Setup wizard no longer crashes when you press Back or re-run it.** The Prerequisites / Install / Finish
  pages re-added controls that already had a parent and the window died with "Specified element is already
  the logical child of another element". (P586 — in 0.1.37 too.)
- **Common Key Topologization (the Iliad feature) now works.** In Storeroom → Key / Refitting Room → Key
  Regulation, **Topologize** a gold Common Key to spend **Topological Components** (18 / 27 / 36, up to
  three times) and receive a **Duplicate Common Key** with the duplicate icon, the key's initial stats and
  its own entry; the step count is saved and survives a relog. The Topological Component is granted on
  login (9 999). (P587–P591; verified in game 10:05.)
- **Weapon banners — higher Elite weapon rate.** Elite (5★) weapons now drop at **25 %** per pull (was the
  retail 0.7 %), matching the boosted character banners. (P592.)
- **The Procurement rail survives a game update.** The server now re-extends the banner windows in the
  client's own gacha table at every server start and every game launch (idempotent — it only touches
  timestamps that fell behind the clock pin), so updating the game no longer empties the banner rail.
  (P593.)
- **Steam copies stay where you launched them — no more Steam hand-off.** Starting the game from the panel
  handed the session to Steam: the Haoplay SDK asks Steam to restart the game, the client quits and Steam
  opens its registered install instead — and if the patcher missed that second window, the session went to
  the official servers. The installer now turns the SDK's Steam restart off in the game folder you chose,
  so a Steam install runs from there and logs into this server. (P594.)

### Internal (not part of the release body)

- EF migrations applied on the first server start after the upgrade: `20261229181010_AddGunSpTalentLevel`
  (`Guns.SpTalentLevel`; drops the stale `DEFAULT 120` on `Guns.Exp`) and
  `20261230055148_AddPublicTalentKeyTopologizeCount` (`PublicTalentKeys.TopologizeCount`).
- `steam_api64.dll` in the chosen game folder: export `SteamAPI_RestartAppIfNecessary` patched to
  `xor eax,eax; ret` (original kept as `steam_api64.dll.bak-restart-bypass`); applied by the wizard install
  and ensured by every "Launch game".
- Patcher payload: `launcher.exe` rebuilt (same injector; the watch now logs its decisions to
  `%LOCALAPPDATA%\ElmoSimulator\launcher.log`); `goon.dll` unchanged.
- Artifact: `dist\ElmoSimulator-0.1.38\` 539 MB → `ElmoSimulator-0.1.38.zip` 383,148,908 B (382 entries,
  `ElmoSimulator-0.1.38/` prefix); `ElmoSimulator.exe` 162,483,831 B `sha256 c79968c85207b056…`;
  `Server\ElmoSimulator.GameServer.dll` `cc3d575a…`, `ElmoSimulator.Database.dll` `b0073355…` carry
  P581–P594; tables still 1229935.

### Known not-changed (avoid support questions)

- Crew Deck: P still switches the avatar for the session, but the choice is not remembered — the deck asks
  for the default again on every entry.
- Expansion Key Tier 2: the tier-2 battle skill (`…909`) is wired from the tables but has not been seen in a
  battle yet (no battle was run with the key installed after the tier unlocked).
- Common Key Topologization: a duplicate's evolution is not separate yet (the evolution state is stored per
  key id, so evolving a copy would edit the base key's word), and the "same doll cannot wear the base and a
  duplicate at once" rule is not enforced on install yet.
