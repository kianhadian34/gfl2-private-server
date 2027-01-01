# The Crew Deck — the player avatar

**Status: default fixed in 0.1.38 (P581), verified in game 2026-12-29. Report 2 (0.1.38 user: the deck's buttons are
dead and the main menu is unreachable) was investigated in Phase 596 and is ON HOLD — it is not P581 and not P594:
the deck survives F1 (the Crew Deck builder) and F2, and dies on F3, a doll-list panel, with a client-side
`NullReferenceException at OPONGKPNAGB.FOEFOENFEIL()`; no button sends the server anything.** Entering the Crew Deck
spawns the **Commander** (`MPFFENCOPFP` 0) instead of Basti `1071`. The `Switch` / `ClotheChange` handlers remain
echo-only: nothing is stored per account yet.

## The report (Phase 580)

Entering the Crew Deck spawned the player's avatar as **Basti `1071` in a T-pose** (operator screenshot,
2026-12-29). In retail the controlled character is the **Commander** by default; the **P** key switches to a
compatible doll (IOP wiki's Crew Deck page lists, as of Dawnforger Part II: Klukai, Phaetusa, Alva, Helen,
Sakura, Loreley, Cheyanne).

## What the client sent — operator session, 2026-12-29

Haoplay 3.0.5388 client against the installed 0.1.37. The server logs every `IMessage` in full, so these are
the decoded dumps (`Desktop\ElmoSimulator-0.1.37\Server\logs\server.log`):

| time | request | our reply |
|---|---|---|
| 18:06:20 | `CS_LobbyAvatarInfo { }` (Crew Deck entry) | `SC_LobbyAvatarInfo { HIOGBPMJGON { MPFFENCOPFP: 1071, OCCAHBFCHNP: 1002 } }` → Basti, T-posed |
| 18:06:29 | `CS_LobbyAvatarSwitch { }` (P) | `{ }` (echoed) |
| 18:06:43 | `CS_LobbyAvatarSwitch { MPFFENCOPFP: 10002 }` (P) | `{ MPFFENCOPFP: 10002 }` (echoed) |
| 18:07:04 | `CS_LobbyAvatarSwitch { }` (P) | `{ }` (echoed) |
| 18:07:33 | `CS_LobbyAvatarClotheChange { PPKOJNBJJFH: 1003 }` (outfit) | `{ PPKOJNBJJFH: 1003 }` (echoed) |

Reading: the client's P cycle is **0 → 10002 → 0**. **`MPFFENCOPFP` 0 is the Commander** — the client sends
the field absent (proto3 zero, 0-byte payload). 10002 is the only other avatar it offered; it is a pawn type
in `LobbySelfieActionByPawnTypeData` / `LobbySelfieFaceByPawnTypeData` and the id of `LobbyNpcData` 10002
(`Helena`) — not a `GunData` doll id. `OCCAHBFCHNP` is a `LobbyCommanderClothesData` id (1001–1003; row
1001 = `CommanderMale` / `CommanderFemale`, 1002 = `…03`, 1003 = `…02`, colours in `f10`).

## The fix (P581, 0.1.38)

`LobbyHandler.HandleLobbyAvatarInfo` (29185 → 29186) answered the upstream canned pair `MPFFENCOPFP = 1071,
OCCAHBFCHNP = 1002`. 1071 is a doll id (Basti) and not an allowed avatar, so the client had no avatar
animation set for her and drew the bind pose. The handler now replies **`MPFFENCOPFP = 0`** (absent on the
wire, the shape the client itself sends for the Commander) and keeps `OCCAHBFCHNP = 1002`. 0.1.37 and earlier
still reply 1071; until 0.1.38 is installed the Basti T-pose remains.

## Still open

1. **Nothing is persisted.** `CS_LobbyAvatarSwitch` (29187) and `CS_LobbyAvatarClotheChange` (29260) only
   echo; the choice resets on the next Crew Deck entry (29185 is re-asked each time).
2. **What 10002 is** — the only non-Commander value the client's P cycle offered; it matches no `GunData` row.
3. `CS_LobbyCharacterInfo` (29115/29116) still returns the static map `10010301 … → true` for every doll;
   29117–29122 and 29179/29180 (UnlockStory / FavouriteGun / ClaimReward / WatchStory) are unimplemented.

## The message family

| id | message | handler | today |
|---:|---|---|---|
| 29185 / 29186 | `CS_LobbyAvatarInfo` → `SC_LobbyAvatarInfo` | `LobbyHandler.HandleLobbyAvatarInfo` | replies **Commander** `MPFFENCOPFP = 0`, `OCCAHBFCHNP = 1002` (was 1071 = Basti) |
| 29187 / 29188 | `CS_LobbyAvatarSwitch` → `SC_LobbyAvatarSwitch` | `LobbyHandler.HandleLobbyAvatarSwitch` | echoes `MPFFENCOPFP` |
| 29260 / 29261 | `CS_LobbyAvatarClotheChange` → `SC_LobbyAvatarClotheChange` | `LobbyHandler.HandleLobbyAvatarClotheChange` | echoes `PPKOJNBJJFH` |
| 29115 / 29116 | `CS_LobbyCharacterInfo` → `SC_LobbyCharacterInfo` | `LobbyCharacterHandler.HandleLobbyCharacterInfo` | static map `10010301 … → true` for every doll |
| 29117 / 29118, 29119 / 29120, 29121 / 29122, 29179 / 29180 | LobbyCharacter UnlockStory / FavouriteGun / ClaimReward / WatchStory | — | unimplemented |

