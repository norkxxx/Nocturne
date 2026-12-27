using EFT;
using EFT.InventoryLogic;
using EFT.Ballistics;
using EFT.UI;
using EFT.Trading;
using Comfort.Common;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
namespace Nocturne
{
    public partial class Plugin
    {
        float nextCloset;
        string currentReceipt, lastFolder;
        void SyncClothes()
        {
            if (local || Time.unscaledTime < nextCloset)
                return;
            nextCloset = Time.unscaledTime + 2;
            try
            {
                var game = Singleton<TarkovApplication>.Instance;
                if (!game)
                    return;
                var profile = (game.GetClientBackEndSession() as IProfileSession)?.Profile;
                if (profile == null || !Rack.Key(profile.Id))
                    return;
                var file = System.IO.Path.Combine(BepInEx.Paths.GameRootPath, "SPT_Runtime", "user", "mods", "Nocturne", "closet-" + profile.Id + ".txt");
                if (!File.Exists(file))
                    return;
                var info = new FileInfo(file);
                if (info.LastWriteTimeUtc < launched || info.Length > 64)
                    return;
                var receipt = File.ReadAllText(file);
                if (currentReceipt == receipt && lastFolder == file)
                    return;
                var solver = Singleton<CustomizationSolver>.Instance;
                if (solver == null)
                    return;
                var add = new List<AvailableCustomization>();
                foreach (string n in receipt.Split(','))
                {
                    if (n != "80" && n != "81")
                        continue;
                    MongoID key = Kit.Id(int.Parse(n));
                    if (!solver.IsCustomizationAvailable(key))
                        add.Add(new AvailableCustomization(key, ECustomizationType.Suite, ECustomizationSource.UnlockedInGame));
                }
                if (add.Count > 0)
                    solver.SetAvailableCustomizations(add, false);
                lastFolder = file;
                currentReceipt = receipt;
            }
            catch (Exception e) { Logger.LogWarning("Wardrobe sync / reopen client: " + e.Message); nextCloset = Time.unscaledTime + 45; }
        }
        readonly DateTime launched = DateTime.UtcNow;
        static void Cloth(Player __instance, ref DamageInfo __0, EBodyPart __1)
        {
            if (!Active || !__instance || __0.Damage <= 0 || (__0.DamageType != EDamageType.Bullet && __0.DamageType != EDamageType.GrenadeFragment))
                return;
            if (ReferenceEquals(__instance, local) && !app.fabric.Value) return;
            var parts = __instance.Profile?.Customization;
            if (parts == null)
                return;
            bool bottom = __1 == EBodyPart.LeftLeg || __1 == EBodyPart.RightLeg;
            bool zone = bottom || __1 == EBodyPart.Chest || __1 == EBodyPart.Stomach || __1 == EBodyPart.LeftArm || __1 == EBodyPart.RightArm;
            if (!zone || !parts.TryGetValue(bottom ? EBodyModelPart.Feet : EBodyModelPart.Body, out var key))
                return;
            bool worn = key.ToString() == (bottom ? pants : shirt);
            if (!Operation.Fabric(worn, worn, bottom, zone, __0.PenetrationPower))
                return;
            __0.Damage *= .055f;
            __0.HeavyBleedingDelta = -1;
            __0.LightBleedingDelta = -1;
        }
    }
}
