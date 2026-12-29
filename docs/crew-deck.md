# The Crew Deck — the player avatar (starting point)

**Status: open** — one operator report, one suspect (the canned `LobbyHandler` replies inherited from
upstream). No code changed yet. Written 2026-12-29 (Phase 580) for the next session to start from.

## The report

Entering the Crew Deck spawns the player's avatar as **Basti `1071` in a T-pose** (operator screenshot,
2026-12-29). In retail the controlled character is the **Commander** by default; the **P** key switches to a
compatible doll (IOP wiki's Crew Deck page lists, as of Dawnforger Part II: Klukai, Phaetusa, Alva, Helen,
Sakura, Loreley, Cheyanne).

## The message family

| id | message | handler | today |
|---:|---|---|---|
| 29185 / 29186 | `CS_LobbyAvatarInfo` → `SC_LobbyAvatarInfo` | `LobbyHandler.HandleLobbyAvatarInfo` | answers **canned**: `HIOGBPMJGON = CGLPDAABOEP { MPFFENCOPFP = 1071, OCCAHBFCHNP = 1002 }` |
| 29187 / 29188 | `CS_LobbyAvatarSwitch` → `SC_LobbyAvatarSwitch` | `LobbyHandler.HandleLobbyAvatarSwitch` | echoes `MPFFENCOPFP` |
| 29260 / 29261 | `CS_LobbyAvatarClotheChange` → `SC_LobbyAvatarClotheChange` | `LobbyHandler.HandleLobbyAvatarClotheChange` | echoes `PPKOJNBJJFH` |
| 29115 / 29116 | `CS_LobbyCharacterInfo` → `SC_LobbyCharacterInfo` | `LobbyCharacterHandler.HandleLobbyCharacterInfo` | static map `10010301 … → true` for every doll |
| 29117 / 29118, 29119 / 29120, 29121 / 29122, 29179 / 29180 | LobbyCharacter UnlockStory / FavouriteGun / ClaimReward / WatchStory | — | unimplemented |

The three `LobbyAvatar*` handlers are upstream NTRSimulator code unchanged — the canned `1071` is theirs too
(same file upstream). `SC_LobbyAvatarInfo`'s field is `HIOGBPMJGON` (a `CGLPDAABOEP` with two `uint`s).

## What the numbers probably are

- `MPFFENCOPFP = 1071` reads as a **doll id** — Basti — and the client renders her, so the field is the
  avatar's model id. A doll that is not an allowed avatar has no avatar animation set → the T-pose.
- `OCCAHBFCHNP = 1002` matches **`LobbyCommanderClothesData`**, which has exactly three rows (`1001..1003`) —
  the Commander's outfits. So the pair is likely (avatar id, commander outfit id), with the avatar id wrong —
  or the "Commander" has an avatar id of her own (unknown).
- Also in the 1229935 table set: `LobbyCommanderClothesByTabTypeData`, `LobbyCommandcenterCameraData`,
  `LobbyActionByGunIdData`, `LobbySpine*`/`LobbyMeiling*` — the clothes and camera pieces matter here.

## How to attack it

1. Log or capture `CS_LobbyAvatarSwitch` / `CS_LobbyAvatarClotheChange` while pressing **P** and changing the
   outfit in game — the values the client itself sends are the ground truth for valid avatar ids.
2. Try `SC_LobbyAvatarInfo` with the Commander case (id 0? the clothes id alone? 1001..1003?) and watch whether
   the avatar becomes the Commander without the T-pose.
3. Check whether any capture holds the crew-deck traffic (`tools/captures/` — none known at P580; the client
   can be driven with `tools/gamedrv.md`).
4. Persist the chosen avatar/outfit per account (new column or table) once the right values are known.

## Do not confuse with

- `LobbyCharacter*` (29115+) — the Crew Deck's NPC / story characters (story flags, favourite-gun bookkeeping),
  not the player avatar.
- `CS_GetLobbyMeilingConfig` (answers `{402, 403, 404, 405}`) — Mayling's config, a different thing.
