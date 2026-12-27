using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
namespace Nocturne;

internal static class Redeem
{
    // Match the exact voucher instance returned by the trade. A failed grant cannot consume it.
    internal static bool Apply(SptProfile profile, int token, List<Item>? inv, List<Item>? rows)
    {
        if (token is not (6 or 7) || inv == null || rows == null)
            return false;
        var template = new MongoId(Kit.Id(token));
        var voucher = rows.LastOrDefault(i => i.Template == template);
        if (voucher == null || !inv.Any(i => i.Id == voucher.Id && i.Template == template))
            return false;
        var suit = new MongoId(Kit.Id(74 + token));
        if (profile.CustomisationUnlocks?.Any(c => c.Id == suit) == true)
            return false;
        profile.AddSuitsToProfile([suit]);
        if (profile.CustomisationUnlocks?.Any(c => c.Id == suit) != true)
            return false;
        inv.RemoveAll(i => i.Id == voucher.Id);
        rows.RemoveAll(i => i.Id == voucher.Id);
        return true;
    }
}
