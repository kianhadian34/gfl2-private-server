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
- A game copy on an HDD loads dolls/weapons noticeably slower — the 11,421 asset bundles are
  disk I/O; that is disk speed, not the server.
