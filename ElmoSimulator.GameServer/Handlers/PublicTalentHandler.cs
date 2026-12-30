using ElmoSimulator.Common.Networking;
using ElmoSimulator.Common.Proto;
using Google.Protobuf;
using ElmoSimulator.Common.Protocol;
using ElmoSimulator.Common.Table;
using ElmoSimulator.Database.Core;
using ElmoSimulator.Database.Entities;
using ElmoSimulator.GameServer.Services;

namespace ElmoSimulator.GameServer.Handlers
{
    /// <summary>
    /// Serves the account-level key inventory — the list the Key Regulation picker and the store room read.
    /// </summary>
    /// <remarks>
    /// <para>
    /// `GunId` on an entry means "bound to this doll", which the client renders as <b>already equipped</b>. Retail
    /// therefore leaves it unset on keys that are merely owned (its captured list contains bare
    /// `{uid, stcId}` entries) and only sets it for keys actually installed in a doll's ring. Putting the doll id on
    /// every entry made the store room claim "Groza — Already Equipped" while the ring was empty.
    /// </para>
    /// <para>
    /// The Expansion (Peak) Key is deliberately absent: retail's list holds 119 distinct ids across two captures and
    /// not one is in the 920xxx Peak range — that key lives only in the doll record (field 52).
    /// </para>
    /// </remarks>
    public sealed class PublicTalentHandler(
        IInventoryService inventoryService,
        ITableService tableService,
        ElmoSimulatorDbContext db) : PublicTalentHandlerBase
    {
        public override void HandlePublicTalentSkillItems(CS_PublicTalentSkillItems request, Connection connection)
        {
            if (connection.Account is null) return;

            // Heal a split save before the list is built: a key installed on one doll while its evolution was still
            // stored on the doll that evolved it used to render as "Unknown". Merges silently and saves once.
            List<GunEntity> roster = inventoryService.GetPlayerInventory<GunEntity>(connection.Account.Uid).ToList();

            // P414: key evolution is ACCOUNT-scoped now. Carry anything still sitting on the dolls across once.
            // Guarded: the key list is what makes keys exist at all on screen, so a migration fault must never be able
            // to take it down — that is exactly what a unique-index violation did once the import was added.
            try
            {
                if (PublicTalentKeyStore.ImportFromGuns(db, connection.Account.Uid, roster))
                {
                    Serilog.Log.Information(
                        "PublicTalentSkillItems: imported key evolution from doll records into the account store");
                }
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "PublicTalentSkillItems: key-state import failed; serving the list anyway");
            }

            SC_PublicTalentSkillItems reply = Build(inventoryService, tableService, connection.Account.Uid, db);

            Serilog.Log.Information(
                "PublicTalentSkillItems: uid {Uid} -> {Count} item(s) across {Dolls} doll(s)",
                connection.Account.Uid, reply.PublicSkillItems.Count,
                reply.PublicSkillItems.Select(item => item.GunId).Distinct().Count());

            connection.Send(reply);

            // Activation is NOT replayed here (P240/P253): field 5 of `SC_GunTalentLvUp` is the doll's activation
            // mask, and replaying it once per node overwrote the client's state with `1`, collapsing the tree.
        }

