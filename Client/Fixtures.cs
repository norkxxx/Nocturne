using System;
using System.Linq;
using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;
using Comfort.Common;
namespace Nocturne
{
    internal static class Fixtures
    {
        public static readonly string[] Names = { "NOC-01 BASTION", "NOC-02 MANTIS", "NOC-03 BREACH", "NOC-04 GRIM" };
        public static readonly string[] Grenades = { "5710c24ad2720bc3458b45a3", "618a431df1eb8e24b8741deb", "5a0c27731526d80618476ac4" };
        static Item New(string tpl)
        {
            var factory = Singleton<ItemFactory>.Instance;
            return factory.CreateItem(factory.NextId.ToString(), tpl, null) ?? throw new InvalidOperationException("Missing " + tpl);
        }
        static void Set(Slot s, Item item)
        {
            if (s == null)
                throw new InvalidOperationException("Missing slot");
            if (s.ContainedItem != null)
                s.RemoveItemWithoutRestrictions();
            if (item != null)
                s.AddWithoutRestrictions(item);
            if (!ReferenceEquals(item, s.ContainedItem))
                throw new InvalidOperationException("Rejected " + s.ID);
        }
        static void Mount(CompoundItem parent, string key, Item part)
        {
            var s = parent.Slots.FirstOrDefault(x => string.Equals(x.ID, key, StringComparison.OrdinalIgnoreCase));
            if (s == null)
                throw new InvalidOperationException("Missing " + key + " on " + parent.StringTemplateId);
            Set(s, part);
        }
        static bool Store(CompoundItem parent, Item item)
        {
            foreach (var grid in parent.Grids.OrderBy(g => g.GridWidth * g.GridHeight))
            {
                var address = grid.FindLocationForItem(item);
                if (address == null)
                    continue;
                grid.AddItemWithoutRestrictions(item, address.LocationInGrid);
                if (grid.Items.Any(i => i.Id == item.Id))
                    return true;
            }
            return false;
        }
        static void Load(Magazine m, string cartridge)
        {
            while (m.Cartridges.Count < m.MaxCount)
            {
                int previous = m.Cartridges.Count;
                var ammo = New(cartridge);
                ammo.StackObjectsCount = Math.Min(Math.Max(1, ammo.StackMaxSize), m.MaxCount - previous);
                m.Cartridges.Add(ammo, false);
                if (m.Cartridges.Count <= previous)
                    throw new InvalidOperationException("Magazine rejected " + cartridge);
            }
            if (m.Cartridges.Count != m.MaxCount)
                throw new InvalidOperationException("Magazine load " + m.Cartridges.Count + "/" + m.MaxCount);
        }
        public static void Apply(Profile p, int role, string group, BotDifficulty difficulty)
        {
            p.Info.Nickname = Names[role];
            p.Info.GroupId = group;
            p.Info.Settings.BotDifficulty = difficulty;
            p.Customization[EBodyModelPart.Body] = Kit.Id(82);
            p.Customization[EBodyModelPart.Hands] = "66043d59333907134309d649";
            p.Customization[EBodyModelPart.Feet] = Kit.Id(83);
            var eq = p.Inventory.Equipment;
            void Equip(EquipmentSlot slot, Item item) => Set(eq.GetSlot(slot), item);
            foreach (var slot in new[] { EquipmentSlot.Holster, EquipmentSlot.SecondPrimaryWeapon, EquipmentSlot.FaceCover, EquipmentSlot.Earpiece, EquipmentSlot.Eyewear, EquipmentSlot.ArmBand })
                Equip(slot, null);
            var head = (CompoundItem)New(Kit.Id(1));
            for (int i = 0; i < Protection.Head.Length; i++)
                Mount(head, Protection.Head[i], New(Kit.Id(Protection.Number(true, i, false))));
            Mount(head, "mod_nvg", New(Kit.Id(5)));
            var armor = (CompoundItem)New(Kit.Id(2));
            for (int i = 0; i < Protection.Soft.Length; i++)
            {
                Mount(armor, Protection.Socket(false, i, false), New(Kit.Id(Protection.Number(false, i, false))));
                Mount(armor, Protection.Soft[i], New(Kit.Id(Protection.Number(false, i, true))));
            }
            var rig = (CompoundItem)New(Kit.Id(3));
            var bag = (CompoundItem)New(Kit.Id(4));
            var pockets = eq.GetSlot(EquipmentSlot.Pockets).ContainedItem as CompoundItem;
            if (pockets != null)
                foreach (var grid in pockets.Grids)
                    grid.RemoveAll();
            Equip(EquipmentSlot.Headwear, head);
            Equip(EquipmentSlot.ArmorVest, armor);
            Equip(EquipmentSlot.TacticalVest, rig);
            Equip(EquipmentSlot.Backpack, bag);
            int kind = role < 2 ? 0 : role - 1;
            var rows = Recipes.For(role);
            var list = new List<Item>();
            string ammo = Kit.Id(60 + kind);
            string magId = null;
            foreach (var row in rows)
            {
                Item item = New(row.tpl);
                if (row.parent >= 0)
                    Mount((CompoundItem)list[row.parent], row.slot, item);
                list.Add(item);
                if (row.slot == "mod_magazine")
                {
                    magId = row.tpl;
                    Load((Magazine)item, ammo);
                }
            }
            var gun = (Weapon)list[0];
            if (gun.Chambers?.Length > 0)
                Set(gun.Chambers[0], New(ammo));
            Equip(EquipmentSlot.FirstPrimaryWeapon, gun);
            for (int i = 0; i < (kind == 0 ? 4 : 2); i++)
            {
                var m = (Magazine)New(magId);
                Load(m, ammo);
                if (!Store(rig, m))
                    throw new InvalidOperationException("Reserve magazine did not fit");
            }
            if (Kit.CarriesTag(role) && !Store(rig, New(Kit.Tag)))
                throw new InvalidOperationException("BASTION tag did not fit");
            for (int i = 0; i < 10; i++)
            {
                var grenade = New(Grenades[i / 4]);
                if (!Store(rig, grenade) && !(pockets != null && Store(pockets, grenade)))
                    throw new InvalidOperationException("Grenade did not fit");
            }
            foreach (string item in new[] { "5af0548586f7743a532b7e99", "5c0e530286f7747fa1419862", "5e8488fa988a8701445df1e4" })
                Store(bag, New(item));
        }
    }
}
