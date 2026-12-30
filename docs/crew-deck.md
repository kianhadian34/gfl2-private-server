# The Crew Deck — the player avatar

**Status: default fixed in 0.1.38 (P581), verified in game 2026-12-29 — but a 0.1.38 user report says the Crew
Deck is now unusable: all the bottom buttons do nothing and there is no way back to the main menu (Report 2
below, OPEN).** Entering the Crew Deck spawns the **Commander** (`MPFFENCOPFP` 0) instead of Basti `1071`. The
`Switch` / `ClotheChange` handlers remain echo-only: nothing is stored per account yet.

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
