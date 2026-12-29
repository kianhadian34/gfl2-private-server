# The Crew Deck — the player avatar

**Status: default fixed in 0.1.38 (P581) — in-game verification pending.** Entering the Crew Deck now spawns
the **Commander** (`MPFFENCOPFP` 0) instead of Basti `1071`. The `Switch` / `ClotheChange` handlers remain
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