        /// <summary>
        /// Builds the account key list. Also sent directly after an install or uninstall so the picker and the store
        /// room stop showing a key as bound to a doll the moment it leaves the ring.
        /// </summary>
        public static SC_PublicTalentSkillItems Build(
            IInventoryService inventoryService,
            ITableService tableService,
            uint accountUid,
            ElmoSimulatorDbContext? db = null)
        {
            SC_PublicTalentSkillItems reply = new();

            // Key evolution is account-scoped — the key is an inventory item, not a doll's property. Falls back to the
            // per-doll dictionary only for callers with no database handle.
            Dictionary<uint, ulong>? accountStates = null;
            Dictionary<uint, int> topologizeCounts = [];

            if (db is not null)
            {
                try
                {
                    accountStates = PublicTalentKeyStore.Load(db, accountUid);
                    // P589: how many Topologized duplicates each key has (0..3) — one owned instance per step.
                    topologizeCounts = PublicTalentKeyStore.LoadTopologizeCounts(db, accountUid);
                }
                catch (Exception ex)
                {
                    // Never let the state store stop the list from being sent: without the list the client shows no
                    // keys at all, which is far worse than showing them unevolved.
                    Serilog.Log.Error(ex, "PublicTalentSkillItems: could not load key state; listing without it");
                }
            }

            ulong StateOf(ulong instanceId) => accountStates is null
                ? 0
                : accountStates.GetValueOrDefault(PublicTalentKeyStore.KeyIdOf(instanceId));

            // Account-wide: one entry per key id, and an INSTALLED entry always wins over the "merely owned" copy of
            // the same key. Common keys are universal, so the same id can be owned by one doll and installed on
            // another — without this the list carried duplicates and the client could not tell which was bound.
            HashSet<uint> emitted = [];

            void Add(uint stcId, ulong id, uint boundTo, ulong locked = 0, bool duplicate = false)
            {
                // P589: duplicates share the base key's stc id and are the ONE exception to the per-stc dedupe —
                // they are separate owned instances with their own uid and a fresh (zero) evolution word.
                if (stcId == 0 || (!duplicate && !emitted.Add(stcId))) return;

                reply.PublicSkillItems.Add(new PublicSkillItem
                {
                    Id = id,
                    StcId = stcId,
                    GunId = boundTo,
                    Locked = locked,
                    MDFIDAFPBJN = false,
                });
            }

            List<GunEntity> dolls = inventoryService.GetPlayerInventory<GunEntity>(accountUid).ToList();

            // Pass 1: installed keys (bound to their doll).
            foreach (GunEntity gun in dolls)
            {

                // 1. Keys installed in the doll's ring — bound, so the client shows them as equipped.
                for (int slot = 0; slot < gun.PublicTalentSkillItems.Length; slot++)
                {
                    uint installed = gun.PublicTalentSkillItems[slot];

                    if (installed == 0) continue;

                    ulong id = slot < gun.PublicTalentSkillItemsUid.Length ? gun.PublicTalentSkillItemsUid[slot] : 0;
                    Add(installed, id, gun.GunId, StateOf(id));
                }

            }

            // Pass 2: owned but not installed — unbound, so the player can put them into any doll's ring.
            //
            // Ownership is the doll's own claim flag (field 44), which `TalentKeyClaims` now derives from the Common Key
            // node being active. A doll whose Helix has not reached that node owns no key, so nothing is listed for
            // her: the previous unconditional listing is what put every doll's key in the belt at login (P255/P366).
            foreach (GunEntity gun in dolls)
            {
                if (!gun.IsGetPublicTalentSkillItem) continue;

                if (TalentKeyClaims.CommonKey(tableService, gun.GunId) is uint commonKey)
                {
                    ulong instanceId = TalentKeyClaims.InstanceId(gun.GunId, commonKey, 0xB000000000000000UL);
                    Add(commonKey, instanceId, 0, StateOf(instanceId));

                    // P589: one owned duplicate per Topologize step (0..3). Only the initial stats are inherited,
                    // so a duplicate's evolution word starts at 0 even when the base has been evolved.
                    for (int ordinal = 1; ordinal <= topologizeCounts.GetValueOrDefault(commonKey); ordinal++)
                    {
                        Add(commonKey, TalentKeyClaims.DuplicateId(gun.GunId, commonKey, ordinal), 0, 0, duplicate: true);
                    }
                }
            }

            // Pass 3: the doll-bound Affinity Key (`TalentKeyData` type 4, id = 910000 + dollId).
            //
            // It is a UNIVERSAL key the player owns account-wide and equips on the doll whose affinity earned it —
            // the affinity panel already prints it as "Claimed" at level 5, so the belt has to list it as owned and
            // unbound (GunId 0) or the claim points at nothing. Installing it stays the player's action, like every
            // other key. See `AffinityDefaults`, which also caps every doll at level 9 (NTR override).
            // 3a. INSTALLED affinity keys first. The ring accepts any affinity key on any doll, so an installed key can
            // belong to a different doll than the one wearing it; the bound entry must win over the owned one, and
            // `Add` keeps the first entry per stcId.
            foreach (GunEntity gun in dolls)
            {
                if (gun.LoveTalentSkillItem == 0) continue;

                Add(gun.LoveTalentSkillItem, gun.LoveTalentSkillItemUid, gun.GunId, State(gun, gun.LoveTalentSkillItemUid));
            }

            // 3b. Owned but not installed — unbound, so the player can put it into any doll's affinity ring.
            foreach (GunEntity gun in dolls)
            {
                uint ownedKey = AffinityDefaults.KeyId(tableService, gun.GunId, gun.LoveLevel);
                if (ownedKey == 0) continue;

                ulong instanceId = TalentKeyClaims.InstanceId(gun.GunId, ownedKey, 0xC000000000000000UL);
                Add(ownedKey, instanceId, 0, State(gun, instanceId));
            }

            return reply;
        }

