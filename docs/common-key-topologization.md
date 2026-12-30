# Common Key Topologization ("Topologize")

**Status:** the request is **`CS_PublicTalentItemTopologize` = 11130** (reply 11131) — read off the server log when
the first click crashed the connection: `Unable to resolve proto class for raw msg id 11130 (None)` (P588). The pair
sits in the gap the pre-Iliad proto dump (2026-11-17) left between 11129 and 11135; the proto + `MsgId` now carry
it and `PublicTalentHandler.HandlePublicTalentItemTopologize` is a **probe**: it logs the raw request hex and echoes
the id. The real fields, the reply the client accepts, and the state (count, duplicate instances, charge) are next.
An unresolvable frame is now skipped with a warning instead of killing the connection (`Connection.Run`, P588).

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
  entry per common key — so a second instance of the same key has nowhere to go yet: duplicate instances (distinct
  `id`, same `stc_id`) are not representable. Nothing records "times topologized" for a key.
- **The request:** no handler, no `MsgId` entry, no proto message (see the status line).

## Next step

Operator click: Key Regulation (or Storeroom → Key) → a gold Common Key → Topologize → confirm, with the server
running and the log open. Then read the `Received sequenced packet raw msg id …` line + `No handler for <id>` and
decode the payload; add the message to the proto, a handler that charges `f4[count]` of `91075`, increments the key's
topologize count (cap `f2`), creates the duplicate instance and re-sends the list — then verify in game.

The operator's account holds one Common Key the table prices: **Ullrid `1037` → key `901037`** (`IsGetPublicTalentSkillItem`
= true on that doll only).
