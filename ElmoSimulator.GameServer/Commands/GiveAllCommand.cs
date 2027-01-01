using ElmoSimulator.Command;
using ElmoSimulator.Common.Proto;
using ElmoSimulator.Common.Table;
using ElmoSimulator.Database.Entities;
using ElmoSimulator.Database.Repositories;
using ElmoSimulator.Database.Services;
using ElmoSimulator.GameServer.Extensions;
using ElmoSimulator.GameServer.Handlers;
using ElmoSimulator.GameServer.Services;

namespace ElmoSimulator.GameServer.Commands;

/// <summary>
/// Grant every doll, 180 of her Neural Archive, and six copies of her signature weapon
/// (one equipped/linked + five unlinked spares for Calibration Rank 6).
/// </summary>
[Command("giveall", "Grant all dolls, 180 Neural Archives each and 6 copies of each signature weapon", "giveall", CommandSource.Client)]
public sealed class GiveAllCommand(
    IInventoryService inventoryService,
    IAccountService accountService,
    ITableService tableService,
    IGunRepository gunRepository) : ICommand
{
    private const int ArchiveCount = 180;
    private const int SpareWeaponCopies = 5;
    private const int ItemsPerResponse = 7000;

    public void Execute(CommandContext ctx)
    {
        if (ctx.Connection?.Account is null)
        {
            ctx.Reply("You must be logged in to use this command.");
            return;
        }

        uint accountUid = ctx.Connection.Account.Uid;
        AccountEntity account = accountService.GetByUid(accountUid)
            ?? throw new InvalidOperationException($"Account with uid '{accountUid}' was not found.");

        List<GunData> dolls = tableService.GetTable<GunData>()
            .Where(d => d.Id != 0)
            .OrderBy(d => d.Id)
            .ToList();
        Dictionary<uint, int> itemTypes = tableService.GetTable<ItemData>()
            .GroupBy(i => i.Id)
            .ToDictionary(g => g.Key, g => g.First().Type);

        Dictionary<uint, GunEntity> gunByDoll = account.Guns
            .GroupBy(g => g.GunId)
            .ToDictionary(g => g.Key, g => g.First());
        Dictionary<uint, List<WeaponEntity>> weaponsByDefinition = account.Weapons
            .GroupBy(w => w.WeaponId)
            .ToDictionary(g => g.Key, g => g.ToList());
        Dictionary<uint, ItemEntity> itemByItemId = account.Items
            .GroupBy(i => i.ItemId)
            .ToDictionary(g => g.Key, g => g.First());

        List<GunEntity> newGuns = [];
        List<WeaponEntity> newWeapons = [];
        List<(GunEntity Gun, WeaponEntity Linked)> links = [];
        int archivesSet = 0, linkedAdded = 0, sparesAdded = 0;

        foreach (GunData data in dolls)
        {
            if (!gunByDoll.TryGetValue(data.Id, out GunEntity? gun))
            {
                gun = GunService.CreateDefault(data, level: 60, tableService);
                account.Guns.Add(gun);
                gunByDoll[data.Id] = gun;
                newGuns.Add(gun);
            }

            uint signatureWeaponId = GunService.GetDefaultWeaponId(data);
            if (signatureWeaponId != 0)
            {
                if (!weaponsByDefinition.TryGetValue(signatureWeaponId, out List<WeaponEntity>? owned))
                {
                    owned = [];
                    weaponsByDefinition[signatureWeaponId] = owned;
                }

                WeaponEntity? linked = owned.FirstOrDefault(w => w.GunId == data.Id);
                if (linked is null)
                {
                    linked = GunService.CreateDefaultWeapon(signatureWeaponId, data.Id);
                    account.Weapons.Add(linked);
                    owned.Add(linked);
                    newWeapons.Add(linked);
                    linkedAdded++;
                }

                links.Add((gun, linked));

                int spares = owned.Count(w => w.GunId == 0);
                while (spares < SpareWeaponCopies)
                {
                    WeaponEntity spare = GunService.CreateDefaultWeapon(signatureWeaponId, 0);
                    account.Weapons.Add(spare);
                    owned.Add(spare);
                    newWeapons.Add(spare);
                    spares++;
                    sparesAdded++;
                }
            }

            uint archiveId = GachaRules.ArchiveItemId(data.Id, data.CoreItemId);
            itemTypes.TryGetValue(archiveId, out int archiveType);
            if (!itemByItemId.TryGetValue(archiveId, out ItemEntity? archive))
            {
                archive = new ItemEntity
                {
                    ItemId = archiveId,
                    Type = archiveType,
                    Count = ArchiveCount,
                };
                account.Items.Add(archive);
                itemByItemId[archiveId] = archive;
                archivesSet++;
            }
            else if (archive.Count != ArchiveCount)
            {
                archive.Count = ArchiveCount;
                archivesSet++;
            }
        }

        gunRepository.SaveChanges();

        int linksUpdated = 0;
        foreach ((GunEntity gun, WeaponEntity linked) in links)
        {
            if (gun.WeaponId == linked.Id) continue;
            gun.WeaponId = linked.Id;
            linksUpdated++;
        }
        if (linksUpdated > 0 || newGuns.Count > 0 || newWeapons.Count > 0 || archivesSet > 0)
            gunRepository.SaveChanges();

        SendInventoryResponses(ctx, accountUid, newGuns, newWeapons);
        ctx.Reply(
            $"giveall: {dolls.Count} dolls, {archivesSet} archive(s) set to {ArchiveCount}, " +
            $"{linkedAdded} signature weapon(s) linked, {sparesAdded} spare(s) added.");
    }

    private void SendInventoryResponses(
        CommandContext ctx,
        uint accountUid,
        List<GunEntity> newGuns,
        List<WeaponEntity> newWeapons)
    {
        if (ctx.Connection is not { } connection)
            return;

        connection.SendAutoEncrypted(CreateGunResponse(accountUid));
        connection.SendAutoEncrypted(DollUnlockSections.BuildAchievementSection(
            inventoryService.GetPlayerInventory<GunEntity>(accountUid), tableService));

        foreach (GunEntity gun in newGuns)
            connection.Send(new SC_NewGun { Gun = gun.ToProtoGunCharacter(tableService) });

        // The refitting room's rail reads this list — same push LoginHandler makes after login.
        connection.Send(1, LobbyHandler.BuildGunSetting(inventoryService, accountUid));

        connection.SendAutoEncrypted(CreateWeaponResponse(accountUid));
        foreach (WeaponEntity weapon in newWeapons)
            connection.Send(new SC_NewGunWeapon { Weapon = weapon.ToProtoWeapon() });

        foreach (GunEntity gun in inventoryService.GetPlayerInventory<GunEntity>(accountUid))
        {
            if (gun.WeaponId != 0)
                connection.Send(new SC_GunWeaponBelong { Id = gun.WeaponId, GunId = gun.GunId });
        }

        foreach (SC_Items response in CreateItemResponses(accountUid))
            connection.SendAutoEncrypted(response);
    }

    private SC_Guns CreateGunResponse(uint accountUid)
    {
        SC_Guns response = new();
        foreach (GunEntity gun in inventoryService.GetPlayerInventory<GunEntity>(accountUid))
            response.Guns.Add(gun.ToProtoGunCharacter(tableService));
        return response;
    }

    private SC_GunWeapons CreateWeaponResponse(uint accountUid)
    {
        SC_GunWeapons response = new();
        foreach (WeaponEntity weapon in inventoryService.GetPlayerInventory<WeaponEntity>(accountUid))
        {
            response.Weapons.Add(weapon.ToProtoWeapon());
            if (weapon.GunId != 0)
                response.FEDCFGGDNBN[weapon.Id] = weapon.GunId;
        }
        return response;
    }

    private IEnumerable<SC_Items> CreateItemResponses(uint accountUid)
    {
        ItemEntity[] items = inventoryService.GetPlayerInventory<ItemEntity>(accountUid);
        if (items.Length == 0)
        {
            yield return new SC_Items();
            yield break;
        }

        for (int offset = 0; offset < items.Length; offset += ItemsPerResponse)
        {
            SC_Items response = new();
            int end = Math.Min(offset + ItemsPerResponse, items.Length);
            for (int i = offset; i < end; i++)
                response.Items[items[i].ItemId] = items[i].Count;
            yield return response;
        }
    }
}