        /// <summary>The opaque evolution word stored for a key instance, 0 when it has never been evolved.</summary>
        private static ulong State(GunEntity gun, ulong instanceId) => TalentKeyClaims.StateOn(gun, instanceId);

        /// <summary>
        /// Universal-key evolution — `CS_PublicTalentItemLevelUp` (11191) → 11192.
        /// </summary>
        /// <remarks>
        /// One message covers all three actions (`type`): level up a stat row, choose its stat array, reset. What it
        /// changes rides in the opaque `locked` word, which the client computes; this server stores it per key instance
        /// and echoes the request. Measured on this build: two different array picks sent the *identical* word while the
        /// server did not answer, and the level-up request carried no `level` field — so `locked` is state, not input.
        /// <para>
        /// **Nothing is charged.** The panel's "Requires" line (65 x item `228` + gold) is priced in
        /// `TalentKeyCopyableCostCsData`, but the payload carries no item ids or counts, so a charge would be a guess;
        /// a free upgrade is the lesser wrong until a capture shows the deduction.
        /// </para>
        /// </remarks>
        public override void HandlePublicTalentItemLevelUp(CS_PublicTalentItemLevelUp request, Connection connection)
        {
            if (connection.Account is null) return;

            uint uid = connection.Account.Uid;
            ulong instanceId = request.Id;
            uint keyId = (uint)(instanceId & 0xFFFFFUL);
            uint gunId = (uint)((instanceId >> 20) & 0xFFFFFFFFUL);

            // P412: route by the doll that actually HOLDS the key, not by the doll its wire id names. The client keeps
            // sending the minting doll's id after the key moves, which is how Groza accumulated a partial evolution
            // word while the key sat in Soppo's ring.
            List<GunEntity> roster = db.Guns.Where(candidate => candidate.Account.Uid == uid).ToList();

            GunEntity? gun = TalentKeyClaims.ResolveHolder(roster, instanceId, keyId, gunId);

            if (gun is null || instanceId == 0)
            {
                Serilog.Log.Warning("PublicTalentItemLevelUp: uid {Uid} has no doll-key {Key} (doll {Doll})",
                    uid, instanceId, gunId);

                connection.Send(new SC_PublicTalentItemLevelUp { Id = instanceId, Type = request.Type });
                return;
            }

            // P414: the key is an INVENTORY ITEM, so its evolution is written to the account store — not to a doll.
            // Writing it to whichever doll the request happened to name is what stranded the word on the minting doll.
            PublicTalentKeyStore.Set(db, uid, keyId, request.Locked);

            // Drop anything the old per-doll storage left behind so it cannot shadow the account value.
            bool strayed = false;

            foreach (GunEntity other in roster)
            {
                List<ulong> stale = other.KeyStates
                    .Where(entry => (entry.Key & 0xFFFFFUL) == ((ulong)keyId & 0xFFFFFUL)
                                    || entry.Key == instanceId
                                    || (entry.Key & ~((ulong)0xFFFFFFFF << 20)) == (instanceId & ~((ulong)0xFFFFFFFF << 20)))
                    .Select(entry => entry.Key)
                    .ToList();

                if (stale.Count == 0) continue;

                Dictionary<ulong, ulong> trimmed = new(other.KeyStates);
                foreach (ulong id in stale) trimmed.Remove(id);

                other.KeyStates = trimmed;
                strayed = true;
            }

            if (strayed) db.SaveChanges();

            Serilog.Log.Information(
                "PublicTalentItemLevelUp: key {Key} doll {Doll} type {Type} index {Index} level {Level} -> locked {Locked}",
                instanceId, gunId, request.Type, request.Index, request.Level, request.Locked);

            connection.Send(new SC_PublicTalentItemLevelUp
            {
                Id = instanceId,
                Type = request.Type,
                Index = request.Index,
                Level = request.Level,
                NLHNEDAJMAD = request.NLHNEDAJMAD,
                Locked = request.Locked,
            });
        }

