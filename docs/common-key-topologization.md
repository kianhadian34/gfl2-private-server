# Common Key Topologization ("Topologize")

**Status:** **works, verified in game (2026-12-30 10:05, P589–P591)** — see Status below. The request is
**`CS_PublicTalentItemTopologize` = 11130** `{ id = the key's instance uid }`, the reply **11131**
`{ id = request.Id, new_id = the new duplicate's uid }`; the pair sits in the gap the pre-Iliad proto dump (2026-11-17)
left between 11129 and 11135. An unresolvable frame is now skipped with a warning instead of killing the connection
(`Connection.Run`, P588).

## What the feature is (retail, Iliad update 2026-11-18)

- Topologize duplicates a **gold ("orange-quality") Common Key** (a Universal Key) from the Storeroom → Key screen or
  Refitting Room → Key Regulation.
- Each Common Key can be topologized **up to 3 times** (`TalentKeyCopyableCostCsData.f2 = 3`). Every duplicate is a
  fresh key: **only the base (initial) stats are inherited** — the original's evolution does not carry over — and it
  carries the "Duplicate Common Key" icon.
- The base key and its duplicate **cannot be equipped on the same doll at once**.
- The currency is the **Topological Component** (item `91075`); the panel's cost line comes from
  `TalentKeyCopyableCostCsData`.
- "Common Key - Brilliant Medal" and "Common Key - Holmgang" cannot be topologized (they are not in the cost table).

## The data (client tables `1229935`)

| thing | where | value |
|---|---|---|
| **Topological Component** | `us/ItemData` **91075** | f6 type 4, f9 rank 5, icon `Item_Icon_Talent_Copy_Token`, name lang **582023** ("Topological Component"), desc lang **582024** ("The core material used for Common Key Topologization…") |
| **cost table** | `TalentKeyCopyableCostCsData` — **55 rows** | `f1` = key id (**901013 … 901084**), `f2` = **3** (max topologizations), `f3` = **91075** (the item), `f4` = **[18, 27, 36]** (cost of step 1/2/3 — the wiki's "18/45/81" is the cumulative sum) |
| client strings | `LangPackageTableEnusData` | 583514 "Common Key Topologization", 583515 "Base Common Key", 583516 "Duplicate Common Key", 583517 "Topologize", 583518 "Common Key has been Topologized {0} time(s)", 583519 "Maximum Topologizations reached", 583521 "You are about to Topologize {0} {1}s. Do you wish to proceed?", 583542 "Times Topologized", 583543 "Begin Topologization", 583544 "The storage limit for Common Keys has been reached…" |

The cost table is the authority for **which** keys are topologizable (a key absent from it has no cost row — e.g.
Brilliant Medal / Holmgang). `TalentKeyData` rows carry fields past the proto's field 20 (the row for 901037 has
`f21 = 1`), another sign the Nov-17 proto is one update behind the Dec table set.

## What the server does today

- **Currency (P587):** `LoginHandler.StarterItems` grants `91075 × 9 999` to any account that does not own it —
  fresh and existing alike, on the next login (the grant loop skips per item, not as a block). `scripts/starter-account.sql`
  carries the same stack for the starter reset (row id 286, `999 999 999`, type 3).
- **The key list:** `PublicTalentHandler.Build` (`SC_PublicTalentSkillItems` 11138) de-duplicates on `StcId` — one
  entry per common key — **except for duplicates (P589):** `Add(..., duplicate: true)` lets a duplicate share its base
  key's `stc_id`, and Pass 2 emits one per Topologize step with `TalentKeyClaims.DuplicateId(gunId, keyId, ordinal)`
  (`0xB1…`/`0xB2…`/`0xB3…` + the base's gun id and key id) and `locked = 0` — only the initial stats are inherited.
- **The request (P588/P589):** `CS_PublicTalentItemTopologize` **11130** → 11131, payload `{ uint64 id = 1 }` (the
  base key's instance id). `HandlePublicTalentItemTopologize` reads `TalentKeyCopyableCostCsData` (`max_count` 3,
  `item_id` 91075, `cost` [18, 27, 36] per step — the table had no generated class, so its message was added to
  `table_protos/GF2_table_deobfuscated.proto`), charges `cost[done]` of 91075 (removed at 0), stores the step on
  `PublicTalentKeys.TopologizeCount` (migration `20261230055148_AddPublicTalentKeyTopologizeCount`), then replies
  `SC_PublicTalentItemTopologize { id }` → `SC_NewPublicTalentSkillItem { PublicSkillItem duplicate }` → `SC_UpdateItem`.
- **Why the first reply was data-less:** the P588 probe only echoed the id; the client drew the second tile
  ("Own 2", duplicate badge, "Topologized 1/3") but with no `PublicSkillItem` behind it — the panel says
  "No information". The real reply announces the new instance with 11114.
- **P590:** the `id` of `SC_PublicTalentItemTopologize` is the **new duplicate's uid**, not the request's — the
  client builds its badged "Duplicate Common Key" tile from that id, and the `SC_NewPublicTalentSkillItem` with
  the same uid fills it. Echoing the base uid produced the badged empty tile plus a separate plain copy (Own 3).
- **P591 (corrects P590):** putting the new uid in field 1 made the CLIENT throw — `NullReferenceException` at
  `DDJCLFKCBBH.EILNFIAGFFI(UInt64, UInt64)` ← `NLCEGLFAEGH(AJLHOCABFIP)` (the handler looks the id up among the keys
  it holds). Field 1 stays the request's key; the client handler reads a **second ulong**, so the new duplicate's uid
  goes in **field 2 (`new_id`)**: `SC_PublicTalentItemTopologize { id = request.Id, new_id = duplicateId }`, and the
  11114 push is dropped. Field 2 = 0 (P588/P589) is why the badged tile had no identity.

## Status

**Verified in game 2026-12-30 10:05** — three Topologizations on Ullrid's `901037`: 18 + 27 + 36 = 81 Topological
Components spent (9 999 → 9 918), "Universal Key: Skill — Own 4" (base + three copies), every copy carries the
**Duplicate Common Key** badge and the full panel data; the panel on a copy shows only "Proceed to Evolution" at 3/3.
The reply is `SC_PublicTalentItemTopologize { id = request.Id, new_id = duplicate uid }` (field 1 must be a key the
client already holds; the new uid goes in field 2). Still open: per-duplicate evolution words (the state store is keyed
by key id, so `Proceed to Evolution` on a copy would write the base's), the "same doll cannot wear base + duplicate"
rule on install (`CS_GunPublicTalentSkillItemBelong2`), whether the badge survives a relog (the `Build` duplicates
carry no flag yet — if the badge is lost it is likely `PublicSkillItem.MDFIDAFPBJN`), and the 11132–11134 ids the gap
may still hide.