`SC_LobbyAvatarInfo`'s field is `HIOGBPMJGON` (a `CGLPDAABOEP` with two `uint`s: the avatar id and the
commander-clothes id). The three `LobbyAvatar*` handlers were upstream NTRSimulator code; the canned `1071`
was theirs.

## Do not confuse with

- `LobbyCharacter*` (29115+) — the Crew Deck's NPC / story characters (story flags, favourite-gun bookkeeping),
  not the player avatar.
- `CS_GetLobbyMeilingConfig` (answers `{402, 403, 404, 405}`) — Mayling's config, a different thing.


## Report 2 — 0.1.38: Crew Deck buttons dead, cannot exit to the main menu (user, 2026-12-30 20:17) — OPEN

Discord, user **ZHIEND**, 8:17 PM, with two screenshots of the Crew Deck UI (the bottom button row, key caps
F1–F4 visible, a "Content updated" tooltip):

> In crew deck, now all these buttons doesn't work, you literally cannot exit to the main menu after entered
> crew deck

Nothing in the operator's own 18:05–19:19 session log shows the client even sending the deck's own traffic
(`CS_LobbyAvatarInfo` 29185 never appeared in that run), so there is no server-side trace of the report yet —
the next session has to reproduce it on a fresh 0.1.38 install and read the logs.

**Suspects, in order (everything that changed in 0.1.38 that touches the lobby path):**

1. **P581 — `SC_LobbyAvatarInfo` now answers `MPFFENCOPFP = 0` (the Commander) with `OCCAHBFCHNP = 1002`.**
   The reply is the only Crew Deck message 0.1.38 changed. `0` is absent on the wire (the shape the client
   itself sends for the Commander), `1002` is `LobbyCommanderClothesData` 1003. Fast differential test: flip
   `LobbyHandler.HandleLobbyAvatarInfo` back to `MPFFENCOPFP = 1071` (or run the 0.1.37 server against the same
   client) — if the buttons come back, this is it.
2. **P594 — `steam_api64.dll` `SteamAPI_RestartAppIfNecessary` patched to `xor eax,eax; ret`** in the chosen
   game folder (installer + Launch game). The Steam SDK now stays in the launcher-started process; if Steam
   initialisation / callbacks behave differently for a Steam build, the deck's Steam-facing UI could stall.
   Differential test: restore `steam_api64.dll.bak-restart-bypass` in the game folder.
3. Not suspects: P592 (weapon banner rate), P593 (banner windows), P585/P586 (installer only), P587–P591
   (Storeroom keys).

**First steps for the next session:**
- Install the published `ElmoSimulator-0.1.38.zip` fresh over a Steam `3.0.5388` client (or the standalone
  `3.0.5400`), log in, enter the Crew Deck from the main menu, try the buttons / the exit.
- Read `Server\logs\server.log`: do the button presses send anything (and is it a message with no handler —
  `PacketDispatcher` logs `Handler … was called for … but is not implemented` / `No handler for …`)?
- `python tools/ntrlog/ntrlog.py exceptions <Player.log>` on the user-side client log — look for the
  `Key already exists in map` / `Curl error 52: Empty reply from server` signatures the operator's 19:09 log
  carried (×19 and ×14) and any `NullReferenceException` in the lobby UI handlers.
- Compare against 0.1.37 (same account, same client) — the report says "now", i.e. it worked before 0.1.38.

---

## Report 2 — the investigation so far (Phase 596, ON HOLD)

Reproduced on the operator's Desktop install (Haoplay 3.0.5388, `F:\EXILIUM`, server 0.1.38). The audit chapter is
`audit/06-phases-241-332.md` **Phase 596**; this is the working summary.

**Verdict so far:** neither suspect above holds. The deck survives **F1** — the Crew Deck builder (rooms + `Build
Checklist`) — and **F2** (cafe cup) does nothing; **F3** kills the deck: one `NullReferenceException at
OPONGKPNAGB.FOEFOENFEIL()` through `DDPNKFJPEGN.GFKIMALFIOA ← MOBCBGPEBJM ← … ← AKPOGALKKAP+… ← AJHPEFAGAJL.Update ←
GameRoot.Update` (a UI update chain, not packet dispatch), then nothing is clickable. **No button sends a request**
— the socket only carries `CsSync` from deck entry to exit.

| test | server | result |
|---|---|---|
| avatar 0 (P581) vs 1071 (Basti) | my build with `MPFFENCOPFP = 1071` | same NRE — the avatar id is not the trigger |
| P594 `steam_api64` bypass | — | no `steam_api64.dll` exists under `F:\EXILIUM`; cannot be in play |
| regression? | — | the lobby family came whole from upstream NTRSimulator; nothing here ever touched it |
| stock 0.1.38 release DLLs | `GameServer cc3d575a…` + `Common fcb417c9…` | F1 opens the builder, exit OK; F2 nothing; **F3 → NRE** |