        /// <summary>
        /// Common Key Topologization — `CS_PublicTalentItemTopologize` (11130) → 11131 (P588 probe, P589 wiring).
        /// </summary>
        /// <remarks>
        /// <para>
        /// Duplicates a gold Common Key with <b>Topological Components</b>. The rules come from
        /// <c>TalentKeyCopyableCostCsData</c> (one row per topologizable key: `max_count` steps, `item_id` the
        /// currency — 91075 — and `cost` the per-step price 18 / 27 / 36). The step is stored on the account's key
        /// row (`PublicTalentKeys.TopologizeCount`); every duplicate's instance uid is derived from it
        /// (`TalentKeyClaims.DuplicateId`), so `Build` rebuilds the whole inventory at login.
        /// </para>
        /// <para>
        /// The request is only `{ id }` — the base key's instance id (verified on the wire, 09:12:32). Reply:
        /// `SC_PublicTalentItemTopologize` echo (stops the spinner), then `SC_NewPublicTalentSkillItem` carrying the
        /// duplicate's `PublicSkillItem` (the client adds it to its key list — the first probe echoed only the id
        /// and the panel drew a data-less tile), then `SC_UpdateItem` for the spent currency.
        /// </para>
        /// </remarks>
        public override void HandlePublicTalentItemTopologize(CS_PublicTalentItemTopologize request, Connection connection)
        {
            if (connection.Account is null) return;

            uint uid = connection.Account.Uid;
            ulong instanceId = request.Id;
            uint keyId = (uint)(instanceId & 0xFFFFFUL);
            uint gunId = (uint)((instanceId >> 20) & 0xFFFFFFFFUL);

            TalentKeyCopyableCostCsData? cost = keyId == 0
                ? null
                : tableService.GetTable<TalentKeyCopyableCostCsData>().FirstOrDefault(row => row.Id == keyId);

            if (cost is null)
            {
                Serilog.Log.Warning(
                    "PublicTalentItemTopologize: uid {Uid} key {Key} has no cost row - not topologizable", uid, keyId);
                connection.Send(new SC_PublicTalentItemTopologize { Id = instanceId });
                return;
            }

            int done = PublicTalentKeyStore.GetTopologizeCount(db, uid, keyId);
            int max = (int)cost.MaxCount;

            if (done >= max)
            {
                Serilog.Log.Information(
                    "PublicTalentItemTopologize refused: uid {Uid} key {Key} at {Done}/{Max}", uid, keyId, done, max);
                connection.Send(new SC_PublicTalentItemTopologize { Id = instanceId });
                return;
            }

            int price = done < cost.Cost.Count ? (int)cost.Cost[done] : 0;

            List<ItemEntity> items = inventoryService.GetPlayerInventory<ItemEntity>(uid).ToList();
            ItemEntity? paid = items.FirstOrDefault(item => item.ItemId == cost.ItemId);

            if (price > 0 && (paid is null || paid.Count < price))
            {
                Serilog.Log.Information(
                    "PublicTalentItemTopologize refused: uid {Uid} key {Key} step {Step} needs {Need} x item {Item}, has {Have}",
                    uid, keyId, done + 1, price, cost.ItemId, paid?.Count ?? 0);
                connection.Send(new SC_PublicTalentItemTopologize { Id = instanceId });
                return;
            }

            if (paid is not null && price > 0)
            {
                paid.Count -= price;
                if (paid.Count <= 0) db.Items.Remove(paid);
            }

            PublicTalentKeyStore.SetTopologizeCount(db, uid, keyId, done + 1);

            ulong duplicateId = TalentKeyClaims.DuplicateId(gunId, keyId, done + 1);

            Serilog.Log.Information(
                "PublicTalentItemTopologize: uid {Uid} key {Key} step {Count}/{Max} (paid {Price} x {Item}) -> duplicate {Dup}",
                uid, keyId, done + 1, max, price, cost.ItemId, duplicateId);

            // P590: the reply's `id` is the NEW duplicate's uid, not the request's — the client creates its
            // duplicate tile ("Duplicate Common Key" badge) from this id and the SC_NewPublicTalentSkillItem below
            // fills that same tile. Echoing the base id (P588/P589) left the badged tile data-less and the pushed
            // item landed beside it as a plain extra copy (Own 3, one of them corrupt).
            connection.Send(new SC_PublicTalentItemTopologize { Id = duplicateId });

            connection.Send(new SC_NewPublicTalentSkillItem
            {
                PublicSkillItem = new PublicSkillItem
                {
                    Id = duplicateId,
                    StcId = keyId,
                    GunId = 0,
                    Locked = 0,
                    MDFIDAFPBJN = false,
                },
            });

            if (price > 0)
            {
                connection.Send(new SC_UpdateItem { ItemId = cost.ItemId, ItemNum = Math.Max(paid?.Count ?? 0, 0) });
            }
        }
    }
}