**What F3 is:** the last 25 `Player.log` blocks before the NRE are `Rebind Animator …` for Mayling, the Commander
and **11 owned dolls** (Faye 1043, Sabrina 1029, Nagant 1026, Welrod 1063, Littara 1038, Ullrid 1037, Clukay 1052,
Colphne 1009, Qiongjiu 1027, Cheeta 1024, Charolic 1001) — a **doll-list panel** that instantiates models; the NRE
fires partway through it.

**Not the wedge but still wrong at every deck entry:** 1× `ArgumentOutOfRangeException … index` and N×
`NullReferenceException at KPJJLPIEOIE.HLBFLBHEBID(HDAEMKGFKKJ)` in the dispatcher (the P578 signature). Not that
poison — no `Guns` row has `RemouldCoreLevel = 0` — and it also occurs in a session that never entered the deck.

**Suspects, in order** (detail and the retail payload-size table in Phase 596):

1. **29116 `SC_LobbyCharacterInfo`** — hardcoded 62-entry map (dolls 1001–1078, `…301` only, all true) and an empty
   `NKDBHMMPFOO`; `LobbyGunStoryData` has **268** story ids (10010301–10840304, four per doll).
2. **29163 `SC_LobbyGetGunSetting`** — per-doll record leaves `PFPHNDEDJHN`/`PFIECLBKOMF` 0 and the nested
   `CCBCONIHDAJ` unset; 17 of the 24 `CostumeId`s have no `CostumeData` row (documented as expected in `GachaHandler`).
3. **29519 `SC_LobbyCustomizeRoomInfo`** — `EGOMNOLAAID` carries only `KFJDLALJNDI = PhaseNone`.
4. The cafe pair (`CookingInfo` 2 B vs retail 390 B, `GetCafeInfo` 86 vs 357) — F2's dead button, separate from F3.

**To resume:** re-add the `ELMO_EMPTY_REPLIES` hook in `Connection.BuildBasePackets` (snippet in Phase 596), start the
server with the variable set by hand (the panel does not pass it — the one attempt at 21:13:56 lost it that way),
then deck → F3 with `ELMO_EMPTY_REPLIES=SC_LobbyCharacterInfo`, then `SC_LobbyGetGunSetting`, then
`SC_LobbyCustomizeRoomInfo`. If none moves it: retail 3.0.5388 capture of the deck entry + one button press, diffed
with `tools/gf2cap` / `tools/replay`.

**Blocked on:** in-game steps need the client in the foreground (`tools/gamedrv` uses real SendInput with
`SetForegroundWindow`) — not possible while the operator is using the PC.

---

## Round 2 of Report 2 (Phase 599, 2026-01-01) — payload exonerated, three dead handlers fixed, still OPEN

Bisected with `Server\empty-replies.txt` (hot-reloaded): blanking `SC_LobbyGetGunSetting`, the six-reply group
(character/buff/cafe/cooking/plant/durability), all 23 deck-entry replies (tutorial info included — that
restarts the deck tutorial), `SC_Guns`, and `SC_DormInfo` **never** stopped the F3 crash. Blanking
`SC_Index`/`SC_SystemUnlocks`/counters/chapters/adjutant locked the entire main menu
(`SC_SystemUnlocks` is the lock state) — reverted immediately; never blank that family.

The Haoplay client was then updated by the launcher to the Steam resource build (3.0.5388.15998 / tables
1245937 / binary 3525); the panel's game folder and the server pins were switched to it (server downloaded
tables 1245937). **F3 still crashes**, with the new build's symbols: `ACCCEAGAFKP.EKFEIMLPFKM()` ←
`JFIGBIAGMCB.*` ← `PGDIGBMEEKM.*` (screen manager) ← `GameRoot.Update`. The same helper NREs **6× after every
screen/asset load** (24× a session, also at the main menu) — a screen-widget refresh fault, not a deck one.

Fixed this phase (deployed `GameServer.dll 49edf43990f8…`): the only three unanswered `CS_*` per session —
`CS_SupportChip` 22061 (now retail's 881 B `SC_SupportChip`), `CS_GuildApplyList` 21912 (empty), `CS_NrtPvpInfo`
11505 (now retail's 11 147 B `SC_NrtPvpInfo`; an empty one had added a dispatcher NRE) — and `SC_RedDotInfo`
29901 (was a 0-byte reply, now retail's 68 B map). None of it moved F3 yet.

Open leads: `SC_LobbyGetSchemeV2` 105 B vs retail 286 B; `SC_LobbyPartyInfo` 1842 vs 2666 B;
`SC_LobbyCharacterInfo` hardcoded map vs retail's sparse 301–304 story map; the 6-per-refresh NRE;
600× `SC_NewGunWeapon` pushed per login (retail never). Audit: `audit/06-phases-241-332.md` Phase 599.
